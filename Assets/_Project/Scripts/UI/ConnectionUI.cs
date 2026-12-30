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
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Text statusText;

        private void Awake()
        {
            hostButton.onClick.AddListener(OnHostClicked);
            joinButton.onClick.AddListener(OnJoinClicked);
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

        private void OnHostClicked() => ShowResult(connectionManager.StartHost(), "Criando partida...");

        private void OnJoinClicked() => ShowResult(connectionManager.StartClient(addressField.text), "Conectando...");

        private void ShowResult(bool started, string message)
        {
            statusText.text = started ? message : "Não foi possível iniciar (porta em uso?).";
            SetButtons(!started);
        }

        private void NetworkManager_OnClientStopped(bool wasHost)
        {
            string reason = NetworkManager.Singleton.DisconnectReason;
            statusText.text = string.IsNullOrEmpty(reason) ? "Desconectado." : reason;
            ShowMenu(true);
        }

        private void Player_OnLocalPlayerSpawned(Player player) => ShowMenu(false);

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
