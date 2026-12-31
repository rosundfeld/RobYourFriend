using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Define a velocidade de quem carrega; só o grande aceita um segundo ladrão.</summary>
    public enum LootSize
    {
        Small,
        Medium,
        Large,
    }

    /// <summary>
    /// Objeto que um jogador segura (o grande, até dois ladrões).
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
        private const float DragResponse = 4f;
        private const float StoppedSeconds = 0.4f;
        private const float ScrapeInterval = 0.35f;
        // O arremesso sai de perto da própria cabeça: só vale contra quem jogou depois de se afastar.
        private const float ThrowerArmDistance = 1f;

        [Header("Saque")]
        [Tooltip("Valor em reais ao depositar na Kombi. Zero: não é saque.")]
        [SerializeField, Min(0)] private int value;
        [Tooltip("Pequeno: sem lentidão. Médio: mais lento. Grande: arrasta sozinho ou carrega em dupla.")]
        [SerializeField] private LootSize size;
        [Tooltip("Segundos entre cantadas (Galo de Ouro). Zero: não faz barulho sozinho.")]
        [SerializeField, Min(0f)] private float crowSeconds;
        [Tooltip("Galinha: cacareja alto ao ser pega e ao bater em algo.")]
        [SerializeField] private bool squawks;
        [Tooltip("Frágil: cada pancada forte tira 25% do valor, até sobrar 25%.")]
        [SerializeField] private bool fragile;

        private const float BreakSpeed = 6f;
        private readonly NetworkVariable<int> cracks = new();
        private float nextCrackTime; // Servidor.

        private readonly NetworkVariable<ulong> holderId = new(NoHolder);
        private readonly NetworkVariable<ulong> helperId = new(NoHolder); // Segundo ladrão no objeto grande.

        private Rigidbody body;
        private Collider[] colliders;
        private Renderer[] renderers;
        private PlayerInteraction holder;
        private PlayerInteraction helper;
        private bool isHeld;
        private bool isHelped;
        private readonly List<CharacterController> ignored = new();
        private Chicken chicken; // Só as galinhas.
        private GameObject cartView;

        // Servidor.
        private Vector3 grabOffset; // Do ponto agarrado ao centro de massa, no espaço do objeto.
        private Vector3 helperOffset;
        private float nextCrowTime;
        private float strain;
        private Vector3 spawnPosition;
        private bool isThrown; // Desde o arremesso até parar ou acertar uma cabeça, contando ricochetes.
        private bool hasTouched; // Depois do primeiro toque o corpo já não sofre; a cabeça continua valendo.
        private float slowSeconds;
        private float nextSoundTime;
        private PlayerStun thrower;
        private bool basketStopped;

        public bool IsHeld => holderId.Value != NoHolder;
        public float Mass => body.mass;
        public PlayerInteraction Holder => holder;
        public PlayerInteraction Helper => helper;
        public bool IsHelped => helperId.Value != NoHolder;
        public LootSize Size => size;
        public int Value => fragile ? Mathf.RoundToInt(value * Mathf.Max(0.25f, 1f - 0.25f * cracks.Value)) : value;
        public bool IsFragile => fragile;
        /// <summary>Raio aproximado, para não encostar o objeto na câmera.</summary>
        public float Radius { get; private set; }

        // Desmaiada não cacareja nunca mais.
        private bool Squawks => squawks && (chicken == null || !chicken.IsKnockedOut);
        private bool Resists(PlayerInteraction by) =>
            chicken != null && !chicken.IsKnockedOut && by != null && by.GetComponent<Player>().Role == PlayerRole.Thief;

        /// <summary>Servidor: quem arremessou.</summary>
        public Player Thrower => thrower != null ? thrower.GetComponent<Player>() : null;

        /// <summary>Puxão lateral em quem carrega algo que se debate.</summary>
        public Vector3 Drift(Player carrier, float walkSpeed) =>
            chicken != null && holder == carrier.Interaction ? chicken.Drift(carrier.transform, walkSpeed) : Vector3.zero;

        /// <summary>Servidor: quem arremessou por último, de onde e onde tocou primeiro.</summary>
        public bool WasThrown { get; private set; }
        public ulong ThrowerClientId { get; private set; }
        public Vector3 ThrowOrigin { get; private set; }
        public Vector3? LandingPoint { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            chicken = GetComponent<Chicken>();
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
            nextCrowTime = Time.time + crowSeconds;
            if (IsServer) body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public override void OnNetworkDespawn()
        {
            if (cartView != null) Destroy(cartView);
            if (holder != null) holder.ClearHeldObject(this);
            if (helper != null) helper.ClearHeldObject(this);
        }

        /// <summary>Mão livre no objeto: solto, ou grande com um ladrão esperando ajuda.</summary>
        public bool CanBeGrabbedBy(Player player) => !IsHeld
            || (size == LootSize.Large && !IsHelped && holder != null && holder != player.Interaction
                && player.Role == PlayerRole.Thief && holder.GetComponent<Player>().Role == PlayerRole.Thief);

        /// <summary>Fração da velocidade de quem está carregando.</summary>
        private bool OnCart => size == LootSize.Large && IsHeld && !IsHelped && holder != null
            && MatchManager.Instance != null && MatchManager.Instance.IsSpawned && MatchManager.Instance.HasCart
            && holder.GetComponent<Player>().Role == PlayerRole.Thief;

        public float SpeedMultiplier(PlayerSettingsSO settings) => Resists(holder) ? 1f - chicken.MovementPenalty : size switch
        {
            LootSize.Medium => settings.mediumCarrySpeed,
            LootSize.Large => IsHelped || OnCart ? settings.duoCarrySpeed : settings.dragCarrySpeed,
            _ => 1f,
        };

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

        /// <summary>Servidor: cacarejo ouvido por todos.</summary>
        public void ServerSquawk()
        {
            if (Squawks) SoundRpc(SfxKind.Squawk);
        }

        /// <summary>Servidor: som que sai do objeto, ouvido por todos.</summary>
        public void ServerSound(SfxKind kind) => SoundRpc(kind);

        /// <summary>Servidor: põe o objeto na mão, agarrado pelo centro.</summary>
        public void ServerGive(PlayerInteraction player) => ServerGive(player, body.worldCenterOfMass);

        private void ServerGive(PlayerInteraction player, Vector3 grabPoint)
        {
            if (!IsServer || player.HeldObject != null || !CanBeGrabbedBy(player.GetComponent<Player>())) return;

            Vector3 offset = Quaternion.Inverse(body.rotation) * (body.worldCenterOfMass - grabPoint);
            if (IsHeld)
            {
                helperId.Value = player.NetworkObjectId;
                helperOffset = offset;
                RefreshHolder();
                player.GetComponent<PlayerGrabber>().ServerBeginHold(this, grabPoint);
                return;
            }

            ServerSquawk();
            holderId.Value = player.NetworkObjectId;
            grabOffset = offset;
            strain = 0f;
            isThrown = false;
            hasTouched = false;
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

        /// <summary>Servidor: um dos dois larga; quem fica continua segurando.</summary>
        public void ServerLetGo(PlayerInteraction player)
        {
            if (!IsServer || player == null) return;

            if (player == helper) helperId.Value = NoHolder;
            else if (player == holder)
            {
                holderId.Value = helperId.Value;
                grabOffset = helperOffset;
                helperId.Value = NoHolder;
            }
            RefreshHolder();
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
            // Galinha acordada se solta no meio do arremesso: não vai longe.
            if (chicken != null && !chicken.IsKnockedOut) velocity = Vector3.ClampMagnitude(velocity, chicken.MaxThrowSpeed);

            ServerFree();
            body.linearVelocity = velocity;

            isThrown = true;
            hasTouched = false;
            slowSeconds = 0f;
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
            helperId.Value = NoHolder;
            RefreshHolder();
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;

            // Parou: deixa de ser perigoso. Com folga, para o topo de um arremesso para cima não contar.
            slowSeconds = body.linearVelocity.sqrMagnitude < 1f ? slowSeconds + Time.fixedDeltaTime : 0f;
            if (isThrown && slowSeconds > StoppedSeconds) isThrown = false;

            // Caiu do mundo ou voou por cima do muro: sem isto a fuga nunca liberaria.
            if (!IsHeld && (body.position.y < LostHeight
                            || (MatchManager.Instance != null && MatchManager.Instance.IsOutsideMap(body.position))))
            {
                ServerRelease(spawnPosition, Vector3.zero);
                return;
            }
            if (crowSeconds > 0f && Time.time >= nextCrowTime)
            {
                nextCrowTime = Time.time + crowSeconds;
                SoundRpc(SfxKind.Rooster);
            }
            if (holder != null) ServerDrive();
            else if (isThrown) ServerSweepHeads();
        }

        private void ServerDrive()
        {
            PlayerSettingsSO settings = holder.Settings;
            holder.GetComponent<PlayerGrabber>().ServerGetTarget(out Vector3 point, out Quaternion rotation);
            Vector3 center = point + rotation * grabOffset;
            int hands = 1;

            if (helper != null)
            {
                helper.GetComponent<PlayerGrabber>().ServerGetTarget(out Vector3 otherPoint, out _);
                Vector3 other = otherPoint + rotation * helperOffset;
                // Cada um puxando para um lado: o ajudante perde a pegada.
                if (Vector3.Distance(center, other) > settings.holdBreakDistance * 2f)
                {
                    helper.GetComponent<PlayerGrabber>().LostGripRpc();
                    ServerLetGo(helper);
                }
                else
                {
                    center = (center + other) / 2f;
                    hands = 2;
                }
            }

            bool drags = size == LootSize.Large && hands == 1;
            Vector3 error = center - body.worldCenterOfMass;
            if (drags) error.y = 0f;

            // Preso atrás de uma parede ou pesado demais para o puxão: escapa das mãos.
            strain = error.magnitude > settings.holdBreakDistance ? strain + Time.fixedDeltaTime : 0f;
            if (strain > settings.holdBreakSeconds)
            {
                holder.GetComponent<PlayerGrabber>().LostGripRpc();
                if (helper != null) helper.GetComponent<PlayerGrabber>().LostGripRpc();
                ServerDrop();
                return;
            }

            if (!drags)
            {
                PhysicsHold.Drive(body, center, rotation, settings, hands);
                return;
            }
            // Arrasto: só na horizontal, com a velocidade limitada; a gravidade mantém no chão.
            Vector3 velocity = Vector3.ClampMagnitude(error * DragResponse,
                settings.walkSpeed * (OnCart ? settings.duoCarrySpeed : settings.dragCarrySpeed));
            if (velocity.sqrMagnitude > 0.25f && Time.time >= nextSoundTime)
            {
                nextSoundTime = Time.time + ScrapeInterval * (OnCart ? 0.5f : 1f);
                SoundRpc(OnCart ? SfxKind.Hit : SfxKind.Scrape); // O carrinho chacoalha: dá para ouvir.
            }
            velocity.y = body.linearVelocity.y;
            body.linearVelocity = velocity;
        }

        private void LateUpdate()
        {
            if (!IsSpawned) return;

            RefreshHolder();
            ShowCart();
            if (!IsServer) return;
            // Nocauteado não segura nada.
            if (helper != null && !helper.GetComponent<Player>().Stun.IsNormal) ServerLetGo(helper);
            if (holder != null && !holder.GetComponent<Player>().Stun.IsNormal) ServerLetGo(holder);
        }

        // O desenho do carrinho é o prefab; aqui só liga embaixo do objeto, em cada tela.
        private void ShowCart()
        {
            bool visible = OnCart && MatchManager.Instance.CartPrefab != null;
            if (visible && cartView == null) cartView = Instantiate(MatchManager.Instance.CartPrefab);
            if (cartView == null) return;

            cartView.SetActive(visible);
            if (!visible) return;
            Vector3 away = Vector3.ProjectOnPlane(transform.position - holder.transform.position, Vector3.up);
            cartView.transform.SetPositionAndRotation(
                new Vector3(body.position.x, holder.transform.position.y, body.position.z),
                away.sqrMagnitude > 0.01f ? Quaternion.LookRotation(away) : Quaternion.identity);
        }

        private void RefreshHolder()
        {
            PlayerInteraction next = Find(holderId.Value);
            PlayerInteraction nextHelper = Find(helperId.Value);

            if (IsServer)
            {
                // Quem segurava saiu da partida: solta, e o ajudante assume.
                if (nextHelper == null && IsHelped) helperId.Value = NoHolder;
                if (next == null)
                {
                    if (IsHeld) holderId.Value = NoHolder;
                    if (nextHelper != null)
                    {
                        holderId.Value = helperId.Value;
                        helperId.Value = NoHolder;
                        grabOffset = helperOffset;
                        next = nextHelper;
                        nextHelper = null;
                    }
                }
            }

            // Os bool cobrem o caso do jogador destruído, que o Unity compara como igual a null.
            if (next == holder && nextHelper == helper && isHeld == (next != null) && isHelped == (nextHelper != null)) return;

            // Limpa os antigos antes de avisar os novos: o ajudante pode ter virado o principal.
            if (holder != null && holder != next && holder != nextHelper) holder.ClearHeldObject(this);
            if (helper != null && helper != next && helper != nextHelper) helper.ClearHeldObject(this);
            bool wasHeld = isHeld;
            holder = next;
            helper = nextHelper;
            isHeld = next != null;
            isHelped = nextHelper != null;

            if (isHeld != wasHeld) Sfx.Play(isHeld ? SfxKind.Grab : SfxKind.Release, transform.position, 0.3f);

            // Quem segura, solta ou arremessa não tromba no próprio objeto (nem sobe nele).
            Hold(holder);
            Hold(helper);
            CancelInvoke(nameof(RestoreCollision));
            Invoke(nameof(RestoreCollision), ReleaseGraceSeconds);
        }

        private void Hold(PlayerInteraction player)
        {
            if (player == null) return;

            player.SetHeldObject(this);
            var controller = player.GetComponent<CharacterController>();
            if (!ignored.Contains(controller)) ignored.Add(controller);
            IgnoreCollisionWith(controller, true);
        }

        // Só quem já largou: os que seguram continuam sem colidir.
        private void RestoreCollision()
        {
            for (int i = ignored.Count - 1; i >= 0; i--)
            {
                CharacterController controller = ignored[i];
                if (holder != null && controller != null && controller.gameObject == holder.gameObject) continue;
                if (helper != null && controller != null && controller.gameObject == helper.gameObject) continue;

                IgnoreCollisionWith(controller, false);
                ignored.RemoveAt(i);
            }
        }

        // Colisor desligado esquece a regra sozinho, e o Unity reclama se tentarmos mexer nele.
        private void IgnoreCollisionWith(CharacterController other, bool ignore)
        {
            if (other == null || !other.enabled) return;

            foreach (Collider part in colliders)
                if (part.enabled) Physics.IgnoreCollision(part, other, ignore);
        }

        private PlayerInteraction Find(ulong id)
        {
            if (id == NoHolder) return null;

            return NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out NetworkObject player)
                ? player.GetComponent<PlayerInteraction>()
                : null;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsSpawned || !IsServer) return;

            float speed = collision.relativeVelocity.magnitude;
            if (fragile && !IsHeld && speed >= BreakSpeed && cracks.Value < 3 && Time.time >= nextCrackTime)
            {
                nextCrackTime = Time.time + 0.5f;
                cracks.Value++;
                SoundRpc(SfxKind.Scrape);
            }
            if (speed >= SoundMinSpeed && Time.time >= nextSoundTime)
            {
                nextSoundTime = Time.time + SoundInterval;
                SoundRpc(Squawks ? SfxKind.Squawk : SfxKind.Hit);
            }

            if (!isThrown) return;
            bool first = !hasTouched;
            hasTouched = true;
            if (first) LandingPoint = body.position;

            PlayerStun target = collision.collider.GetComponentInParent<PlayerStun>();
            if (target == null || (first && target == thrower)) return;

            bool head = false;
            for (int i = 0; i < collision.contactCount; i++) head |= target.IsHead(collision.GetContact(i).point);
            // No corpo só o primeiro toque conta: nada de acerto repetido quicando.
            if (head) isThrown = false;
            if (head || first) ServerHit(target, speed, head);
        }

        // Cabeça: testa o trajeto do próximo passo de física, sem depender de qual ponto de contato a
        // colisão devolve (a face de uma caixa contra a cápsula é uma linha) nem deixar passar objeto rápido.
        private void ServerSweepHeads()
        {
            float speed = body.linearVelocity.magnitude;
            if (thrower == null || speed < thrower.Settings.headMinSpeed) return;

            bool throwerArmed = hasTouched
                || Vector3.Distance(body.worldCenterOfMass, thrower.HeadCenter) > Radius + ThrowerArmDistance;

            Vector3 step = body.linearVelocity * Time.fixedDeltaTime;
            int samples = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / SweepSpacing));
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out PlayerStun target)) continue;
                if (target == thrower && !throwerArmed) continue;
                if (target.Condition is PlayerCondition.KnockedOut or PlayerCondition.Carried) continue;
                if (!SweepTouches(target, step, samples)) continue;

                isThrown = false;
                if (!hasTouched) LandingPoint = body.position;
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
            if (thrower == null) return;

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
            if (!target.ServerKnockOut(push + Vector3.up * 2f, head, thrownAtHead: head)) return;

            if (head) SoundRpc(SfxKind.Head);
            if (target != thrower) thrower.GetComponent<PlayerGrabber>().HitRpc(head);
        }

        [Rpc(SendTo.Everyone, Delivery = RpcDelivery.Unreliable)]
        private void SoundRpc(SfxKind kind) => Sfx.Play(kind, transform.position);

        [Rpc(SendTo.Server)]
        private void GrabRpc(Vector3 aimPoint, RpcParams rpcParams = default)
        {
            // O jogador vem do remetente da mensagem, nunca de um parâmetro que o cliente escolhe.
            if (!NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out NetworkClient client)) return;
            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out PlayerInteraction player)) return;
            if (!player.TryGetComponent(out Player requester) || !requester.Stun.IsNormal || requester.Carry.IsCarrying) return;
            if (Van.IsSeated(requester) || !CanBeGrabbedBy(requester)) return; // Quem chegou primeiro ao servidor leva.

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
            ulong sender = rpcParams.Receive.SenderClientId;
            if (helper != null && helper.OwnerClientId == sender) ServerLetGo(helper);
            else if (holder != null && holder.OwnerClientId == sender) ServerLetGo(holder);
        }
    }
}
