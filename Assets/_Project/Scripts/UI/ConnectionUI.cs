using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Menu de Host/Entrar e a mira. Só exibe e repassa cliques.</summary>
    public class ConnectionUI : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private ConnectionManager connectionManager;
        [Tooltip("Câmera usada enquanto não há jogador local.")]
        [SerializeField] private Camera menuCamera;

        [Header("Elementos")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject crosshair;
        [Tooltip("Código da sala, para Entrar.")]
        [SerializeField] private InputField addressField;
        [SerializeField] private Toggle ownerToggle;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Text statusText;
        [Tooltip("Cancela a busca ou sai da partida. Aparece com o cursor solto (Esc).")]
        [SerializeField] private Button disconnectButton;

        private bool joinedMatch;
        private string connecting; // Mensagem enquanto a conexão está em andamento.
        private float connectingSince;

        private void Awake()
        {
            hostButton.onClick.AddListener(OnHostClicked);
            joinButton.onClick.AddListener(OnJoinClicked);
            disconnectButton.onClick.AddListener(connectionManager.Disconnect);
            Player.OnLocalPlayerSpawned += Player_OnLocalPlayerSpawned;
            Player.OnLocalPlayerDespawned += Player_OnLocalPlayerDespawned;
            // O campo veio da conexão por IP: a cena ainda traz o endereço preenchido.
            addressField.text = string.Empty;
            if (addressField.placeholder is Text placeholder) placeholder.text = "Código da sala";
            ShowMenu(true);
        }

        private void Start() => NetworkManager.Singleton.OnClientStopped += NetworkManager_OnClientStopped;

        private void OnDestroy()
        {
            Player.OnLocalPlayerSpawned -= Player_OnLocalPlayerSpawned;
            Player.OnLocalPlayerDespawned -= Player_OnLocalPlayerDespawned;
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnClientStopped -= NetworkManager_OnClientStopped;
        }

        private void Update()
        {
            NetworkManager network = NetworkManager.Singleton;
            bool visible = network != null && network.IsListening && Cursor.lockState != CursorLockMode.Locked;
            disconnectButton.gameObject.SetActive(visible);

            // Relay e sessão levam segundos: o relógio mostra que não travou.
            if (connecting != null)
                statusText.text = $"{connecting} {Mathf.FloorToInt(Time.unscaledTime - connectingSince)} s  (Esc e Desconectar cancelam)";
        }

        private void OnHostClicked() => Connect(connectionManager.HostAsync, "Criando sala...");

        private void OnJoinClicked()
        {
            string code = addressField.text;
            if (string.IsNullOrWhiteSpace(code)) statusText.text = "Digite o código da sala.";
            else Connect(() => connectionManager.JoinAsync(code), "Entrando na sala...");
        }

        private async void Connect(Func<Task> connect, string message)
        {
            connectionManager.WantsOwner = ownerToggle.isOn;
            connecting = message;
            connectingSince = Time.unscaledTime;
            SetButtons(false);
            try
            {
                await connect();
            }
            catch (Exception exception)
            {
                connecting = null;
                Debug.LogWarning($"Não conectou: {exception}");
                if (statusText == null) return;
                statusText.text = Describe(exception);
                SetButtons(true);
            }
        }

        private static string Describe(Exception exception)
        {
            string reason = NetworkManager.Singleton.DisconnectReason;
            if (reason != null && reason.Contains(ConnectionManager.RoomFullReason)) return ConnectionManager.RoomFullReason;
            if (exception is SessionException { Error: SessionError.SessionNotFound }) return "Nenhuma sala com esse código.";
            return "Não foi possível conectar. Verifique a internet e tente de novo.";
        }

        private void NetworkManager_OnClientStopped(bool wasHost)
        {
            connecting = null;
            string reason = NetworkManager.Singleton.DisconnectReason;
            // O Netcode preenche o motivo com texto técnico: só mostramos o que o nosso servidor mandou.
            if (reason != null && reason.Contains(ConnectionManager.RoomFullReason)) statusText.text = ConnectionManager.RoomFullReason;
            else statusText.text = joinedMatch || wasHost ? "Você saiu da partida." : "Nenhuma partida encontrada.";
            joinedMatch = false;
            ShowMenu(true);
        }

        private void Player_OnLocalPlayerSpawned(Player player)
        {
            joinedMatch = true;
            connecting = null;
            ShowMenu(false);
        }

        private void Player_OnLocalPlayerDespawned()
        {
            // Ao fechar o jogo os objetos são destruídos em qualquer ordem.
            if (menuPanel != null) ShowMenu(true);
        }

        private void ShowMenu(bool visible)
        {
            if (menuCamera != null) menuCamera.gameObject.SetActive(visible);
            menuPanel.SetActive(visible);
            crosshair.SetActive(!visible);
            SetButtons(visible);
        }

        private void SetButtons(bool interactable)
        {
            hostButton.interactable = interactable;
            joinButton.interactable = interactable;
        }
    }
}
