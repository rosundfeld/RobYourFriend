using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Balde ensaboado: arremessado, derrama no chão no primeiro toque. Só soltar não derrama.</summary>
    [RequireComponent(typeof(GrabbableObject))]
    public class SoapBucket : NetworkBehaviour
    {
        // Arremessado já encostado no chão não há novo toque: derrama onde está.
        private const float MaxFlightSeconds = 1.5f;

        private GrabbableObject grabbable;
        private float thrownAt;

        /// <summary>Servidor: a partida que entregou o balde e que recebe a poça.</summary>
        public MatchManager Match { get; set; }

        private void Awake() => grabbable = GetComponent<GrabbableObject>();

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || Match == null) return;
            if (grabbable.IsHeld || !grabbable.WasThrown)
            {
                thrownAt = 0f;
                return;
            }
            if (thrownAt <= 0f) thrownAt = Time.time;
            if (grabbable.LandingPoint is not { } impact)
            {
                if (Time.time < thrownAt + MaxFlightSeconds) return;
                impact = transform.position;
            }
            Match.ServerSpill(grabbable, impact);
        }
    }
}
