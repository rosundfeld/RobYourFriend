using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    public enum ChickenState
    {
        Idle,
        Fleeing,
        Struggling,
        Thrown,
        Attacking,
        KnockedOut,
    }

    /// <summary>
    /// Galinha do galinheiro: foge, se debate no colo do ladrão, bica quem a arremessa e desmaia de vez
    /// se o dono acertar. Só o servidor muda o estado; cada tela anima os membros.
    /// Pegar, valer e arremessar são do GrabbableObject.
    /// </summary>
    [RequireComponent(typeof(GrabbableObject), typeof(Rigidbody))]
    public class Chicken : NetworkBehaviour
    {
        // Arremessada já encostada no chão não há novo toque: depois disto conta como pousada.
        private const float MaxFlightSeconds = 0.8f;
        // Desvios tentados quando há cerca ou parede no caminho.
        private static readonly float[] Turns = { 0f, 45f, -45f, 90f, -90f, 135f, -135f };
        private static readonly List<Chicken> all = new();

        [Header("Fuga")]
        [Tooltip("A que distância percebe alguém.")]
        [SerializeField, Min(0.5f)] private float fleeDistance = 3f;
        [Tooltip("Mais que andar (4) e menos que correr (6): só se pega correndo ou encurralando.")]
        [SerializeField, Min(0f)] private float fleeSpeed = 4.5f;
        [Tooltip("Espaço livre exigido à frente.")]
        [SerializeField, Min(0.1f)] private float lookAhead = 0.6f;

        [Header("Chicken Resistance")]
        [Tooltip("Fração de velocidade que o ladrão perde.")]
        [SerializeField, Range(0f, 0.8f)] private float movementPenalty = 0.3f;
        [Tooltip("Desvio lateral, como fração da velocidade de caminhada.")]
        [SerializeField, Range(0f, 1f)] private float struggleIntensity = 0.35f;
        [Tooltip("Puxões por segundo.")]
        [SerializeField, Min(0.1f)] private float struggleFrequency = 2f;
        [SerializeField, Min(0.3f)] private float cackleSeconds = 1.5f;

        [Header("Arremesso e bicada")]
        [Tooltip("Teto da velocidade do arremesso acordada: 5 dá uns 3 m.")]
        [SerializeField, Min(1f)] private float maxThrowSpeed = 5f;
        [Tooltip("Só bica quem arremessou se ele estiver até aqui quando ela pousar.")]
        [SerializeField, Min(0.5f)] private float peckRange = 4f;
        [Tooltip("Distância em que a bicada acerta.")]
        [SerializeField, Min(0.3f)] private float peckReach = 1.1f;
        [SerializeField, Min(0f)] private float peckDelay = 0.3f;
        [Tooltip("Duração do bote: dá para desviar.")]
        [SerializeField, Min(0.1f)] private float lungeSeconds = 0.5f;
        [SerializeField, Min(1f)] private float lungeSpeed = 7f;
        [SerializeField, Min(0f)] private float peckImpulse = 3f;

        [Header("Membros (desenho livre no prefab)")]
        [SerializeField] private Transform visual;
        [SerializeField] private Transform neck;
        [SerializeField] private Transform[] wings;
        [SerializeField] private Transform[] legs;

        private readonly NetworkVariable<ChickenState> state = new();

        private GrabbableObject grabbable;
        private Rigidbody body;
        private Transform[] limbs;
        private Quaternion[] rest;
        private Vector3[] tips; // Direção em que cada membro aponta, em repouso, no espaço do pai.
        private Vector3[] sag; // Ragdoll: para onde cada membro pende agora, no mundo.
        private Vector3[] sagSpeed;

        // Servidor.
        private Player thrower;
        private float since; // Hora em que o estado atual começou.
        private float landedAt;
        private float nextCackle;

        public static IReadOnlyList<Chicken> All => all;
        public ChickenState State => state.Value;
        public bool IsKnockedOut => state.Value == ChickenState.KnockedOut;
        public float MaxThrowSpeed => maxThrowSpeed;
        public float MovementPenalty => movementPenalty;

        private void Awake()
        {
            grabbable = GetComponent<GrabbableObject>();
            body = GetComponent<Rigidbody>();

            var list = new List<Transform> { neck };
            list.AddRange(wings);
            list.AddRange(legs);
            limbs = list.ToArray();
            rest = new Quaternion[limbs.Length];
            tips = new Vector3[limbs.Length];
            sag = new Vector3[limbs.Length];
            sagSpeed = new Vector3[limbs.Length];
            for (int i = 0; i < limbs.Length; i++)
            {
                rest[i] = limbs[i].localRotation;
                // O primeiro desenho do membro diz para onde ele se estende.
                tips[i] = rest[i] * limbs[i].GetChild(0).localPosition.normalized;
            }
        }

        public override void OnNetworkSpawn() => all.Add(this);
        public override void OnNetworkDespawn() => all.Remove(this);

        /// <summary>Puxão lateral em quem carrega a galinha acordada.</summary>
        public Vector3 Drift(Transform carrier, float walkSpeed)
        {
            if (state.Value != ChickenState.Struggling) return Vector3.zero;

            // Duas ondas fora de fase: não dá para decorar o ritmo.
            float t = Time.time * struggleFrequency * Mathf.PI * 2f;
            float wave = Mathf.Sin(t) * 0.7f + Mathf.Sin(t * 1.7f + 1f) * 0.3f;
            return carrier.right * (wave * struggleIntensity * walkSpeed);
        }

        /// <summary>Servidor: tiro ou pá do dono. Desmaia até a partida acabar.</summary>
        public void ServerKnockOut(Vector3 velocity)
        {
            if (!IsServer || IsKnockedOut) return;

            SetState(ChickenState.KnockedOut);
            body.constraints = RigidbodyConstraints.None;
            body.angularDamping = 2f;
            if (grabbable.IsHeld) return;

            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 6f;
        }

        private void SetState(ChickenState next)
        {
            if (state.Value == next || IsKnockedOut) return;

            state.Value = next;
            since = Time.time;
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || IsKnockedOut) return;

            if (grabbable.IsHeld) Held();
            else if (state.Value == ChickenState.Struggling)
            {
                thrower = grabbable.WasThrown ? grabbable.Thrower : null;
                landedAt = 0f;
                SetState(thrower != null ? ChickenState.Thrown : ChickenState.Idle);
            }
            else if (state.Value == ChickenState.Thrown) Flying();
            else if (state.Value == ChickenState.Attacking) Lunge();
            else Flee();
        }

        // Só se debate no colo de ladrão: o dono carrega a própria galinha em paz.
        private void Held()
        {
            bool thief = grabbable.Holder != null && grabbable.Holder.GetComponent<Player>().Role == PlayerRole.Thief;
            SetState(thief ? ChickenState.Struggling : ChickenState.Idle);
            if (!thief || Time.time < nextCackle) return;

            nextCackle = Time.time + cackleSeconds;
            grabbable.ServerSquawk();
        }

        private void Flying()
        {
            if (grabbable.LandingPoint == null && Time.time < since + MaxFlightSeconds) return;
            if (landedAt <= 0f) landedAt = Time.time;
            if (Time.time < landedAt + peckDelay) return;

            bool canPeck = thrower != null && thrower.Stun.IsNormal && DistanceTo(thrower) <= peckRange && Sees(body, thrower);
            SetState(canPeck ? ChickenState.Attacking : ChickenState.Idle);
            if (!canPeck) return;

            grabbable.ServerSquawk();
            body.linearVelocity = Vector3.up * 2f;
        }

        // Um bote só: acerta se encostar antes de o tempo acabar.
        private void Lunge()
        {
            if (thrower == null || !thrower.Stun.IsNormal || Time.time > since + lungeSeconds)
            {
                SetState(ChickenState.Idle);
                return;
            }

            Vector3 to = Vector3.ProjectOnPlane(thrower.transform.position - body.position, Vector3.up);
            if (to.magnitude <= peckReach && Sees(body, thrower))
            {
                thrower.Stun.ServerKnockOut(to.normalized * peckImpulse + Vector3.up * 2f);
                grabbable.ServerSquawk();
                SetState(ChickenState.Idle);
                return;
            }
            body.linearVelocity = to.normalized * lungeSpeed + Vector3.up * body.linearVelocity.y;
            body.MoveRotation(Quaternion.LookRotation(to));
        }

        private float DistanceTo(Player player) =>
            Vector3.ProjectOnPlane(player.transform.position - body.position, Vector3.up).magnitude;

        // Cenário parado no meio bloqueia a bicada.
        internal static bool Sees(Rigidbody body, Player player) =>
            !Physics.Linecast(body.position + Vector3.up * 0.1f, player.transform.position + Vector3.up * 0.5f,
                out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            || hit.rigidbody != null || hit.collider.GetComponentInParent<Player>() != null;

        private void Flee()
        {
            // Caindo ou voando: quem manda é a física.
            Vector3 away = Vector3.zero;
            bool grounded = Mathf.Abs(body.linearVelocity.y) < 0.5f
                            && body.linearVelocity.sqrMagnitude < (fleeSpeed + 1f) * (fleeSpeed + 1f);
            if (grounded) away = AwayFromNearest();

            if (away == Vector3.zero || !TryFindPath(body, away, lookAhead, out Vector3 direction))
            {
                SetState(ChickenState.Idle);
                return;
            }

            if (state.Value != ChickenState.Fleeing) grabbable.ServerSquawk();
            SetState(ChickenState.Fleeing);
            body.linearVelocity = new Vector3(direction.x * fleeSpeed, body.linearVelocity.y, direction.z * fleeSpeed);
            body.MoveRotation(Quaternion.LookRotation(direction));
        }

        private Vector3 AwayFromNearest()
        {
            Vector3 away = Vector3.zero;
            float nearest = fleeDistance;
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                Vector3 offset = Vector3.ProjectOnPlane(body.position - client.PlayerObject.transform.position, Vector3.up);
                if (offset.magnitude >= nearest) continue;

                nearest = offset.magnitude;
                away = offset.normalized;
            }
            return away;
        }

        internal static bool TryFindPath(Rigidbody body, Vector3 wanted, float lookAhead, out Vector3 direction)
        {
            foreach (float turn in Turns)
            {
                direction = Quaternion.Euler(0f, turn, 0f) * wanted;
                if (!body.SweepTest(direction, out _, lookAhead, QueryTriggerInteraction.Ignore)) return true;
            }
            direction = Vector3.zero;
            return false; // Encurralada: é a hora de pegar.
        }

        // Aparência, igual em todas as telas: debate-se, corre ou fica mole.
        private void LateUpdate()
        {
            if (!IsSpawned) return;

            ChickenState now = state.Value;
            bool wild = now is ChickenState.Struggling or ChickenState.Attacking or ChickenState.Thrown;
            float t = Time.time * 25f;
            visual.localRotation = wild
                ? Quaternion.Euler(Mathf.Sin(t * 0.43f) * 15f, Mathf.Sin(t * 0.31f) * 20f, Mathf.Sin(t * 0.57f) * 25f)
                : Quaternion.identity;

            if (now == ChickenState.KnockedOut)
            {
                Dangle();
                return;
            }
            for (int i = 0; i < limbs.Length; i++) limbs[i].localRotation = rest[i];
            float flap = wild ? Mathf.Abs(Mathf.Sin(t)) * 80f : 0f;
            for (int i = 0; i < wings.Length; i++)
                wings[i].localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -flap : flap) * wings[i].localRotation;
            float kick = wild || now == ChickenState.Fleeing ? Mathf.Sin(t) * 45f : 0f;
            for (int i = 0; i < legs.Length; i++)
                legs[i].localRotation = Quaternion.Euler(i == 0 ? kick : -kick, 0f, 0f) * legs[i].localRotation;
        }

        // Corpo mole sem juntas: cada membro pende para o chão com uma mola amortecida.
        // shortcut: não colide nem é Ragdoll de juntas; trocar quando houver um modelo com ossos.
        private void Dangle()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.03f);
            for (int i = 0; i < limbs.Length; i++)
            {
                Quaternion parent = limbs[i].parent.rotation;
                if (sag[i] == Vector3.zero) sag[i] = parent * tips[i];
                sagSpeed[i] += ((Vector3.down - sag[i]) * 60f - sagSpeed[i] * 6f) * dt;
                sag[i] = (sag[i] + sagSpeed[i] * dt).normalized;
                Vector3 wanted = Quaternion.Inverse(parent) * sag[i];
                // Nem inteiro solto: o membro não atravessa o próprio corpo.
                Vector3 limited = Vector3.RotateTowards(tips[i], wanted, 1.9f, 0f);
                limbs[i].localRotation = Quaternion.FromToRotation(tips[i], limited) * rest[i];
            }
        }
    }
}
