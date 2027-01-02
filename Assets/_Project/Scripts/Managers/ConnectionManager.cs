using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Cria ou entra em uma sala (Lobby + Relay, por código), aprova quem entra e liga a voz.
    /// A UI só chama estes métodos. O serviço de sessões é quem inicia o host ou o cliente do Netcode.
    /// </summary>
    public class ConnectionManager : MonoBehaviour
    {
        public const string RoomFullReason = "Sala cheia.";

        [Header("Conexão")]
        [Range(2, 5)][SerializeField] private int maxPlayers = 5;

        [Header("Voz")]
        [SerializeField] private VoiceChat voice = new();

        [Header("Spawn")]
        [SerializeField] private Transform[] spawnPoints;

        private readonly HashSet<ulong> ownerRequests = new();
        private readonly Dictionary<ulong, string> playerKeys = new();
        private ulong? ownerClientId;
        private ISession session;

        /// <summary>Marcado pela UI antes de criar ou entrar. Só existe um dono por partida.</summary>
        public bool WantsOwner { get; set; }

        /// <summary>Código que os amigos digitam para entrar. Vazio fora de uma sala.</summary>
        public string RoomCode => session?.Code ?? string.Empty;
        public string VoiceStatus => voice.Status;
        public string RadioState => voice.RadioState;
        public bool IsRadioOnAir => voice.IsRadioOnAir;

        private void Start()
        {
            NetworkManager.Singleton.OnClientConnectedCallback += NetworkManager_OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += NetworkManager_OnClientDisconnect;
            NetworkManager.Singleton.OnClientStopped += NetworkManager_OnClientStopped;
        }

        private void Update() => voice.Tick();

        private void OnDestroy()
        {
            if (NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnClientConnectedCallback -= NetworkManager_OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= NetworkManager_OnClientDisconnect;
            NetworkManager.Singleton.OnClientStopped -= NetworkManager_OnClientStopped;
        }

        public async Task HostAsync()
        {
            await SignInAsync();
            ownerRequests.Clear();
            ownerClientId = null;
            SetConnectionData();
            NetworkManager.Singleton.ConnectionApprovalCallback = ApproveConnection;
            var options = new SessionOptions { MaxPlayers = maxPlayers }.WithRelayNetwork();
            Enter(await MultiplayerService.Instance.CreateSessionAsync(options));
        }

        public async Task JoinAsync(string code)
        {
            await SignInAsync();
            SetConnectionData();
            Enter(await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant()));
        }

        public void Disconnect()
        {
            // Ainda entrando não há sessão: derrubar o Netcode cancela a tentativa.
            if (session == null) NetworkManager.Singleton.Shutdown();
            else _ = LeaveAsync();
        }

        private static async Task SignInAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                // Um jogador anônimo por cópia do jogo, senão os Virtual Players entram como a mesma pessoa.
                // shortcut: dois executáveis iguais da mesma pasta dividem o jogador; usar login de verdade quando houver perfil.
                string profile = Hash128.Compute(Application.dataPath).ToString().Substring(0, 30);
                await UnityServices.InitializeAsync(new InitializationOptions().SetProfile(profile));
            }
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private void Enter(ISession joined)
        {
            session = joined;
            GUIUtility.systemCopyBuffer = joined.Code;
            _ = voice.JoinAsync(joined.Id);
        }

        private async Task LeaveAsync()
        {
            ISession leaving = session;
            session = null;
            _ = voice.LeaveAsync();
            if (leaving == null) return;

            try
            {
                await leaving.LeaveAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Erro ao sair da sala: {exception}");
            }
        }

        // O host caiu ou o servidor nos tirou: sai também da sala e da voz.
        private void NetworkManager_OnClientStopped(bool wasHost) => _ = LeaveAsync();

        // Primeiro byte: o papel pedido. O resto identifica a pessoa, para reconhecer quem volta.
        private void SetConnectionData()
        {
            var data = new List<byte> { (byte)(WantsOwner ? PlayerRole.Owner : PlayerRole.Thief) };
            data.AddRange(System.Text.Encoding.ASCII.GetBytes(AuthenticationService.Instance.PlayerId ?? string.Empty));
            NetworkManager.Singleton.NetworkConfig.ConnectionData = data.ToArray();
        }

        private void NetworkManager_OnClientConnected(ulong clientId)
        {
            if (!NetworkManager.Singleton.IsServer) return;
            ServerRestore(clientId);
            if (ownerClientId != null || !ownerRequests.Contains(clientId)) return;

            NetworkObject playerObject = NetworkManager.Singleton.ConnectedClients[clientId].PlayerObject;
            if (playerObject == null || !playerObject.TryGetComponent(out Player player)) return;

            ownerClientId = clientId;
            player.ServerSetRole(PlayerRole.Owner);
        }

        private void ServerRestore(ulong clientId)
        {
            if (!playerKeys.TryGetValue(clientId, out string key)) return;
            NetworkObject playerObject = NetworkManager.Singleton.ConnectedClients[clientId].PlayerObject;
            if (playerObject == null || !playerObject.TryGetComponent(out Player player)) return;

            player.PersistentKey = key;
            if (MatchManager.Instance != null) MatchManager.Instance.ServerRejoin(player);
        }

        private void NetworkManager_OnClientDisconnect(ulong clientId)
        {
            playerKeys.Remove(clientId);
            ownerRequests.Remove(clientId);
            if (ownerClientId == clientId) ownerClientId = null;
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            int slot = NetworkManager.Singleton.ConnectedClientsIds.Count;
            response.Approved = slot < maxPlayers;
            response.CreatePlayerObject = response.Approved;
            if (!response.Approved)
            {
                response.Reason = RoomFullReason;
                return;
            }

            // O pedido vem do cliente: o servidor aceita no máximo um dono.
            if (request.Payload.Length > 0 && request.Payload[0] == (byte)PlayerRole.Owner)
                ownerRequests.Add(request.ClientNetworkId);

            if (request.Payload.Length > 1)
                playerKeys[request.ClientNetworkId] =
                    System.Text.Encoding.ASCII.GetString(request.Payload, 1, request.Payload.Length - 1);

            if (spawnPoints.Length == 0) return;
            Transform spawnPoint = spawnPoints[slot % spawnPoints.Length];
            response.Position = spawnPoint.position;
            response.Rotation = spawnPoint.rotation;
        }
    }
}
