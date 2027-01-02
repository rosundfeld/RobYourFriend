using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    public enum EscapeActivity
    {
        None,
        Digging,
        Fishing,
        Filling,
    }

    /// <summary>
    /// Fuga solo (GDD 10): cavar com a colher no ritmo ou pescar a chave com o mouse.
    /// Só o servidor decide; o cliente manda cliques e movimento do mouse.
    /// </summary>
    [RequireComponent(typeof(Cell))]
    public class CellEscape : NetworkBehaviour
    {
        private const ulong Nobody = ulong.MaxValue;
        private const float FishSendInterval = 0.05f;

        public static CellEscape Instance { get; private set; }

        [Header("Configuração")]
        [SerializeField] private CombatSettingsSO settings;

        [Header("Pontos de interação")]
        [SerializeField] private Collider digSpot;
        [SerializeField] private Collider exitMound;
        [SerializeField] private Collider poleSpot;
        [Tooltip("Onde o preso aparece ao sair pelo buraco.")]
        [SerializeField] private Transform exitPoint;

        [Header("Visual (arrume no prefab: o jogo respeita a posição e o tamanho)")]
        [Tooltip("Mancha do buraco. O tamanho no prefab é o do buraco pronto.")]
        [SerializeField] private Transform holeVisual;
        [Tooltip("Chave no prego (prefab Key). Mova-a para onde quiser.")]
        [SerializeField] private Transform key;
        [Tooltip("Ponto da chave onde o gancho encaixa (filho do prefab Key).")]
        [SerializeField] private Transform keyRing;
        [Tooltip("Vareta com gancho (prefab FishingPole). A origem dela é o ponto que encaixa; +Z é a ponta.")]
        [SerializeField] private Transform fishingPole;
        [Tooltip("De onde a vareta aponta para a argola: a mão do preso.")]
        [SerializeField] private Transform poleGrip;
        [Tooltip("Onde a chave chega quando a pescaria termina.")]
        [SerializeField] private Transform keyHand;

        private readonly NetworkVariable<ulong> diggerId = new(Nobody);
        private readonly NetworkVariable<ulong> fisherId = new(Nobody);
        private readonly NetworkVariable<ulong> fillerId = new(Nobody);
        private readonly NetworkVariable<float> dig = new();
        private readonly NetworkVariable<float> fill = new();
        private readonly NetworkVariable<Vector2> hook = new();
        private readonly NetworkVariable<bool> hooked = new();
        private readonly NetworkVariable<float> pull = new();
        private readonly NetworkVariable<bool> keyOnPeg = new(true);

        private Cell cell;
        private Vector3 keyPegLocal; // Relativa à cela, que muda de lugar com o mapa.
        private Vector3 holeSize;

        // Servidor.
        private Player digger;
        private Player fisher;
        private Player filler;
        private float lastClickTime;
        private float fillStartTime;
        private float keyReturnTime;

        // Cliente local.
        private Vector2 mouseSinceSend;
        private float nextSendTime;
        private float localClickTime = -10f;
        private bool ticked = true;
        private bool wasHooked;
        private bool wasKeyOnPeg = true;
        private bool localFilling;

        public float Dig => dig.Value;
        public float Fill => fill.Value;
        public float Pull => pull.Value;
        public bool IsHooked => hooked.Value;
        public EscapeActivity ActivityOf(Player player)
        {
            ulong id = player.NetworkObjectId;
            if (diggerId.Value == id) return EscapeActivity.Digging;
            if (fisherId.Value == id) return EscapeActivity.Fishing;
            return fillerId.Value == id ? EscapeActivity.Filling : EscapeActivity.None;
        }

        /// <summary>Cavando ou pescando: o mouse é do minijogo, o personagem fica parado.</summary>
        public static bool IsBusy(Player player) => Instance != null && Instance.IsSpawned
            && Instance.ActivityOf(player) is EscapeActivity.Digging or EscapeActivity.Fishing;

        public bool CanFill(Player player) => player.Role == PlayerRole.Owner && player.Stun.IsNormal
            && !player.Carry.IsCarrying && !cell.Contains(player.transform.position + Vector3.up * 0.9f)
            && dig.Value > 0f && IsNear(player, exitMound);

        private Vector3 KeyPeg => transform.TransformPoint(keyPegLocal);

        private void Awake()
        {
            cell = GetComponent<Cell>();
            keyPegLocal = transform.InverseTransformPoint(key.position);
            holeSize = holeVisual.localScale;
        }

        private void OnValidate() => InspectorCheck.Warn(this);

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (GameInput.Instance != null) GameInput.Instance.OnAttackAction += Click;
        }

        public override void OnNetworkDespawn()
        {
            if (GameInput.Instance != null) GameInput.Instance.OnAttackAction -= Click;
            if (Instance == this) Instance = null;
        }

        /// <summary>E olhando para um ponto da fuga. Devolve se tratou a tecla.</summary>
        public bool TryInteract(PlayerInteraction interactor, Collider target)
        {
            if (target != digSpot && target != exitMound && target != poleSpot) return false;

            Player player = interactor.GetComponent<Player>();
            if (target == exitMound)
            {
                if (!CanFill(player)) return false;
                localFilling = true;
            }
            else if (!player.Stun.IsImprisoned || player.Stun.IsInPoliceCustody) return false;

            StartRpc(interactor.NetworkObjectId, target == poleSpot ? EscapeActivity.Fishing
                : target == exitMound ? EscapeActivity.Filling : EscapeActivity.Digging);
            return true;
        }

        /// <summary>Este ponto responde ao E deste jogador agora? Só para o "[E]" discreto na mira.</summary>
        public bool CanTouch(Player player, Collider target) =>
            (target == digSpot || target == poleSpot || (target == exitMound && dig.Value >= 1f))
            && player.Stun.IsImprisoned && !player.Stun.IsInPoliceCustody && ActivityOf(player) == EscapeActivity.None;

        /// <summary>E de novo: larga a colher ou o cabo.</summary>
        public void Leave() => LeaveRpc();

        public void Click()
        {
            Player local = LocalPlayer();
            if (local == null || ActivityOf(local) != EscapeActivity.Digging) return;

            // Raspa sempre; só a batida no tempo soa funda. É assim que se descobre o ritmo.
            bool onBeat = Mathf.Abs(Time.time - localClickTime - settings.digBeat) <= settings.digBeatTolerance;
            Sfx.Play(onBeat ? SfxKind.Dig : SfxKind.Scrape, digSpot.bounds.center, onBeat ? 1f : 0.4f);
            localClickTime = Time.time;
            ticked = false;
            ClickRpc();
        }

        public void SendFishing(Vector2 mouseDelta) => FishRpc(mouseDelta);

        /// <summary>Servidor: amanhecer. Buraco tapado, chave no prego.</summary>
        public void ServerReset()
        {
            if (!IsServer) return;

            digger = fisher = filler = null;
            diggerId.Value = fisherId.Value = fillerId.Value = Nobody;
            dig.Value = fill.Value = 0f;
            ServerReturnKey();
        }

        private void Update()
        {
            if (!IsSpawned) return;

            UpdateVisual();
            UpdateLocalInput();
            if (IsServer) ServerUpdate();
        }

        private void UpdateLocalInput()
        {
            // Tique baixo na hora da próxima batida.
            if (!ticked && Time.time >= localClickTime + settings.digBeat)
            {
                ticked = true;
                Sfx.Play(SfxKind.Tick, digSpot.bounds.center, 0.25f);
            }
            if (GameInput.Instance == null) return;

            if (localFilling && !GameInput.Instance.IsInteractHeld())
            {
                localFilling = false;
                LeaveRpc();
            }

            Player local = LocalPlayer();
            if (local == null || ActivityOf(local) != EscapeActivity.Fishing)
            {
                mouseSinceSend = Vector2.zero;
                return;
            }

            // Envio em intervalo fixo: o "puxão brusco" não depende do FPS de cada um.
            mouseSinceSend += GameInput.Instance.GetLookDelta();
            if (Time.time < nextSendTime) return;
            nextSendTime = Time.time + FishSendInterval;
            if (mouseSinceSend != Vector2.zero) SendFishing(mouseSinceSend);
            mouseSinceSend = Vector2.zero;
        }

        private void ServerUpdate()
        {
            if (!keyOnPeg.Value && Time.time >= keyReturnTime) ServerReturnKey();

            // Saiu, foi solto ou se afastou: larga a atividade.
            if (diggerId.Value != Nobody && !StillPrisoner(digger, digSpot))
            {
                digger = null;
                diggerId.Value = Nobody;
            }
            if (fisherId.Value != Nobody && !StillPrisoner(fisher, poleSpot)) ServerStopFishing();

            if (fillerId.Value == Nobody) return;
            if (filler == null || !CanFill(filler) || filler.Stun.LastHitTime > fillStartTime)
            {
                ServerStopFilling();
                return;
            }

            fill.Value += Time.deltaTime / settings.fillSeconds;
            if (fill.Value < 1f) return;

            dig.Value *= 0.5f;
            ServerStopFilling();
        }

        private bool StillPrisoner(Player player, Collider spot) =>
            player != null && player.Stun.IsImprisoned && !player.Stun.IsInPoliceCustody && player.Stun.IsNormal
            && IsNear(player, spot);

        private static bool IsNear(Player player, Collider spot) => player.Interaction.IsWithinReach(spot.bounds.center);

        private void ServerStopFishing()
        {
            fisher = null;
            fisherId.Value = Nobody;
            hooked.Value = false;
            pull.Value = 0f;
        }

        private void ServerStopFilling()
        {
            filler = null;
            fillerId.Value = Nobody;
            fill.Value = 0f;
        }

        private void ServerReturnKey()
        {
            keyOnPeg.Value = true;
            hooked.Value = false;
            pull.Value = 0f;
        }

        [Rpc(SendTo.Server)]
        private void StartRpc(ulong playerId, EscapeActivity activity, RpcParams rpcParams = default)
        {
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(playerId, out NetworkObject found)) return;
            if (found.OwnerClientId != rpcParams.Receive.SenderClientId || !found.TryGetComponent(out Player player)) return;

            if (activity == EscapeActivity.Filling)
            {
                if (fillerId.Value != Nobody || !CanFill(player)) return;
                filler = player;
                fillerId.Value = playerId;
                fillStartTime = Time.time;
            }
            else if (activity == EscapeActivity.Fishing)
            {
                if (fisherId.Value != Nobody || !keyOnPeg.Value || !StillPrisoner(player, poleSpot)) return;
                fisher = player;
                fisherId.Value = playerId;
                // Gancho começa acima e longe da argola, de um lado sorteado.
                hook.Value = new Vector2(Random.value < 0.5f ? -0.5f : 0.5f, 0.8f);
            }
            else if (activity == EscapeActivity.Digging && StillPrisoner(player, digSpot))
            {
                if (dig.Value >= 1f) ServerExit(player);
                else if (diggerId.Value == Nobody) // Uma colher só.
                {
                    digger = player;
                    diggerId.Value = playerId;
                    lastClickTime = -10f;
                }
            }
        }

        private void ServerExit(Player player)
        {
            player.Stun.ServerFree();
            player.TeleportRpc(exitPoint.position);
        }

        [Rpc(SendTo.Server)]
        private void LeaveRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (digger != null && digger.OwnerClientId == sender)
            {
                digger = null;
                diggerId.Value = Nobody;
            }
            if (fisher != null && fisher.OwnerClientId == sender) ServerStopFishing();
            if (filler != null && filler.OwnerClientId == sender) ServerStopFilling();
        }

        [Rpc(SendTo.Server)]
        private void ClickRpc(RpcParams rpcParams = default)
        {
            if (digger == null || digger.OwnerClientId != rpcParams.Receive.SenderClientId) return;

            // Só conta o clique no tempo certo depois do anterior: martelar não adianta.
            float gap = Time.time - lastClickTime;
            lastClickTime = Time.time;
            if (Mathf.Abs(gap - settings.digBeat) > settings.digBeatTolerance) return;

            float speed = MatchManager.Instance != null ? MatchManager.Instance.ServerDigSpeed(digger) : 1f;
            if (IsOwnerGuarding()) speed *= settings.guardDigMultiplier;
            dig.Value = Mathf.Min(1f, dig.Value + speed * settings.digBeat / settings.digSeconds);
            if (dig.Value < 1f) return;

            digger = null;
            diggerId.Value = Nobody;
        }

        // "O cadeado está dando sopa" (GDD 10): vigiar a cela ajuda quem está dentro.
        private bool IsOwnerGuarding()
        {
            bool ownerNear = false;
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player)) continue;
                float distance = Vector3.Distance(player.transform.position, transform.position);
                if (player.Role == PlayerRole.Owner) ownerNear |= distance <= settings.guardOwnerRadius;
                else if (!player.Stun.IsImprisoned && distance <= settings.guardThiefRadius) return false;
            }
            return ownerNear;
        }

        // shortcut: confia no tamanho de cada pacote, sem limitar a frequência; rever se houver trapaça.
        [Rpc(SendTo.Server)]
        private void FishRpc(Vector2 delta, RpcParams rpcParams = default)
        {
            if (fisher == null || fisher.OwnerClientId != rpcParams.Receive.SenderClientId) return;
            if (!float.IsFinite(delta.x) || !float.IsFinite(delta.y)) return;

            bool jerk = delta.magnitude > settings.fishJerkPixels;
            if (!hooked.Value)
            {
                if (jerk) return;
                Vector2 next = hook.Value + delta * settings.fishAimSensitivity;
                hook.Value = new Vector2(Mathf.Clamp(next.x, -1f, 1f), Mathf.Clamp(next.y, -1f, 1f));
                hooked.Value = hook.Value.magnitude <= settings.fishHookRadius;
                return;
            }

            if (jerk)
            {
                ServerStopFishing();
                keyOnPeg.Value = false;
                keyReturnTime = Time.time + settings.keyReturnSeconds;
                return;
            }

            pull.Value += Mathf.Max(0f, -delta.y) / settings.fishPullPixels;
            if (pull.Value < 1f) return;

            ServerStopFishing();
            cell.ServerOpen();
        }

        private void UpdateVisual()
        {
            // O gancho pegando e a chave caindo se ouvem.
            if (hooked.Value && !wasHooked) Sfx.Play(SfxKind.Clink, keyRing.position, 0.6f);
            if (!keyOnPeg.Value && wasKeyOnPeg) Sfx.Play(SfxKind.Clink, KeyPeg, 1f);
            wasHooked = hooked.Value;
            wasKeyOnPeg = keyOnPeg.Value;

            holeVisual.gameObject.SetActive(dig.Value > 0f);
            float grown = Mathf.Lerp(0.25f, 1f, dig.Value);
            holeVisual.localScale = Vector3.Scale(holeSize, new Vector3(grown, 1f, grown));

            key.gameObject.SetActive(keyOnPeg.Value);
            key.position = Vector3.Lerp(KeyPeg, keyHand.position, pull.Value);

            bool fishing = fisherId.Value != Nobody;
            fishingPole.gameObject.SetActive(fishing);
            // A vareta está na mão: a encostada some para não tapar a chave.
            poleSpot.GetComponent<Renderer>().enabled = !fishing;
            if (!fishing) return;

            // O preso olha para +x, então a direita dele é -z.
            Vector3 tip = keyRing.position;
            if (!hooked.Value) tip += -transform.forward * (hook.Value.x * 0.5f) + Vector3.up * (hook.Value.y * 0.5f);
            fishingPole.SetPositionAndRotation(tip, Quaternion.LookRotation(tip - poleGrip.position));
        }

        private Player LocalPlayer()
        {
            NetworkObject playerObject = NetworkManager.LocalClient?.PlayerObject;
            return playerObject != null && playerObject.TryGetComponent(out Player player) ? player : null;
        }
    }
}
