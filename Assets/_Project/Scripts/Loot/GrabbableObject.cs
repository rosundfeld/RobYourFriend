using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Objeto que pode ser segurado por um jogador por vez.
    /// O servidor é o único que escreve quem segura e o único que simula a física;
    /// todas as telas derivam o resto desse valor, o que também cobre quem entra depois.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class GrabbableObject : NetworkBehaviour, IInteractable
    {
        private const ulong NoHolder = ulong.MaxValue;
        // Tempo para sair de perto de quem soltou antes de voltar a colidir com ele.
        private const float ReleaseGraceSeconds = 0.5f;
        // Folga entre o ponto que o cliente diz ter mirado e o colisor visto pelo servidor.
        private const float GrabPointTolerance = 0.3f;
        private const float LostHeight = -10f;
        private const float SoundMinSpeed = 2f;
        private const float SoundInterval = 0.15f;
        private const float SweepSpacing = 0.1f;

        [Header("Saque")]
        [Tooltip("Valor em reais ao depositar na Kombi. Zero: não é saque.")]
        [SerializeField, Min(0)] private int value;

        private readonly NetworkVariable<ulong> holderId = new(NoHolder);

        private Rigidbody body;
        private Collider[] colliders;
        private Renderer[] renderers;
        private PlayerInteraction holder;
        private bool isHeld;
        private CharacterController ignored;

        // Servidor.
        private Vector3 grabOffset; // Do ponto agarrado ao centro de massa, no espaço do objeto.
        private float strain;
        private Vector3 spawnPosition;
        private bool isThrown; // Voando desde o arremesso, até o primeiro toque.
        private float nextSoundTime;
        private PlayerStun thrower;
        private float throwTime;
        private bool basketStopped;

        public bool IsHeld => holderId.Value != NoHolder;
        public float Mass => body.mass;
        public PlayerInteraction Holder => holder;
        public int Value => value;
        /// <summary>Raio aproximado, para não encostar o objeto na câmera.</summary>
        public float Radius { get; private set; }

        /// <summary>Servidor: quem arremessou por último, de onde e onde tocou primeiro.</summary>
        public bool WasThrown { get; private set; }
        public ulong ThrowerClientId { get; private set; }
        public Vector3 ThrowOrigin { get; private set; }
        public Vector3? LandingPoint { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
            renderers = GetComponentsInChildren<Renderer>();
            foreach (Collider part in colliders) Radius = Mathf.Max(Radius, part.bounds.extents.magnitude);

            // Especulativo vale também para a cópia cinemática dos clientes.
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.maxDepenetrationVelocity = 3f;
            body.maxAngularVelocity = 15f;
        }

        public override void OnNetworkSpawn()
        {
            spawnPosition = transform.position;
            if (IsServer) body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public override void OnNetworkDespawn()
        {
            if (holder != null) holder.ClearHeldObject(this);
        }

        public void Interact(PlayerInteraction player) => GrabRpc(player.AimPoint);

        public void RequestDrop() => DropRpc();

        /// <summary>O ponto mirado, se for deste objeto; senão o centro.</summary>
        public Vector3 GrabPointFrom(Vector3 aimed)
        {
            foreach (Collider part in colliders)
                if (part.enabled && Vector3.Distance(part.ClosestPoint(aimed), aimed) <= GrabPointTolerance) return aimed;
            return body.worldCenterOfMass;
        }

        public void SetHighlight(bool on)
        {
            foreach (Renderer part in renderers)
            {
                if (!on)
                {
                    part.SetPropertyBlock(null);
                    continue;
                }
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", Color.Lerp(part.sharedMaterial.color, Color.white, 0.45f));
                part.SetPropertyBlock(block);
            }
        }

        /// <summary>Servidor: freia uma única vez o arremesso cujo primeiro toque foi dentro da zona.</summary>
        public bool TryStopBasket(Kombi kombi)
        {
            if (basketStopped || !WasThrown || LandingPoint is not { } landing || !kombi.Contains(landing)) return false;

            basketStopped = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            return true;
        }

        /// <summary>Servidor: põe o objeto na mão, agarrado pelo centro.</summary>
        public void ServerGive(PlayerInteraction player) => ServerGive(player, body.worldCenterOfMass);

        private void ServerGive(PlayerInteraction player, Vector3 grabPoint)
        {
            if (!IsServer || IsHeld || player.HeldObject != null) return;

            holderId.Value = player.NetworkObjectId;
            grabOffset = Quaternion.Inverse(body.rotation) * (body.worldCenterOfMass - grabPoint);
            strain = 0f;
            isThrown = false;
            WasThrown = false;
            thrower = null;
            RefreshHolder();
            player.GetComponent<PlayerGrabber>().ServerBeginHold(this, grabPoint);
        }

        /// <summary>Servidor: solta a partir de um ponto, já com uma velocidade.</summary>
        public void ServerRelease(Vector3 position, Vector3 velocity)
        {
            if (!IsServer) return;

            ServerFree();
            transform.position = position;
            body.position = position;
            body.linearVelocity = velocity;
            body.angularVelocity = Vector3.zero;
        }

        /// <summary>Servidor: solta onde está, mantendo o embalo.</summary>
        public void ServerDrop()
        {
            if (IsServer) ServerFree();
        }

        /// <summary>Servidor: arremesso com carga de 0 a 1. A massa divide o impulso.</summary>
        public void ServerThrow(Player player, Vector3 direction, float charge)
        {
            if (!IsServer || holder == null || holder.gameObject != player.gameObject) return;

            PlayerSettingsSO settings = holder.Settings;
            float impulse = Mathf.Lerp(settings.throwMinImpulse, settings.throwMaxImpulse,
                settings.throwChargeCurve.Evaluate(Mathf.Clamp01(charge)));
            float speed = Mathf.Min(settings.throwMaxSpeed, impulse / body.mass);
            Vector3 velocity = direction.normalized * speed
                               + Vector3.ClampMagnitude(body.linearVelocity, settings.throwMaxInheritedSpeed);

            ServerFree();
            body.linearVelocity = velocity;

            isThrown = true;
            throwTime = Time.time;
            WasThrown = true;
            thrower = player.Stun;
            ThrowerClientId = player.OwnerClientId;
            ThrowOrigin = player.transform.position;
            LandingPoint = null;
            basketStopped = false;
            SoundRpc(SfxKind.Throw);
        }

        private void ServerFree()
        {
            holderId.Value = NoHolder;
            RefreshHolder();
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;

            // Parou sem tocar em nada novo: deixa de ser um arremesso perigoso.
            if (isThrown && Time.time > throwTime + 0.2f && body.linearVelocity.sqrMagnitude < 1f) isThrown = false;

            if (body.position.y < LostHeight && !IsHeld)
            {
                ServerRelease(spawnPosition, Vector3.zero);
                return;
            }
            if (holder != null) ServerDrive();
            else if (isThrown) ServerSweepHeads();
        }

        private void ServerDrive()
        {
            PlayerSettingsSO settings = holder.Settings;
            holder.GetComponent<PlayerGrabber>().ServerGetTarget(out Vector3 point, out Quaternion rotation);
            Vector3 center = point + rotation * grabOffset;

            // Preso atrás de uma parede ou pesado demais para o puxão: escapa das mãos.
            strain = Vector3.Distance(center, body.worldCenterOfMass) > settings.holdBreakDistance
                ? strain + Time.fixedDeltaTime : 0f;
            if (strain > settings.holdBreakSeconds)
            {
                holder.GetComponent<PlayerGrabber>().LostGripRpc();
                ServerDrop();
                return;
            }
            PhysicsHold.Drive(body, center, rotation, settings);
        }

        private void LateUpdate()
        {
            if (!IsSpawned) return;

            RefreshHolder();
            // Nocauteado não segura nada.
            if (IsServer && holder != null && !holder.GetComponent<Player>().Stun.IsNormal) ServerDrop();
        }

        private void RefreshHolder()
        {
            PlayerInteraction next = FindHolder();

            // Quem segurava saiu da partida: solta o objeto.
            if (IsServer && next == null && IsHeld) holderId.Value = NoHolder;

            // isHeld cobre o caso do jogador destruído, que o Unity compara como igual a null.
            if (next == holder && isHeld == (next != null)) return;

            if (holder != null) holder.ClearHeldObject(this);
            holder = next;
            bool wasHeld = isHeld;
            isHeld = next != null;
            if (holder != null) holder.SetHeldObject(this);

            if (isHeld != wasHeld) Sfx.Play(isHeld ? SfxKind.Grab : SfxKind.Release, transform.position, 0.3f);

            // Quem segura, solta ou arremessa não tromba no próprio objeto (nem sobe nele).
            if (isHeld)
            {
                CancelInvoke(nameof(RestoreCollision));
                RestoreCollision();
                ignored = holder.GetComponent<CharacterController>();
                IgnoreCollisionWith(true);
            }
            else
            {
                Invoke(nameof(RestoreCollision), ReleaseGraceSeconds);
            }
        }

        private void RestoreCollision() => IgnoreCollisionWith(false);

        // Colisor desligado esquece a regra sozinho, e o Unity reclama se tentarmos mexer nele.
        private void IgnoreCollisionWith(bool ignore)
        {
            if (ignored == null || !ignored.enabled) return;

            foreach (Collider part in colliders)
                if (part.enabled) Physics.IgnoreCollision(part, ignored, ignore);
        }

        private PlayerInteraction FindHolder()
        {
            if (!IsHeld) return null;

            return NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(holderId.Value, out NetworkObject player)
                ? player.GetComponent<PlayerInteraction>()
                : null;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsSpawned || !IsServer) return;

            float speed = collision.relativeVelocity.magnitude;
            if (speed >= SoundMinSpeed && Time.time >= nextSoundTime)
            {
                nextSoundTime = Time.time + SoundInterval;
                SoundRpc(SfxKind.Hit);
            }

            if (!isThrown) return;
            isThrown = false; // Só o primeiro toque conta: nada de acerto repetido quicando.
            LandingPoint = body.position;

            PlayerStun target = collision.collider.GetComponentInParent<PlayerStun>();
            if (target == null) return;

            bool head = false;
            for (int i = 0; i < collision.contactCount; i++) head |= target.IsHead(collision.GetContact(i).point);
            ServerHit(target, speed, head);
        }

        // Cabeça: testa o trajeto do próximo passo de física, sem depender de qual ponto de contato a
        // colisão devolve (a face de uma caixa contra a cápsula é uma linha) nem deixar passar objeto rápido.
        private void ServerSweepHeads()
        {
            float speed = body.linearVelocity.magnitude;
            if (thrower == null || speed < thrower.Settings.headMinSpeed) return;

            Vector3 step = body.linearVelocity * Time.fixedDeltaTime;
            int samples = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / SweepSpacing));
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out PlayerStun target)) continue;
                if (target == thrower || !target.IsNormal || !SweepTouches(target, step, samples)) continue;

                isThrown = false;
                LandingPoint = body.position;
                ServerHit(target, speed, true);
                return;
            }
        }

        private bool SweepTouches(PlayerStun target, Vector3 step, int samples)
        {
            Vector3 head = target.HeadCenter;
            for (int i = 0; i <= samples; i++)
            {
                Vector3 shift = step * (i / (float)samples);
                foreach (Collider part in colliders)
                {
                    Vector3 point = part.ClosestPoint(head - shift) + shift;
                    if (!target.IsHead(point)) continue;
                    // Parede no meio do caminho: quem decide é a colisão.
                    if (!Physics.Linecast(body.worldCenterOfMass, head, out RaycastHit hit, Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore)
                        || hit.rigidbody != null || hit.collider.GetComponentInParent<Player>() != null) return true;
                }
            }
            return false;
        }

        // Cabeça: qualquer objeto arremessado derruba, sem olhar a massa. Corpo: só os pesados; os leves empurram.
        private void ServerHit(PlayerStun target, float speed, bool head)
        {
            if (thrower == null || target == thrower) return;

            CombatSettingsSO settings = thrower.Settings;
            if (speed < (head ? settings.headMinSpeed : settings.impactMinSpeed)) return;

            Player player = target.GetComponent<Player>();
            Vector3 away = Vector3.ProjectOnPlane(player.transform.position - body.position, Vector3.up).normalized;
            float momentum = Mathf.Min(body.mass, settings.impactMassCap) * speed;
            Vector3 push = away * Mathf.Min(momentum * settings.impactPushPerMomentum, settings.impactMaxPush);

            if (!head && body.mass < settings.bodyKnockoutMass)
            {
                player.PushRpc(push);
                return;
            }
            if (!target.ServerKnockOut(push + Vector3.up * 2f, head)) return;

            if (head) SoundRpc(SfxKind.Head);
            thrower.GetComponent<PlayerGrabber>().HitRpc(head);
        }

        [Rpc(SendTo.Everyone, Delivery = RpcDelivery.Unreliable)]
        private void SoundRpc(SfxKind kind) => Sfx.Play(kind, transform.position);

        [Rpc(SendTo.Server)]
        private void GrabRpc(Vector3 aimPoint, RpcParams rpcParams = default)
        {
            if (IsHeld) return; // Quem chegou primeiro ao servidor leva.

            // O jogador vem do remetente da mensagem, nunca de um parâmetro que o cliente escolhe.
            if (!NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out NetworkClient client)) return;
            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out PlayerInteraction player)) return;
            if (!player.TryGetComponent(out Player requester) || !requester.Stun.IsNormal || requester.Carry.IsCarrying) return;

            Vector3 point = GrabPointFrom(aimPoint);
            if (!player.IsWithinReach(point)) return;
            // Nada de agarrar através de parede.
            if (Physics.Linecast(player.ViewPoint.position, point, out RaycastHit hit, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)
                && hit.rigidbody == null && hit.collider.GetComponentInParent<Player>() == null) return;

            ServerGive(player, point); // Na hora, para um segundo pedido no mesmo quadro já ver a mão ocupada.
        }

        [Rpc(SendTo.Server)]
        private void DropRpc(RpcParams rpcParams = default)
        {
            if (holder != null && holder.OwnerClientId == rpcParams.Receive.SenderClientId) ServerDrop();
        }
    }
}
