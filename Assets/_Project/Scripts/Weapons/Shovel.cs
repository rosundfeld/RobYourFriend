using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Pá do dono: segurar carrega, soltar golpeia na horizontal, da direita para a esquerda.
    /// Só a carga completa nocauteia; parcial apenas empurra. O acerto é decidido no servidor pelo
    /// arco varrido entre um quadro e outro, então nada é pulado entre eles.
    /// </summary>
    [RequireComponent(typeof(OwnerInventory))]
    public class Shovel : NetworkBehaviour
    {
        private const float RestAngle = 12f;
        private const float ChargedAngle = 28f;
        // Lâmina erguida na carga completa: o sinal de perigo, visível também para o dono.
        private const float ChargedLift = 22f;
        // Atraso de rede entre o aperto e a soltura que o servidor perdoa na carga completa.
        private const float ChargeTolerance = 0.15f;
        private const float FollowThroughSeconds = 0.2f;

        [Header("Configuração")]
        [SerializeField] private CombatSettingsSO settings;

        [Header("Visual")]
        [Tooltip("Eixo no meio do corpo: gira na horizontal com a pá na ponta.")]
        [SerializeField] private Transform pivot;

        private readonly NetworkVariable<bool> charging = new();
        private readonly HashSet<Player> alreadyHit = new(); // Servidor.

        private OwnerInventory inventory;
        private Player player;

        // Dono do personagem.
        private bool holding;
        private float charge;

        // Servidor.
        private float chargeStartTime;
        private float swingStartTime;
        private float nextSwingTime;
        private float sweptAngle;
        private bool swinging;
        private bool fullSwing;

        // Todas as telas, só visual.
        private float visualChargeTime;
        private float visualSwingTime = -10f;

        public bool IsCharging => holding;
        public float Charge => charge;

        private void Awake()
        {
            inventory = GetComponent<OwnerInventory>();
            player = GetComponent<Player>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsOwner && GameInput.Instance != null) GameInput.Instance.OnAttackAction += GameInput_OnAttackAction;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner && GameInput.Instance != null) GameInput.Instance.OnAttackAction -= GameInput_OnAttackAction;
        }

        public void RequestCharge() => StartChargeRpc();
        public void RequestRelease(bool fullyCharged) => ReleaseRpc(fullyCharged);

        private void GameInput_OnAttackAction()
        {
            if (holding || !inventory.IsEquipped(OwnerTool.Shovel)) return;

            holding = true;
            charge = 0f;
            RequestCharge();
        }

        private void Update()
        {
            if (!IsSpawned) return;

            if (holding) ReadCharge();
            Animate();
            if (!IsServer) return;

            bool equipped = inventory.IsEquipped(OwnerTool.Shovel);
            if (charging.Value && !equipped) charging.Value = false;
            if (swinging && !equipped) swinging = false;
            if (swinging) ServerStrike();
        }

        private void ReadCharge()
        {
            // Caiu, trocou de ferramenta ou pegou algo: a carga se perde.
            if (!inventory.IsEquipped(OwnerTool.Shovel))
            {
                holding = false;
                charge = 0f;
                return;
            }
            if (GameInput.Instance.IsAttackHeld())
            {
                charge = Mathf.Min(1f, charge + Time.deltaTime / settings.shovelChargeSeconds);
                return;
            }
            // A carga vale no instante da soltura: o que vem depois não muda o golpe.
            RequestRelease(charge >= 1f);
            holding = false;
            charge = 0f;
        }

        private void Animate()
        {
            bool winding = holding || charging.Value;
            float before = visualChargeTime;
            visualChargeTime = winding ? before + Time.deltaTime : 0f;
            // Aviso de golpe pronto, ouvido por todos: os ladrões podem reagir.
            if (before < settings.shovelChargeSeconds && visualChargeTime >= settings.shovelChargeSeconds)
                Sfx.Play(SfxKind.Ready, transform.position);

            float time = Time.time - visualSwingTime - settings.shovelWindup;
            if (time < settings.shovelActive + FollowThroughSeconds)
            {
                pivot.localRotation = Quaternion.Euler(0f, Mathf.Lerp(settings.shovelHalfAngle,
                    -settings.shovelHalfAngle, time / settings.shovelActive), 0f);
                return;
            }
            float wound = winding ? Mathf.Clamp01(visualChargeTime / settings.shovelChargeSeconds) : 0f;
            Quaternion pose = Quaternion.Euler(-ChargedLift * wound,
                Mathf.Lerp(RestAngle, ChargedAngle, wound), 0f);
            pivot.localRotation = Quaternion.RotateTowards(pivot.localRotation, pose, 360f * Time.deltaTime);
        }

        private void ServerStrike()
        {
            float progress = (Time.time - swingStartTime - settings.shovelWindup) / settings.shovelActive;
            if (progress < 0f) return;

            // Ângulos positivos à direita. O trecho varrido desde o quadro anterior é testado inteiro.
            float angle = Mathf.Lerp(settings.shovelHalfAngle, -settings.shovelHalfAngle, progress);
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out Player target)) continue;
                if (target == player || alreadyHit.Contains(target)) continue;

                Vector3 offset = target.transform.position - player.transform.position;
                Vector3 toTarget = Vector3.ProjectOnPlane(offset, Vector3.up);
                float distance = toTarget.magnitude;
                if (distance > settings.shovelRange || Mathf.Abs(offset.y) > 1.5f) continue;

                if (!InSweep(toTarget, target.Controller.radius, angle) || IsBlocked(target.transform.position + Vector3.up)) continue;

                alreadyHit.Add(target);
                ServerHit(target);
            }
            ServerStrikeChickens(angle);
            sweptAngle = angle;
            if (progress >= 1f) swinging = false;
        }

        // A galinha desmaia com qualquer pazada, carregada ou não.
        private void ServerStrikeChickens(float angle)
        {
            foreach (Chicken chicken in Chicken.All)
            {
                Vector3 offset = chicken.transform.position - player.transform.position;
                Vector3 toTarget = Vector3.ProjectOnPlane(offset, Vector3.up);
                if (chicken.IsKnockedOut || toTarget.magnitude > settings.shovelRange || Mathf.Abs(offset.y) > 1.8f) continue;
                if (!InSweep(toTarget, 0.25f, angle) || IsBlocked(chicken.transform.position)) continue;

                chicken.ServerKnockOut(-player.transform.right * settings.shovelImpulse * 0.5f + Vector3.up * 2f);
                ImpactRpc(chicken.transform.position);
            }
        }

        private bool InSweep(Vector3 toTarget, float radius, float angle)
        {
            float side = Vector3.SignedAngle(player.transform.forward, toTarget, Vector3.up);
            float width = Mathf.Asin(Mathf.Min(1f, radius / Mathf.Max(toTarget.magnitude, 0.01f))) * Mathf.Rad2Deg;
            return side + width >= angle && side - width <= sweptAngle;
        }

        // Só o cenário parado segura o golpe.
        private bool IsBlocked(Vector3 point) =>
            Physics.Linecast(player.Interaction.ViewPoint.position, point,
                out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.rigidbody == null && hit.collider.GetComponentInParent<Player>() == null;

        private void ServerHit(Player target)
        {
            if (target.Stun.IsImprisoned) return;

            Vector3 sideways = -player.transform.right;
            if (fullSwing)
            {
                Vector3 impulse = sideways * settings.shovelImpulse + player.transform.forward * 2f + Vector3.up * 2f;
                if (target.Stun.ServerKnockOut(impulse)) player.GetComponent<PlayerGrabber>().HitRpc(false);
            }
            else
            {
                target.PushRpc(sideways * settings.shovelPartialPush);
            }
            ImpactRpc(target.transform.position + Vector3.up);
        }

        private bool IsSender(RpcParams rpcParams) => rpcParams.Receive.SenderClientId == OwnerClientId;

        [Rpc(SendTo.Server)]
        private void StartChargeRpc(RpcParams rpcParams = default)
        {
            if (!IsSender(rpcParams) || !inventory.IsEquipped(OwnerTool.Shovel)) return;
            if (swinging || Time.time < nextSwingTime) return;

            chargeStartTime = Time.time;
            charging.Value = true;
        }

        [Rpc(SendTo.Server)]
        private void ReleaseRpc(bool fullyCharged, RpcParams rpcParams = default)
        {
            if (!IsSender(rpcParams) || !charging.Value) return;

            charging.Value = false;
            if (!inventory.IsEquipped(OwnerTool.Shovel)) return;

            fullSwing = fullyCharged && Time.time - chargeStartTime >= settings.shovelChargeSeconds - ChargeTolerance;
            swingStartTime = Time.time;
            nextSwingTime = Time.time + settings.shovelCooldown;
            sweptAngle = settings.shovelHalfAngle;
            swinging = true;
            alreadyHit.Clear();
            SwingRpc();
        }

        [Rpc(SendTo.Everyone)]
        private void SwingRpc()
        {
            visualSwingTime = Time.time;
            Sfx.Play(SfxKind.Swing, transform.position);
        }

        [Rpc(SendTo.Everyone)]
        private void ImpactRpc(Vector3 point) => Sfx.Play(SfxKind.Hit, point, 1f);
    }
}
