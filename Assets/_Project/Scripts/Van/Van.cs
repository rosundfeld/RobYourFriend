using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    public enum VanGear
    {
        Reverse = -1,
        Neutral = 0,
        First = 1,
    }

    /// <summary>
    /// Kombi de fuga: assentos (o 0 é o do volante), ignição, marcha e direção.
    /// O servidor simula e decide; o motorista só manda os comandos.
    /// Nocauteado desmaia no banco: sem Ragdoll dentro do veículo.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Van : NetworkBehaviour, IInteractable
    {
        private const ulong Empty = ulong.MaxValue;
        public const int DriverSeat = 0;

        public static Van Instance { get; private set; }

        [Header("Configuração")]
        [SerializeField] private VanSettingsSO settings;

        [Header("Referências")]
        [Tooltip("Onde ficam os pés de cada ocupante. O primeiro é o do motorista.")]
        [SerializeField] private Transform[] seats;
        [Tooltip("Onde quem desce pode aparecer, em ordem de preferência.")]
        [SerializeField] private Transform[] exits;
        [Tooltip("Treme na partida.")]
        [SerializeField] private Transform visual;

        private readonly NetworkList<ulong> occupants = new();
        private readonly NetworkVariable<bool> engineOn = new();
        private readonly NetworkVariable<bool> cranking = new();
        private readonly NetworkVariable<float> ignition = new();
        private readonly NetworkVariable<VanGear> gear = new();
        private readonly NetworkVariable<float> speed = new();

        private Rigidbody body;
        private Collider[] colliders;
        private Vector3 parkPosition;
        private Quaternion parkRotation;
        private Vector3 previousPosition;

        // Servidor: atropelamento. O dono é movido pelo cliente, então a velocidade dele é medida aqui.
        private const float SampleSeconds = 0.1f;
        private const float MaxOwnerSpeed = 8f; // Teleporte não vira velocidade.
        private Vector3 ownerSample;
        private float ownerSampleTime;
        private Vector3 ownerVelocity;
        private bool rammed; // Um nocaute por contato.

        // Servidor: comandos do motorista.
        private float throttle;
        private float steer;
        private bool braking;
        private bool turningKey;

        // Motorista local: o último comando enviado.
        private const float ControlsResendSeconds = 0.05f;
        private (float, float, bool, bool) sentControls;
        private float nextControlsTime;

        private AudioSource engine;
        private AudioSource starter;

        public bool EngineOn => engineOn.Value;
        public float Ignition => ignition.Value;
        public VanGear Gear => gear.Value;
        public float Speed => speed.Value;
        /// <summary>Sem partida rodando a Kombi fica liberada (jogo livre e testes).</summary>
        public bool IsOpen => MatchManager.Instance == null || MatchManager.Instance.EscapeOpen;

        public static bool IsSeated(Player player) => Instance != null && Instance.IsSpawned && Instance.SeatOf(player) >= 0;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
            // shortcut: mapa plano, altura travada e sem rodas físicas; usar WheelCollider se houver relevo.
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionY
                               | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.isKinematic = true;
            parkPosition = transform.position;
            parkRotation = transform.rotation;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                occupants.Clear();
                foreach (Transform _ in seats) occupants.Add(Empty);
                ServerReset(); // A sessão anterior pode ter deixado a Kombi longe e ligada.
            }
            previousPosition = parkPosition;

            engine = CreateSource("Engine", SfxKind.Engine);
            starter = CreateSource("Starter", SfxKind.Starter);
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        public int SeatOf(Player player)
        {
            if (player == null || !player.IsSpawned) return -1;
            for (int i = 0; i < occupants.Count; i++)
                if (occupants[i] == player.NetworkObjectId) return i;
            return -1;
        }

        public Player OccupantOf(int seat) =>
            seat >= 0 && seat < occupants.Count && occupants[seat] != Empty
            && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(occupants[seat], out NetworkObject found)
                ? found.GetComponent<Player>()
                : null;

        public int Occupants
        {
            get
            {
                int count = 0;
                for (int i = 0; i < occupants.Count; i++)
                    if (OccupantOf(i) != null) count++;
                return count;
            }
        }

        public bool CanEnter(Player player) => IsOpen && player.Role == PlayerRole.Thief && player.Stun.IsNormal
            && !player.Stun.IsImprisoned && !player.Carry.IsCarrying && player.Interaction.HeldObject == null
            && SeatOf(player) < 0;

        /// <summary>Volante vago ou com o motorista desmaiado.</summary>
        public bool IsWheelFree
        {
            get
            {
                Player driver = OccupantOf(DriverSeat);
                return driver == null || !driver.Stun.IsNormal;
            }
        }

        /// <summary>
        /// Desmaiado que dá para tirar do banco: o corpo mirado. O dono também pode mirar na lataria
        /// (o motorista vem primeiro).
        /// </summary>
        public Player KnockedTarget(Player looker, Collider aimed)
        {
            if (!looker.Stun.IsNormal || looker.Carry.IsCarrying || looker.Interaction.HeldObject != null
                || IsSeated(looker)) return null;

            Player body = aimed.GetComponentInParent<Player>();
            if (body != null) return IsKnockedAboard(body) ? body : null;
            if (looker.Role != PlayerRole.Owner || aimed.GetComponentInParent<Van>() != this) return null;

            for (int i = 0; i < occupants.Count; i++)
            {
                Player occupant = OccupantOf(i);
                if (occupant != null && IsKnockedAboard(occupant)) return occupant;
            }
            return null;
        }

        private bool IsKnockedAboard(Player player) =>
            player.Stun.Condition == PlayerCondition.KnockedOut && SeatOf(player) >= 0;

        /// <summary>Servidor: alguém arrancou o ocupante do banco.</summary>
        public void ServerUnseat(Player player)
        {
            int seat = SeatOf(player);
            if (!IsServer || seat < 0) return;

            occupants[seat] = Empty;
            if (seat == DriverSeat) ClearControls();
        }

        public void Interact(PlayerInteraction player) => EnterRpc();
        public void RequestExit() => ExitRpc();

        /// <summary>Servidor. Vai para o volante se estiver livre; senão, para um banco vago.</summary>
        public bool ServerEnter(Player player)
        {
            if (!IsServer || !CanEnter(player)) return false;
            Vector3 closest = ClosestPoint(player.Interaction.ViewPoint.position);
            if (!player.Interaction.IsWithinReach(closest)) return false;

            if (OccupantOf(DriverSeat) == null) return Sit(player, DriverSeat);
            for (int i = 1; i < seats.Length; i++)
                if (OccupantOf(i) == null) return Sit(player, i);
            return false;
        }

        /// <summary>Servidor. Passageiro assume o volante; o motorista desmaiado vai para o banco dele.</summary>
        public bool ServerTakeWheel(Player player)
        {
            int seat = SeatOf(player);
            if (!IsServer || seat <= DriverSeat || !player.Stun.IsNormal || !IsWheelFree) return false;

            ulong previous = OccupantOf(DriverSeat) == null ? Empty : occupants[DriverSeat];
            occupants[DriverSeat] = player.NetworkObjectId;
            occupants[seat] = previous;
            ClearControls();
            return true;
        }

        public bool ServerExit(Player player)
        {
            int seat = SeatOf(player);
            if (!IsServer || seat < 0 || !player.Stun.IsNormal || Mathf.Abs(speed.Value) > settings.slowSpeed) return false;
            if (!TryFindExit(out Vector3 position)) return false;

            occupants[seat] = Empty;
            if (seat == DriverSeat) ClearControls();
            player.TeleportRpc(position);
            return true;
        }

        /// <summary>Servidor: só vale do motorista acordado.</summary>
        public void ServerSetControls(Player player, float wantedThrottle, float wantedSteer, bool brake, bool key)
        {
            if (!IsServer || SeatOf(player) != DriverSeat || !player.Stun.IsNormal) return;
            if (!float.IsFinite(wantedThrottle) || !float.IsFinite(wantedSteer)) return;

            throttle = Mathf.Clamp01(wantedThrottle);
            steer = Mathf.Clamp(wantedSteer, -1f, 1f);
            braking = brake;
            turningKey = key;
        }

        public bool ServerShift(Player player, VanGear wanted)
        {
            if (!IsServer || SeatOf(player) != DriverSeat || !player.Stun.IsNormal || !engineOn.Value) return false;
            if (wanted is < VanGear.Reverse or > VanGear.First) return false;
            // Para ponto morto sempre; entre frente e ré, só quase parado.
            if (wanted != VanGear.Neutral && Mathf.Abs(speed.Value) > settings.slowSpeed
                && Mathf.Sign(speed.Value) != Mathf.Sign((float)wanted)) return false;

            gear.Value = wanted;
            return true;
        }

        /// <summary>Servidor: desligada, vazia e de volta à vaga.</summary>
        public void ServerReset()
        {
            if (!IsServer) return;

            ClearControls();
            engineOn.Value = false;
            cranking.Value = false;
            ignition.Value = 0f;
            gear.Value = VanGear.Neutral;
            speed.Value = 0f;
            body.isKinematic = true;
            transform.SetPositionAndRotation(parkPosition, parkRotation);
            body.position = parkPosition;
            body.rotation = parkRotation;
            previousPosition = parkPosition;

            // Quem estava a bordo volta para o lado da vaga: depois da fuga o banco fica fora do mapa.
            for (int i = 0; i < occupants.Count; i++)
            {
                Player player = OccupantOf(i);
                occupants[i] = Empty;
                if (player != null) player.TeleportRpc(exits[i % exits.Length].position);
            }
        }

        private void Update()
        {
            if (!IsSpawned) return;

            ReadLocalInput();
            Animate();
            if (IsServer) ServerUpdate(Time.deltaTime);
        }

        private void ReadLocalInput()
        {
            GameInput input = GameInput.Instance;
            NetworkObject local = NetworkManager.LocalClient?.PlayerObject;
            if (input == null || local == null || !local.TryGetComponent(out Player player)) return;

            int seat = SeatOf(player);
            if (seat < 0 || !player.Stun.IsNormal) return;
            if (seat != DriverSeat)
            {
                if (input.WasKeyTurnPressed() && IsWheelFree) TakeWheelRpc();
                return;
            }

            Vector2 move = input.GetMovementVector();
            var controls = (move.y, move.x, move.y < -0.5f, input.IsKeyTurnHeld());
            // Na hora quando muda; sem mudança, só o reenvio que cobre pacote perdido.
            if (controls != sentControls || Time.time >= nextControlsTime)
            {
                sentControls = controls;
                nextControlsTime = Time.time + ControlsResendSeconds;
                ControlsRpc(controls.Item1, controls.Item2, controls.Item3, controls.Item4);
            }
            if (input.GetPressedGear() is { } wanted) ShiftRpc(wanted);
        }

        private void ServerUpdate(float deltaTime)
        {
            // Quem saiu da partida libera o banco.
            for (int i = 0; i < occupants.Count; i++)
                if (occupants[i] != Empty && OccupantOf(i) == null) occupants[i] = Empty;

            Player driver = OccupantOf(DriverSeat);
            if (driver == null || !driver.Stun.IsNormal) ClearControls();

            cranking.Value = !engineOn.Value && turningKey;
            ignition.Value = !cranking.Value ? (engineOn.Value ? 1f : 0f)
                : Mathf.Min(1f, ignition.Value + deltaTime / Mathf.Max(0.01f, settings.ignitionSeconds));
            if (!engineOn.Value && ignition.Value >= 1f)
            {
                engineOn.Value = true;
                cranking.Value = false;
                body.isKinematic = false;
            }
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;

            IgnorePlayers();
            if (EscapeExit.Instance != null && EscapeExit.Instance.Barrier != null)
                foreach (Collider part in colliders) Physics.IgnoreCollision(part, EscapeExit.Instance.Barrier, true);
            if (body.isKinematic) return;

            // A velocidade real entra de volta na conta: bater no muro freia de verdade.
            float forward = Vector3.Dot(body.linearVelocity, transform.forward);
            float side = Vector3.Dot(body.linearVelocity, transform.right);
            bool pulling = engineOn.Value && !braking && throttle > 0f && gear.Value != VanGear.Neutral;
            float target = !pulling ? 0f : gear.Value == VanGear.First
                ? settings.maxForwardSpeed * throttle : -settings.maxReverseSpeed * throttle;
            float rate = braking ? settings.brakeDeceleration : pulling ? settings.acceleration : settings.coastDeceleration;
            forward = Mathf.MoveTowards(forward, target, rate * Time.fixedDeltaTime);
            side = Mathf.MoveTowards(side, 0f, settings.grip * Time.fixedDeltaTime);
            body.linearVelocity = transform.forward * forward + transform.right * side;
            // Parado não gira; de ré o volante inverte, como num carro.
            body.angularVelocity = Vector3.up
                * (steer * settings.turnDegrees * Mathf.Deg2Rad * Mathf.Clamp(forward / 3f, -1f, 1f));
            speed.Value = forward;

            RamOwner();
            CheckExit();
        }

        private void CheckExit()
        {
            Vector3 position = body.position;
            bool crossed = EscapeExit.Instance != null && EscapeExit.Instance.Crossed(previousPosition, position);
            previousPosition = position;
            if (!crossed || !IsOpen || Occupants == 0) return;

            int escaped = Occupants;
            if (MatchManager.Instance != null) MatchManager.Instance.ServerEscape(escaped);
            ServerReset();
        }

        // Ninguém segura a Kombi com o corpo: ela ignora os personagens e só arremessa o dono do caminho.
        private void IgnorePlayers()
        {
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out Player player)) continue;
                CharacterController controller = player.Controller;
                if (!controller.enabled) continue;
                foreach (Collider part in colliders) Physics.IgnoreCollision(part, controller, true);
            }
        }

        private void RamOwner()
        {
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out Player player)) continue;
                if (player.Role != PlayerRole.Owner) continue;

                Vector3 position = player.transform.position;
                float elapsed = Time.time - ownerSampleTime;
                if (elapsed >= SampleSeconds)
                {
                    ownerVelocity = Vector3.ClampMagnitude((position - ownerSample) / elapsed, MaxOwnerSpeed);
                    ownerSample = position;
                    ownerSampleTime = Time.time;
                }

                Vector3 chest = position + Vector3.up * 0.9f;
                if (Vector3.Distance(ClosestPoint(chest), chest) > player.Controller.radius)
                {
                    rammed = false;
                    continue;
                }
                if (rammed || !player.Stun.IsNormal) continue;

                Vector3 away = Vector3.ProjectOnPlane(position - transform.position, Vector3.up).normalized;
                Vector3 velocity = body.GetPointVelocity(chest);
                float approach = Vector3.Dot(velocity, away);
                // Parada, ou passando de raspão, não atropela: quem corre contra ela só encosta.
                if (approach <= 1f) continue;

                if (Vector3.Dot(velocity - ownerVelocity, away) < settings.ramMinSpeed)
                {
                    player.PushRpc(away * settings.ramPush);
                    continue;
                }
                Vector3 impact = Vector3.ClampMagnitude(velocity * settings.ramImpulse, settings.ramMaxImpulse);
                rammed = player.Stun.ServerKnockOut(impact + Vector3.up * 2f);
            }
        }

        // Depois do NetworkTransform: os ocupantes grudam no banco em todas as telas.
        private void LateUpdate()
        {
            if (!IsSpawned) return;

            for (int i = 0; i < seats.Length; i++)
            {
                Player player = OccupantOf(i);
                if (player == null) continue;

                Quaternion slumped = player.Stun.IsNormal ? Quaternion.identity : Quaternion.Euler(25f, 0f, 30f);
                player.transform.SetPositionAndRotation(seats[i].position, transform.rotation * slumped);
            }
        }

        private void Animate()
        {
            engine.volume = settings.engineVolume;
            engine.pitch = 1f + Mathf.Abs(speed.Value) / settings.maxForwardSpeed;
            Toggle(engine, engineOn.Value);
            Toggle(starter, cranking.Value);
            if (visual != null)
                visual.localPosition = cranking.Value ? Random.insideUnitSphere * 0.03f : Vector3.zero;
        }

        private static void Toggle(AudioSource source, bool on)
        {
            if (on && !source.isPlaying) source.Play();
            else if (!on && source.isPlaying) source.Stop();
        }

        private AudioSource CreateSource(string sourceName, SfxKind kind)
        {
            var holder = new GameObject(sourceName);
            holder.transform.SetParent(transform, false);
            var source = holder.AddComponent<AudioSource>();
            source.clip = Sfx.Clip(kind);
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = settings.engineRange;
            source.volume = settings.engineVolume;
            return source;
        }

        private bool Sit(Player player, int seat)
        {
            occupants[seat] = player.NetworkObjectId;
            return true;
        }

        private void ClearControls()
        {
            throttle = 0f;
            steer = 0f;
            braking = false;
            turningKey = false;
        }

        private Vector3 ClosestPoint(Vector3 from)
        {
            Vector3 best = transform.position;
            float bestDistance = float.MaxValue;
            foreach (Collider part in colliders)
            {
                Vector3 point = part.ClosestPoint(from);
                float distance = (point - from).sqrMagnitude;
                if (distance >= bestDistance) continue;
                best = point;
                bestDistance = distance;
            }
            return best;
        }

        // Primeiro ponto em que um personagem cabe em pé, sem parede entre ele e a Kombi.
        private bool TryFindExit(out Vector3 position)
        {
            foreach (Transform exit in exits)
            {
                position = exit.position;
                bool blocked = false;
                foreach (Collider other in Physics.OverlapCapsule(position + Vector3.up * 0.45f,
                             position + Vector3.up * 1.45f, 0.35f, Physics.DefaultRaycastLayers,
                             QueryTriggerInteraction.Ignore))
                    blocked |= other.attachedRigidbody == null && other.GetComponentInParent<Player>() == null;
                foreach (RaycastHit hit in Physics.RaycastAll(transform.position + Vector3.up,
                             position - transform.position, Vector3.Distance(position, transform.position),
                             Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    blocked |= hit.rigidbody == null && hit.collider.GetComponentInParent<Player>() == null;
                if (!blocked) return true;
            }
            position = default;
            return false;
        }

        private Player Sender(RpcParams rpcParams) =>
            NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out NetworkClient client)
            && client.PlayerObject != null ? client.PlayerObject.GetComponent<Player>() : null;

        [Rpc(SendTo.Server)]
        private void EnterRpc(RpcParams rpcParams = default)
        {
            Player player = Sender(rpcParams);
            if (player != null) ServerEnter(player);
        }

        [Rpc(SendTo.Server)]
        private void ExitRpc(RpcParams rpcParams = default)
        {
            Player player = Sender(rpcParams);
            if (player != null) ServerExit(player);
        }

        [Rpc(SendTo.Server)]
        private void TakeWheelRpc(RpcParams rpcParams = default)
        {
            Player player = Sender(rpcParams);
            if (player != null) ServerTakeWheel(player);
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        private void ControlsRpc(float wantedThrottle, float wantedSteer, bool brake, bool key, RpcParams rpcParams = default)
        {
            Player player = Sender(rpcParams);
            if (player != null) ServerSetControls(player, wantedThrottle, wantedSteer, brake, key);
        }

        [Rpc(SendTo.Server)]
        private void ShiftRpc(VanGear wanted, RpcParams rpcParams = default)
        {
            Player player = Sender(rpcParams);
            if (player != null) ServerShift(player, wanted);
        }
    }
}
