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
        [Header("Conexão")]
        [SerializeField] private ushort port = 7777;
        [Range(2, 5)][SerializeField] private int maxPlayers = 5;


        [Header("Spawn")]
        [SerializeField] private Transform[] spawnPoints;

        public bool StartHost()
        {
            // O host escuta em todas as interfaces, para aceitar quem vem da rede local.
            Configure("127.0.0.1", "0.0.0.0");
            NetworkManager.Singleton.ConnectionApprovalCallback = ApproveConnection;
            return NetworkManager.Singleton.StartHost();
        }

        public bool StartClient(string address)
        {
            Configure(string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim(), null);
            return NetworkManager.Singleton.StartClient();
        }

        private void Configure(string address, string listenAddress)
        {
            var transport = (UnityTransport)NetworkManager.Singleton.NetworkConfig.NetworkTransport;
            transport.SetConnectionData(address, port, listenAddress);
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            int slot = NetworkManager.Singleton.ConnectedClientsIds.Count;
            response.Approved = slot < maxPlayers;
            response.CreatePlayerObject = response.Approved;
            if (!response.Approved)
            {
                response.Reason = "Sala cheia.";
                return;
            }

            if (spawnPoints.Length == 0) return;
            Transform spawnPoint = spawnPoints[slot % spawnPoints.Length];
            response.Position = spawnPoint.position;
            response.Rotation = spawnPoint.rotation;
        }
    }
}
