using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Inicia host ou cliente e aprova quem entra. A UI só chama estes métodos.
    /// shortcut: conexão direta por IP (mesma máquina ou rede local); trocar por Relay para jogar pela internet.
    /// </summary>
    public class ConnectionManager : MonoBehaviour
    {
        public const string RoomFullReason = "Sala cheia.";

        [Header("Conexão")]
        [SerializeField] private ushort port = 7777;
        [Range(2, 5)][SerializeField] private int maxPlayers = 5;
        [Tooltip("Quantos segundos o botão Entrar procura a partida antes de desistir.")]
        [Range(3, 30)][SerializeField] private int connectTimeoutSeconds = 8;


        [Header("Spawn")]
        [SerializeField] private Transform[] spawnPoints;

        private readonly HashSet<ulong> ownerRequests = new();
        private ulong? ownerClientId;

        /// <summary>Marcado pela UI antes de criar ou entrar. Só existe um dono por partida.</summary>
        public bool WantsOwner { get; set; }

        private void Start()
        {
            NetworkManager.Singleton.OnClientConnectedCallback += NetworkManager_OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += NetworkManager_OnClientDisconnect;
        }

        private void OnDestroy()
        {
            if (NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnClientConnectedCallback -= NetworkManager_OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= NetworkManager_OnClientDisconnect;
        }

        public bool StartHost()
        {
            ownerRequests.Clear();
            ownerClientId = null;
            SetConnectionData();
            // O host escuta em todas as interfaces, para aceitar quem vem da rede local.
            Configure("127.0.0.1", "0.0.0.0");
            NetworkManager.Singleton.ConnectionApprovalCallback = ApproveConnection;
            return NetworkManager.Singleton.StartHost();
        }

        public bool StartClient(string address)
        {
            SetConnectionData();
            Configure(string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim(), null);
            return NetworkManager.Singleton.StartClient();
        }

        public void Disconnect() => NetworkManager.Singleton.Shutdown();

        private void SetConnectionData() =>
            NetworkManager.Singleton.NetworkConfig.ConnectionData = new[] { (byte)(WantsOwner ? PlayerRole.Owner : PlayerRole.Thief) };

        private void NetworkManager_OnClientConnected(ulong clientId)
        {
            if (!NetworkManager.Singleton.IsServer || ownerClientId != null || !ownerRequests.Contains(clientId)) return;

            NetworkObject playerObject = NetworkManager.Singleton.ConnectedClients[clientId].PlayerObject;
            if (playerObject == null || !playerObject.TryGetComponent(out Player player)) return;

            ownerClientId = clientId;
            player.ServerSetRole(PlayerRole.Owner);
        }

        private void NetworkManager_OnClientDisconnect(ulong clientId)
        {
            ownerRequests.Remove(clientId);
            if (ownerClientId == clientId) ownerClientId = null;
        }

        private void Configure(string address, string listenAddress)
        {
            var transport = (UnityTransport)NetworkManager.Singleton.NetworkConfig.NetworkTransport;
            transport.SetConnectionData(address, port, listenAddress);
            // Uma tentativa por segundo.
            transport.ConnectTimeoutMS = 1000;
            transport.MaxConnectAttempts = connectTimeoutSeconds;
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

            if (spawnPoints.Length == 0) return;
            Transform spawnPoint = spawnPoints[slot % spawnPoints.Length];
            response.Position = spawnPoint.position;
            response.Rotation = spawnPoint.rotation;
        }
    }
}
