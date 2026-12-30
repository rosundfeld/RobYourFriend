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
        private PlayerInteraction owner; // Servidor: para quem o chinelo volta se cair do mapa.

        private void Awake()
        {
            grabbable = GetComponent<GrabbableObject>();
            body = GetComponent<Rigidbody>();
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
            if (!IsSpawned || !IsServer || grabbable.IsHeld) return;

            if (body.linearVelocity.magnitude < settings.slipperMinHitSpeed) isFlying = false;

            if (transform.position.y < LostHeight && owner != null && owner.HeldObject == null)
                grabbable.ServerGive(owner);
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
