using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// O chinelo é um GrabbableObject que machuca enquanto voa. Depois do arremesso fica no chão
    /// até alguém recolher (ladrão também pode levar embora).
    /// </summary>
    [RequireComponent(typeof(GrabbableObject))]
    public class Slipper : NetworkBehaviour
    {
        private const float LostHeight = -3f;

        [Header("Configuração")]
        [SerializeField] private CombatSettingsSO settings;

        private GrabbableObject grabbable;
        private Rigidbody body;
        private bool isFlying; // Servidor.
        private PlayerInteraction owner; // Servidor: para quem o chinelo volta.
        private Kombi kombi;
        private Cell cell;
        private float unreachableSeconds; // Servidor.

        private void Awake()
        {
            grabbable = GetComponent<GrabbableObject>();
            body = GetComponent<Rigidbody>();
        }

        public override void OnNetworkSpawn()
        {
            kombi = FindFirstObjectByType<Kombi>();
            cell = FindFirstObjectByType<Cell>();
        }

        public void ServerSetOwner(PlayerInteraction newOwner) => owner = newOwner;

        public void ServerThrow(Vector3 origin, Vector3 direction)
        {
            Vector3 velocity = (direction + Vector3.up * settings.slipperThrowArc).normalized * settings.slipperThrowSpeed;
            grabbable.ServerRelease(origin, velocity);
            isFlying = true;
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;

            if (!grabbable.IsHeld && body.linearVelocity.magnitude < settings.slipperMinHitSpeed) isFlying = false;
            ReturnIfUnreachable();
        }

        // Onde o dono não alcança: fora do mapa (na hora), zona da Kombi ou cela trancada (depois de um tempo).
        private void ReturnIfUnreachable()
        {
            if (owner == null || owner.HeldObject == grabbable) return;

            bool fell = transform.position.y < LostHeight;
            bool blocked = (kombi != null && kombi.Contains(transform.position))
                           || (cell != null && cell.IsLocked && cell.Contains(transform.position));
            unreachableSeconds = blocked ? unreachableSeconds + Time.fixedDeltaTime : 0f;
            if (!fell && unreachableSeconds < settings.slipperReturnSeconds) return;
            ServerReturn();
        }

        /// <summary>Servidor: volta para a mão do dono, assim que ela estiver livre.</summary>
        public void ServerReturn()
        {
            if (!IsServer || owner == null || owner.HeldObject != null) return;

            if (grabbable.IsHeld) grabbable.ServerRelease(transform.position, Vector3.zero);
            grabbable.ServerGive(owner);
            unreachableSeconds = 0f;
            isFlying = false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsSpawned || !IsServer || !isFlying) return;

            isFlying = false; // Só o primeiro toque conta: chinelo que quica não acerta.
            PlayerStun target = collision.collider.GetComponentInParent<PlayerStun>();
            if (target != null) target.ServerAddDizziness(settings.slipperDizziness, -collision.relativeVelocity * 0.25f);
        }
    }
}
