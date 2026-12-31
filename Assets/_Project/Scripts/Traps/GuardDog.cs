using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    public enum DogState
    {
        Guarding,
        Chasing,
        Returning,
        Carried,
        Thrown,
    }

    /// <summary>
    /// Cachorro de guarda: vigia um posto, persegue e derruba ladrão que entra na área, late no colo
    /// e morde o dono se for arremessado nele. Só o servidor decide; cada tela anima as patas.
    /// </summary>
    [RequireComponent(typeof(GrabbableObject), typeof(Rigidbody))]
    public class GuardDog : NetworkBehaviour
    {
        // Arremessado já encostado no chão não há novo toque: depois disto conta como pousado.
        private const float MaxFlightSeconds = 1.2f;
        private const float HomeRadius = 0.6f;

        [Header("Guarda")]
        [Tooltip("Raio vigiado, medido do posto.")]
        [SerializeField, Min(1f)] private float guardRadius = 10f;
        [Tooltip("Mais que andar (4) e menos que correr (6): dá para escapar correndo.")]
        [SerializeField, Min(0f)] private float chaseSpeed = 5f;
        [SerializeField, Min(0f)] private float returnSpeed = 3f;
        [SerializeField, Min(0.1f)] private float lookAhead = 0.6f;
        [SerializeField, Min(0.2f)] private float barkSeconds = 1.2f;
        [Tooltip("Preso no caminho de volta por este tempo, reaparece no posto.")]
        [SerializeField, Min(1f)] private float lostSeconds = 10f;

        [Header("Mordida")]
        [SerializeField, Min(0.3f)] private float biteReach = 1.1f;
        [Tooltip("Descanso depois de derrubar alguém: é a hora de levar o cachorro.")]
        [SerializeField, Min(0f)] private float rechargeSeconds = 15f;
        [SerializeField, Min(0f)] private float biteImpulse = 3f;
        [Tooltip("Arremessado, morde o dono se pousar até aqui dele.")]
        [SerializeField, Min(0.5f)] private float thrownBiteRadius = 2f;

        [Header("Membros (desenho livre no prefab)")]
        [SerializeField] private Transform[] legs;
        [SerializeField] private Transform tail;

        private readonly NetworkVariable<DogState> state = new();

        private GrabbableObject grabbable;
        private Rigidbody body;

        // Servidor.
        private Vector3 home;
        private Player target;
        private float since;
        private float restUntil;
        private float nextBark;
        private bool heldByOwner;

        public DogState State => state.Value;
        public Vector3 Home => home;

        private void Awake()
        {
            grabbable = GetComponent<GrabbableObject>();
            body = GetComponent<Rigidbody>();
        }

        public override void OnNetworkSpawn() => home = transform.position;

        /// <summary>Servidor: começo de noite, de volta ao posto e descansado.</summary>
        public void ServerReturnHome()
        {
            grabbable.ServerDrop();
            heldByOwner = false;
            restUntil = 0f;
            GoHome();
            SetState(DogState.Guarding);
        }

        private void GoHome()
        {
            transform.position = body.position = home;
            body.linearVelocity = Vector3.zero;
        }

        private void SetState(DogState next)
        {
            if (state.Value == next) return;

            state.Value = next;
            since = Time.time;
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;

            if (grabbable.IsHeld) Held();
            else if (state.Value == DogState.Carried) Released();
            else if (state.Value == DogState.Thrown) Flying();
            else if (state.Value == DogState.Chasing) Chase();
            else Watch();
        }

        private void Held()
        {
            SetState(DogState.Carried);
            heldByOwner = grabbable.Holder != null && grabbable.Holder.GetComponent<Player>().Role == PlayerRole.Owner;
            if (!heldByOwner) Bark(); // O latido no colo do ladrão é o alarme.
        }

        private void Released()
        {
            // O dono muda o posto levando o cachorro e soltando.
            if (heldByOwner && !grabbable.WasThrown) home = body.position;
            SetState(grabbable.WasThrown ? DogState.Thrown : DogState.Returning);
        }

        private void Flying()
        {
            if (grabbable.LandingPoint == null && Time.time < since + MaxFlightSeconds) return;

            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out Player player)) continue;
                if (player.Role == PlayerRole.Owner && Flat(player.transform.position - body.position) <= thrownBiteRadius)
                    Bite(player);
            }
            SetState(DogState.Returning);
        }

        private void Watch()
        {
            if (Time.time >= restUntil && (target = FindIntruder()) != null)
            {
                SetState(DogState.Chasing);
                return;
            }
            if (Flat(home - body.position) <= HomeRadius)
            {
                SetState(DogState.Guarding);
                return;
            }
            SetState(DogState.Returning);
            if (Time.time > since + lostSeconds) GoHome();
            else Run(home, returnSpeed);
        }

        private void Chase()
        {
            if (!IsIntruder(target))
            {
                SetState(DogState.Returning);
                return;
            }
            Bark();
            if (Flat(target.transform.position - body.position) <= biteReach && Chicken.Sees(body, target))
            {
                Bite(target);
                SetState(DogState.Returning);
                return;
            }
            // De perto vai reto: o desvio trataria o próprio alvo como parede.
            Run(target.transform.position, chaseSpeed, Flat(target.transform.position - body.position) < biteReach + 1f);
        }

        private Player FindIntruder()
        {
            Player found = null;
            float nearest = float.MaxValue;
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out Player player)) continue;
                float distance = Flat(player.transform.position - body.position);
                if (distance >= nearest || !IsIntruder(player) || !Chicken.Sees(body, player)) continue;

                nearest = distance;
                found = player;
            }
            return found;
        }

        // Só ladrão em pé, solto, dentro da área e com a partida correndo.
        private bool IsIntruder(Player player) =>
            player != null && player.Role == PlayerRole.Thief && player.Stun.IsNormal && !player.Stun.IsImprisoned
            && !Van.IsSeated(player)
            // Agachado só é farejado de perto.
            && (!player.IsCrouching || Vector3.Distance(player.transform.position, transform.position) < 3f)
            && (MatchManager.Instance == null
                || (MatchManager.Instance.IsPlaying && !MatchManager.Instance.IsNearDelivery(player.transform.position)))
            && Flat(player.transform.position - home) <= guardRadius;

        private void Bite(Player player)
        {
            Vector3 push = Vector3.ProjectOnPlane(player.transform.position - body.position, Vector3.up).normalized;
            if (!player.Stun.ServerKnockOut(push * biteImpulse + Vector3.up * 2f)) return;

            restUntil = Time.time + rechargeSeconds;
            grabbable.ServerSound(SfxKind.Bark);
        }

        private void Run(Vector3 to, float speed, bool straight = false)
        {
            // Caindo ou voando: quem manda é a física.
            if (Mathf.Abs(body.linearVelocity.y) > 0.5f) return;
            Vector3 wanted = Vector3.ProjectOnPlane(to - body.position, Vector3.up).normalized;
            Vector3 direction = wanted;
            if (!straight && !Chicken.TryFindPath(body, wanted, lookAhead, out direction)) return;

            body.linearVelocity = new Vector3(direction.x * speed, body.linearVelocity.y, direction.z * speed);
            body.MoveRotation(Quaternion.LookRotation(direction));
        }

        private void Bark()
        {
            if (Time.time < nextBark) return;

            nextBark = Time.time + barkSeconds;
            grabbable.ServerSound(SfxKind.Bark);
        }

        private static float Flat(Vector3 offset) => Vector3.ProjectOnPlane(offset, Vector3.up).magnitude;

        // Aparência, igual em todas as telas: patas correndo (ou esperneando) e rabo.
        private void LateUpdate()
        {
            if (!IsSpawned) return;

            DogState now = state.Value;
            float swing = now == DogState.Guarding ? 0f : Mathf.Sin(Time.time * 16f) * 35f;
            for (int i = 0; i < legs.Length; i++)
                legs[i].localRotation = Quaternion.Euler(i is 0 or 3 ? swing : -swing, 0f, 0f);
            float wag = now == DogState.Guarding ? Mathf.Sin(Time.time * 6f) * 25f : 0f;
            tail.localRotation = Quaternion.Euler(-40f, wag, 0f);
        }
    }
}
