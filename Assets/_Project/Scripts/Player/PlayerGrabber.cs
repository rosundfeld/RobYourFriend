using System;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Entrada da manipulação física. O dono do personagem só diz para onde quer o objeto
    /// (direção, distância e rotação); o servidor valida e aplica as forças.
    /// </summary>
    [RequireComponent(typeof(Player))]
    public class PlayerGrabber : NetworkBehaviour
    {
        /// <summary>Só no dono: o objeto escapou das mãos.</summary>
        public event Action OnLostGrip;
        /// <summary>Só no dono: um golpe dele derrubou alguém (verdadeiro: na cabeça).</summary>
        public event Action<bool> OnHit;

        private Player player;
        private PlayerInteraction interaction;

        // Dono do personagem.
        private GrabbableObject current;
        private float distance;
        private Quaternion rotation; // Relativa ao giro do corpo: virar o personagem vira o objeto.
        private bool charging;
        private float charge;

        // Servidor.
        private Vector3 aimDirection;
        private float aimDistance;
        private Quaternion aimRotation;
        private float minDistance;

        public float Charge => charge;
        public bool IsCharging => charging;
        /// <summary>Objeto que o dono está mirando, de mãos vazias.</summary>
        public GrabbableObject Aimed { get; private set; }
        /// <summary>Segurando R o mouse gira o objeto em vez da câmera.</summary>
        public bool IsRotating => current != null && GameInput.Instance != null && GameInput.Instance.IsRotateHeld();

        private Transform View => interaction.ViewPoint;
        private Quaternion Yaw => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        private void Awake()
        {
            player = GetComponent<Player>();
            interaction = GetComponent<PlayerInteraction>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsOwner && GameInput.Instance != null) GameInput.Instance.OnAttackAction += StartCharge;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner && GameInput.Instance != null) GameInput.Instance.OnAttackAction -= StartCharge;
            SetAimed(null);
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner || GameInput.Instance == null) return;

            GrabbableObject held = interaction.HeldObject;
            if (held != current) Begin(held);

            if (current == null)
            {
                SetAimed(FindAimed());
                return;
            }
            SetAimed(null);

            PlayerSettingsSO settings = interaction.Settings;
            float min = settings.holdMinDistance + current.Radius;
            distance = Mathf.Clamp(distance + GameInput.Instance.GetScroll() * settings.holdScrollStep,
                min, Mathf.Max(min, settings.holdMaxDistance));

            if (IsRotating)
            {
                Vector2 turn = GameInput.Instance.GetLookDelta() * settings.holdRotateSensitivity;
                Quaternion view = Quaternion.Inverse(Yaw) * View.rotation;
                rotation = Quaternion.AngleAxis(-turn.x, view * Vector3.up)
                           * Quaternion.AngleAxis(turn.y, view * Vector3.right) * rotation;
            }

            if (!charging) return;
            if (GameInput.Instance.IsAttackHeld())
            {
                charge = Mathf.Min(1f, charge + Time.deltaTime / settings.throwChargeSeconds);
                return;
            }
            ThrowRpc(View.forward, charge);
            charging = false;
            charge = 0f;
        }

        private void FixedUpdate()
        {
            if (IsSpawned && IsOwner && current != null) AimRpc(View.forward, distance, rotation);
        }

        /// <summary>Servidor: começa mirando onde o objeto já está, para não dar tranco.</summary>
        public void ServerBeginHold(GrabbableObject grabbable, Vector3 grabPoint)
        {
            Vector3 offset = grabPoint - View.position;
            minDistance = interaction.Settings.holdMinDistance + grabbable.Radius;
            aimDirection = offset.normalized;
            aimDistance = ClampDistance(offset.magnitude);
            aimRotation = Quaternion.Inverse(Yaw) * grabbable.transform.rotation;
        }

        public void ServerGetTarget(out Vector3 point, out Quaternion targetRotation)
        {
            point = View.position + aimDirection * aimDistance;
            targetRotation = Yaw * aimRotation;
        }

        [Rpc(SendTo.Owner)]
        public void LostGripRpc() => OnLostGrip?.Invoke();

        [Rpc(SendTo.Owner)]
        public void HitRpc(bool head) => OnHit?.Invoke(head);

        private float ClampDistance(float value) =>
            Mathf.Clamp(value, minDistance, Mathf.Max(minDistance, interaction.Settings.holdMaxDistance));

        private void Begin(GrabbableObject held)
        {
            current = held;
            charging = false;
            charge = 0f;
            if (held == null) return;

            distance = Vector3.Distance(View.position, held.GrabPointFrom(interaction.AimPoint));
            rotation = Quaternion.Inverse(Yaw) * held.transform.rotation;
        }

        private void StartCharge()
        {
            if (current != null && player.Stun.IsNormal && !CellEscape.IsBusy(player)) charging = true;
        }

        private GrabbableObject FindAimed()
        {
            if (!player.Stun.IsNormal || player.Carry.IsCarrying || interaction.HeldObject != null || Van.IsSeated(player)) return null;
            if (!interaction.TryAim(out RaycastHit hit)) return null;

            GrabbableObject found = hit.collider.GetComponentInParent<GrabbableObject>();
            return found != null && found.CanBeGrabbedBy(player) ? found : null;
        }

        private void SetAimed(GrabbableObject next)
        {
            if (next == Aimed) return;

            if (Aimed != null) Aimed.SetHighlight(false);
            Aimed = next;
            if (Aimed != null) Aimed.SetHighlight(true);
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        private void AimRpc(Vector3 direction, float wanted, Quaternion wantedRotation, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
            // Valores vêm do cliente: NaN ou quaternion inválido corromperiam a física.
            float rotationLength = Quaternion.Dot(wantedRotation, wantedRotation);
            if (!(direction.sqrMagnitude > 0.5f && direction.sqrMagnitude < 1.5f) || !float.IsFinite(wanted)
                || !(rotationLength > 0.5f && rotationLength < 1.5f)) return;

            aimDirection = direction.normalized;
            aimDistance = ClampDistance(wanted);
            aimRotation = wantedRotation.normalized;
        }

        [Rpc(SendTo.Server)]
        private void ThrowRpc(Vector3 direction, float power, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || !player.Stun.IsNormal) return;
            if (!(direction.sqrMagnitude > 0.5f && direction.sqrMagnitude < 1.5f) || !float.IsFinite(power)) return;

            if (interaction.HeldObject != null) interaction.HeldObject.ServerThrow(player, direction, power);
        }
    }
}
