using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    public enum MatchPhase
    {
        Waiting,
        Preparation,
        Night,
        Results,
        Shop,
        Finished,
    }

    /// <summary>
    /// Partida de 3 noites. Só o servidor muda de fase; os outros sistemas apenas consultam.
    /// Em Waiting o jogo fica livre, até o host apertar Enter.
    /// </summary>
    public partial class MatchManager : NetworkBehaviour
    {
        public static MatchManager Instance { get; private set; }

        [Header("Configuração")]
        [SerializeField] private MatchSettingsSO settings;

        [Header("Cena")]
        [SerializeField] private Kombi kombi;
        [SerializeField] private Cell cell;
        [SerializeField] private LootSpawner lootSpawner;
        [SerializeField] private Van van;
        [Tooltip("Para onde os jogadores voltam no começo de cada noite.")]
        [SerializeField] private Transform[] spawnPoints;

        private readonly NetworkVariable<MatchPhase> phase = new();
        private readonly NetworkVariable<int> night = new();
        private readonly NetworkVariable<int> secondsLeft = new();
        private readonly NetworkVariable<bool> thievesWon = new();
        private readonly NetworkVariable<bool> escapeOpen = new();
        private readonly NetworkVariable<int> escaped = new();
        private readonly NetworkVariable<bool> allArrested = new();

        private float timer; // Servidor.
        private bool forceEscape;
        private double policeArrival; // Zero: há ladrão livre, sem contagem.

        public MatchPhase Phase => phase.Value;
        public int Night => night.Value;
        public int Nights => settings.nights;
        public int SecondsLeft => secondsLeft.Value;
        public bool ThievesWon => thievesWon.Value;
        /// <summary>Todo o saque da noite foi entregue: a Kombi pode fugir.</summary>
        public bool EscapeOpen => escapeOpen.Value;
        public int EscapeUnlockLoot => settings.escapeUnlockLoot;
        /// <summary>Ladrões que fugiram na última noite encerrada.</summary>
        public int Escaped => escaped.Value;
        /// <summary>A última noite acabou com todos os ladrões levados pela polícia.</summary>
        public bool AllArrested => allArrested.Value;
        public int EscapeBonus => escaped.Value * settings.escapeBonus;
        /// <summary>Fora disso ninguém acumula Zonzeira nem deposita saque.</summary>
        public bool IsPlaying => Phase is MatchPhase.Waiting or MatchPhase.Night;

        private void OnValidate()
        {
            if (gameObject.scene.IsValid()) InspectorCheck.Warn(this); // As referências são ligadas na cena.
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer && (settings == null || kombi == null)) // O cliente não usa a zona de entrega.
            {
                Debug.LogError($"{name}: ligue \"settings\" e \"kombi\" no MatchManager. Partida desativada.", this);
                enabled = false;
                return;
            }
            Instance = this;
            if (IsServer) ServerResetSession();
            SpawnMap();
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            mapSeed.OnValueChanged -= OnMapSeed;
            ClearBells();
            ClearSoaps();
        }

        // A cena não recarrega entre uma sala e outra: os valores da sessão anterior continuam aqui.
        private void ServerResetSession()
        {
            phase.Value = MatchPhase.Waiting;
            night.Value = secondsLeft.Value = escaped.Value = 0;
            escapeOpen.Value = thievesWon.Value = allArrested.Value = false;
            timer = 0f;
            forceEscape = false;
            policeArrival = 0d;
            dog = null;
            buckets.Clear();
            captured.Clear();
            thiefCash.Value = ownerCash.Value = bellStock.Value = soapStock.Value = bucketsOut.Value = 0;
            spoon.Value = padlock.Value = dogBought.Value = dogPosted.Value = false;
            spoonUser = NoPlayer;
            rubberOrdered.Value = 0;
            cart.Value = false;
            rubbers.Clear();
            jailed.Clear();
            bells.Clear();
            soaps.Clear();
            soapTilts.Clear();
            onBell.Clear();
            onSoap.Clear();
            lastPositions.Clear();
        }

        private void Update()
        {
            if (!IsSpawned) return;
            UpdateShopInput();
            SyncBells();
            SyncSoaps();
            if (!IsServer) return;

            escapeOpen.Value = Phase == MatchPhase.Night && (forceEscape || kombi.StolenTonight >= settings.escapeUnlockLoot);

            if (Phase is MatchPhase.Waiting or MatchPhase.Finished)
            {
                if (GameInput.Instance != null && GameInput.Instance.WasStartPressed()) ServerStartMatch();
                return;
            }

            // Sem dono ou sem ladrão a partida é anulada.
            if (!HasRole(PlayerRole.Owner) || !HasRole(PlayerRole.Thief))
            {
                phase.Value = MatchPhase.Waiting;
                escapeOpen.Value = false;
                ServerResetShop();
                Dawn(); // Ninguém fica preso numa partida anulada.
                return;
            }

            if (Phase is MatchPhase.Preparation or MatchPhase.Night) kombi.ServerRaiseGoal(ThiefCount());

            if (Phase == MatchPhase.Night)
            {
                ServerTrackCaptures();
                ServerTrackJailed();
                ServerCheckBells();
                ServerCheckSoaps();
                ServerUpdatePolice();
            }

            if (Phase == MatchPhase.Night && AreAllThievesInCustody())
            {
                allArrested.Value = true;
                escaped.Value = 0;
                EndNight();
                return;
            }

            timer -= Time.deltaTime;
            secondsLeft.Value = Mathf.Max(0, Mathf.CeilToInt(timer));
            if (timer > 0f) return;

            switch (Phase)
            {
                case MatchPhase.Preparation:
                    Enter(MatchPhase.Night, settings.nightSeconds);
                    break;
                case MatchPhase.Night:
                    escaped.Value = 0;
                    EndNight();
                    break;
                case MatchPhase.Results:
                    Enter(MatchPhase.Shop, settings.shopSeconds);
                    break;
                case MatchPhase.Shop:
                    night.Value++;
                    StartNight();
                    break;
            }
        }

        /// <summary>Servidor. Precisa de um dono e um ladrão.</summary>
        public void ServerStartMatch()
        {
            if (!IsServer || Phase is not (MatchPhase.Waiting or MatchPhase.Finished)) return;
            if (!HasRole(PlayerRole.Owner) || !HasRole(PlayerRole.Thief)) return;

            ServerNewMap();
            kombi.ServerReset();
            ServerResetShop();
            night.Value = 1;
            escaped.Value = 0;
            StartNight();
        }

        /// <summary>Servidor: a Kombi saiu do mapa com tantos ladrões dentro. Encerra a noite.</summary>
        public void ServerEscape(int thieves)
        {
            // A fase muda aqui mesmo: o bônus não tem como ser pago duas vezes.
            if (!IsServer || Phase != MatchPhase.Night || thieves <= 0) return;

            escaped.Value = thieves;
            kombi.ServerAddBonus(thieves * settings.escapeBonus);
            EndNight();
        }

        // A meta só é conferida no fim da noite: fuga ou amanhecer.
        private void EndNight()
        {
            escapeOpen.Value = false;
            if (kombi.IsGoalReached) Finish(true);
            else if (night.Value >= settings.nights) Finish(false);
            else
            {
                ServerPayNight();
                Dawn();
                Enter(MatchPhase.Results, settings.resultsSeconds);
            }
        }

        /// <summary>Atalho de teste: menu do componente, em Play, durante a noite.</summary>
        [ContextMenu("Liberar fuga (host)")]
        private void DebugOpenEscape() => forceEscape = true;

        // A polícia só vem quando não sobra ladrão solto; um que escape cancela a contagem.
        private void ServerUpdatePolice()
        {
            float seconds = 0f;
            bool allArrestedNow = true;
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player) || player.Role != PlayerRole.Thief) continue;
                // Sozinho não há quem resgate: dá tempo de cavar.
                seconds = ThiefCount() == 1 ? player.Stun.Settings.soloPoliceSeconds : player.Stun.Settings.policeSeconds;
                allArrestedNow &= player.Stun.IsImprisoned;
            }

            if (seconds <= 0f || !allArrestedNow) policeArrival = 0d;
            else if (policeArrival <= 0d) policeArrival = NetworkManager.ServerTime.Time + seconds;

            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
                if (playerObject.TryGetComponent(out Player player) && player.Role == PlayerRole.Thief)
                    player.Stun.ServerSetPoliceArrival(policeArrival);
        }

        private bool AreAllThievesInCustody()
        {
            bool any = false;
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player) || player.Role != PlayerRole.Thief) continue;
                if (!player.Stun.IsInPoliceCustody) return false;
                any = true;
            }
            return any;
        }

        // Recomeço limpo: ninguém preso ou zonzo, saque reposto, todos no ponto de nascimento.
        private void StartNight()
        {
            forceEscape = false;
            captured.Clear();
            kombi.ServerStartNight();
            kombi.ServerScaleGoal(ThiefCount());
            allArrested.Value = false;
            policeArrival = 0d;
            Dawn();
            ServerDogGoHome();
            ServerDeliverRubberChickens();
            jailed.Clear();
            if (lootSpawner != null) lootSpawner.ServerRespawn(night.Value >= settings.nights, night.Value == 1);

            int index = 0;
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (spawnPoints.Length == 0 || !playerObject.TryGetComponent(out Player player)) continue;
                // O dono começa na porta de casa: a Kombi dos ladrões fica do outro lado do mapa.
                player.TeleportRpc(player.Role == PlayerRole.Owner && map != null && map.Layout != null
                    ? map.Layout.OwnerStart + Vector3.up * 0.1f
                    : spawnPoints[index++ % spawnPoints.Length].position);
            }

            Enter(MatchPhase.Preparation, settings.preparationSeconds);
        }

        // Amanhecer: presos soltos, corpos de pé.
        private void Dawn()
        {
            if (cell != null) cell.ServerReset();
            if (van != null) van.ServerReset();
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player)) continue;
                player.Carry.ServerDropAll();
                player.Stun.ServerReset();
                if (player.TryGetComponent(out Shotgun shotgun)) shotgun.ServerRefill();
            }
        }

        private void Finish(bool thieves)
        {
            Dawn();
            thievesWon.Value = thieves;
            Enter(MatchPhase.Finished, 0f);
        }

        private void Enter(MatchPhase next, float seconds)
        {
            timer = seconds;
            secondsLeft.Value = Mathf.CeilToInt(seconds);
            phase.Value = next;
        }

        private readonly HashSet<string> jailed = new(); // Servidor: quem está preso, para quem cair e voltar.

        /// <summary>Servidor: alguém entrou. Sair do jogo não é jeito de sair da cela.</summary>
        public void ServerRejoin(Player player)
        {
            if (!IsServer || Phase != MatchPhase.Night || cell == null) return;
            if (!string.IsNullOrEmpty(player.PersistentKey) && jailed.Contains(player.PersistentKey)) cell.ServerRejail(player);
        }

        private void ServerTrackJailed()
        {
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player) || string.IsNullOrEmpty(player.PersistentKey)) continue;
                if (player.Stun.IsImprisoned) jailed.Add(player.PersistentKey);
                else jailed.Remove(player.PersistentKey);
            }
        }

        private int ThiefCount()
        {
            int count = 0;
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
                if (playerObject.TryGetComponent(out Player player) && player.Role == PlayerRole.Thief) count++;
            return count;
        }

        private bool HasRole(PlayerRole role)
        {
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
                if (playerObject.TryGetComponent(out Player player) && player.Role == role) return true;
            return false;
        }
    }
}
