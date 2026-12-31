using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Avisos curtos que somem sozinhos: entregas, golpes, fuga e motor.</summary>
    public class NotificationWidget : HudWidget
    {
        [Header("Linhas, da mais nova para a mais antiga")]
        [SerializeField] private Text[] lines;

        [Header("Ajuste")]
        [SerializeField, Min(0.5f)] private float seconds = 3f;

        private readonly List<(string text, float until)> notices = new();
        private PlayerGrabber grabber;
        private Player local;
        private bool wasOpen;
        private bool wasEngineOn;

        private void OnEnable() => Kombi.OnDeposit += Kombi_OnDeposit;
        private void OnDisable() => Kombi.OnDeposit -= Kombi_OnDeposit;

        public override void Bind(Player player)
        {
            local = player;
            grabber = player.GetComponent<PlayerGrabber>();
            if (grabber == null) return;
            grabber.OnLostGrip += Grabber_OnLostGrip;
            grabber.OnHit += Grabber_OnHit;
        }

        public override void Unbind()
        {
            if (grabber != null)
            {
                grabber.OnLostGrip -= Grabber_OnLostGrip;
                grabber.OnHit -= Grabber_OnHit;
            }
            grabber = null;
            local = null;
            notices.Clear();
        }

        public override void Refresh(Player player)
        {
            // Na virada da noite os avisos velhos não voltam.
            if (BetweenNights)
            {
                notices.Clear();
                Hide();
                return;
            }

            bool thief = player.Role == PlayerRole.Thief;
            bool open = Match != null && Match.EscapeOpen;
            if (open && !wasOpen) Notify(thief ? "FUGA DESBLOQUEADA!" : "ELES LIMPARAM TUDO: vão fugir!");
            wasOpen = open;

            // Para o dono é o mesmo alerta do barulho do motor, agora também escrito.
            bool engine = Van.Instance != null && Van.Instance.IsSpawned && Van.Instance.EngineOn;
            if (engine && !wasEngineOn) Notify(thief ? "Kombi ligada!" : "MOTOR DA KOMBI LIGADO!");
            wasEngineOn = engine;

            notices.RemoveAll(notice => Time.time >= notice.until);
            Show(notices.Count > 0);
            for (int i = 0; i < lines.Length; i++)
            {
                bool used = i < notices.Count;
                lines[i].transform.parent.gameObject.SetActive(used);
                if (used) lines[i].text = notices[i].text;
            }
        }

        private void Notify(string message)
        {
            notices.Insert(0, (message, Time.time + seconds));
            if (notices.Count > lines.Length) notices.RemoveAt(notices.Count - 1);
        }

        // O dono só ouve a buzina (GDD M8).
        private void Kombi_OnDeposit(int value, int bonus, int tier, ulong throwerClientId)
        {
            if (local == null || local.Role == PlayerRole.Owner) return;

            Notify(tier < 0 ? $"Entregue  +R$ {value}"
                : $"{Hud.Kombi.TierName(tier)} · jogador {throwerClientId + 1}\n+R$ {value} (+{bonus} bônus)");
        }

        private void Grabber_OnLostGrip() => Notify("Escapou das mãos!");
        private void Grabber_OnHit(bool head) => Notify(head ? "NA CABEÇA!" : "Acertou!");
    }
}
