using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Acompanha o jogador local e avisa os widgets. Não desenha nada.</summary>
    public class HudRoot : MonoBehaviour
    {
        [Header("Cena")]
        [SerializeField] private Cell cell;
        [SerializeField] private Kombi kombi;

        [Header("Widgets")]
        [SerializeField] private HudWidget[] widgets;
        [Tooltip("Segundos entre atualizações de texto e barras.")]
        [SerializeField, Range(0f, 0.2f)] private float refreshSeconds = 0.05f;

        private float nextRefresh;

        public Cell Cell => cell;
        public Kombi Kombi => kombi;
        public ConnectionManager Connection { get; private set; }
        public Player LocalPlayer { get; private set; }

        private void Awake()
        {
            Connection = FindAnyObjectByType<ConnectionManager>();
            Player.OnLocalPlayerSpawned += Player_OnLocalPlayerSpawned;
            Player.OnLocalPlayerDespawned += Player_OnLocalPlayerDespawned;
            foreach (HudWidget widget in widgets)
            {
                widget.Initialize(this);
                widget.Hide();
            }
        }

        private void OnDestroy()
        {
            Player.OnLocalPlayerSpawned -= Player_OnLocalPlayerSpawned;
            Player.OnLocalPlayerDespawned -= Player_OnLocalPlayerDespawned;
        }

        private void Update()
        {
            if (LocalPlayer == null || Time.unscaledTime < nextRefresh) return;

            nextRefresh = Time.unscaledTime + refreshSeconds;
            foreach (HudWidget widget in widgets) widget.Refresh(LocalPlayer);
        }

        private void Player_OnLocalPlayerSpawned(Player player)
        {
            LocalPlayer = player;
            foreach (HudWidget widget in widgets) widget.Bind(player);
        }

        private void Player_OnLocalPlayerDespawned()
        {
            LocalPlayer = null;
            foreach (HudWidget widget in widgets)
            {
                if (widget == null) continue;
                widget.Unbind();
                widget.Hide();
            }
        }
    }
}
