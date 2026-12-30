using Unity.Netcode;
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
        [SerializeField] private InputField addressField;
        [SerializeField] private Toggle ownerToggle;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Text statusText;
        [Tooltip("Cancela a busca ou sai da partida. Aparece com o cursor solto (Esc).")]
        [SerializeField] private Button disconnectButton;

        private bool joinedMatch;

        private void Awake()
        {
            hostButton.onClick.AddListener(OnHostClicked);
            joinButton.onClick.AddListener(OnJoinClicked);
            disconnectButton.onClick.AddListener(connectionManager.Disconnect);
            Player.OnLocalPlayerSpawned += Player_OnLocalPlayerSpawned;
            Player.OnLocalPlayerDespawned += Player_OnLocalPlayerDespawned;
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
        }

        private void OnHostClicked()
        {
            connectionManager.WantsOwner = ownerToggle.isOn;
            ShowResult(connectionManager.StartHost(), "Criando partida...");
        }

        private void OnJoinClicked()
        {
            connectionManager.WantsOwner = ownerToggle.isOn;
            ShowResult(connectionManager.StartClient(addressField.text), "Conectando...");
        }

        private void ShowResult(bool started, string message)
        {
            statusText.text = started ? message : "Não foi possível iniciar (porta em uso?).";
            SetButtons(!started);
        }

        private void NetworkManager_OnClientStopped(bool wasHost)
        {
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
