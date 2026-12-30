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
        Finished,
    }

    /// <summary>
    /// Partida de 3 noites. Só o servidor muda de fase; os outros sistemas apenas consultam.
    /// Em Waiting o jogo fica livre, até o host apertar Enter.
    /// </summary>
    public class MatchManager : NetworkBehaviour
    {
        public static MatchManager Instance { get; private set; }

        [Header("Configuração")]
        [SerializeField] private MatchSettingsSO settings;

        [Header("Cena")]
        [SerializeField] private Kombi kombi;
        [SerializeField] private Cell cell;
        [SerializeField] private LootSpawner lootSpawner;
        [Tooltip("Para onde os jogadores voltam no começo de cada noite.")]
        [SerializeField] private Transform[] spawnPoints;

        private readonly NetworkVariable<MatchPhase> phase = new();
        private readonly NetworkVariable<int> night = new();
        private readonly NetworkVariable<int> secondsLeft = new();
        private readonly NetworkVariable<bool> thievesWon = new();

        private float timer; // Servidor.

        public MatchPhase Phase => phase.Value;
        public int Night => night.Value;
        public int Nights => settings.nights;
        public int SecondsLeft => secondsLeft.Value;
        public bool ThievesWon => thievesWon.Value;
        /// <summary>Fora disso ninguém acumula Zonzeira nem deposita saque.</summary>
        public bool IsPlaying => Phase is MatchPhase.Waiting or MatchPhase.Night;

        public override void OnNetworkSpawn() => Instance = this;

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;

            if (Phase is MatchPhase.Waiting or MatchPhase.Finished)
            {
                if (GameInput.Instance != null && GameInput.Instance.WasStartPressed()) ServerStartMatch();
                return;
            }

            // Sem dono a partida é anulada.
            if (!HasRole(PlayerRole.Owner))
            {
                phase.Value = MatchPhase.Waiting;
                return;
            }

            if (Phase == MatchPhase.Night && kombi.IsGoalReached)
            {
                Finish(true);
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
                case MatchPhase.Night when night.Value >= settings.nights:
                    Finish(false);
                    break;
                case MatchPhase.Night:
                    Dawn();
                    Enter(MatchPhase.Results, settings.resultsSeconds);
                    break;
                case MatchPhase.Results:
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

            kombi.ServerReset();
            night.Value = 1;
            StartNight();
        }

        // Recomeço limpo: ninguém preso ou zonzo, saque reposto, todos no ponto de nascimento.
        private void StartNight()
        {
            Dawn();
            if (lootSpawner != null) lootSpawner.ServerRespawn();

            int index = 0;
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (spawnPoints.Length == 0 || !playerObject.TryGetComponent(out Player player)) continue;
                player.TeleportRpc(spawnPoints[index++ % spawnPoints.Length].position);
            }
            foreach (Slipper slipper in FindObjectsByType<Slipper>(FindObjectsSortMode.None)) slipper.ServerReturn();

            Enter(MatchPhase.Preparation, settings.preparationSeconds);
        }

        // Amanhecer: presos soltos, corpos de pé.
        private void Dawn()
        {
            if (cell != null) cell.ServerReset();
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
            {
                if (!playerObject.TryGetComponent(out Player player)) continue;
                player.Carry.ServerDropAll();
                player.Stun.ServerReset();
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

        private bool HasRole(PlayerRole role)
        {
            foreach (NetworkObject playerObject in NetworkManager.SpawnManager.PlayerObjects)
                if (playerObject.TryGetComponent(out Player player) && player.Role == role) return true;
            return false;
        }
    }
}
