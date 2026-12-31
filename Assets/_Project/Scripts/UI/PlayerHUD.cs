using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Texto com papel, condição, ferramentas e partida do jogador local.</summary>
    public class PlayerHUD : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private Text statusText;
        [SerializeField] private Cell cell;
        [SerializeField] private Kombi kombi;

        private const float NoticeSeconds = 3f;

        private Player localPlayer;
        private PlayerGrabber grabber;
        private ConnectionManager connection;
        private OwnerInventory inventory;
        private string notice;
        private float noticeUntil;

        private void Awake()
        {
            Player.OnLocalPlayerSpawned += Player_OnLocalPlayerSpawned;
            Player.OnLocalPlayerDespawned += Player_OnLocalPlayerDespawned;
            statusText.text = string.Empty;
            connection = FindAnyObjectByType<ConnectionManager>();
            Kombi.OnDeposit += Kombi_OnDeposit;
            // Com o corte padrão, a dica da cela empurrava a linha do vencedor para fora.
            statusText.verticalOverflow = VerticalWrapMode.Overflow;
            statusText.alignment = TextAnchor.LowerCenter;
        }

        private void OnDestroy()
        {
            Player.OnLocalPlayerSpawned -= Player_OnLocalPlayerSpawned;
            Player.OnLocalPlayerDespawned -= Player_OnLocalPlayerDespawned;
            Kombi.OnDeposit -= Kombi_OnDeposit;
        }

        private void Update()
        {
            if (localPlayer == null) return;

            statusText.text = RoomText() + Status();
            statusText.text += HandsText();
            if (cell != null && cell.IsSpawned) statusText.text += CellText();
            if (kombi != null && kombi.IsSpawned) statusText.text += LootText();
            if (MatchManager.Instance != null) statusText.text += MatchText(MatchManager.Instance);
        }

        private string RoomText() => connection == null || connection.RoomCode.Length == 0
            ? string.Empty : $"Sala {connection.RoomCode} · {connection.VoiceStatus}\n";

        private string Status()
        {
            bool isOwner = localPlayer.Role == PlayerRole.Owner;
            return localPlayer.Stun.Condition switch
            {
                PlayerCondition.KnockedOut => "NOCAUTEADO" + StruggleText(),
                PlayerCondition.Carried => "CARREGADO! Alterne A e D para escapar" + StruggleText(),
                PlayerCondition.GettingUp => "Levantando...",
                _ when localPlayer.Stun.IsImprisoned => "PRESO! Espere um resgate ou fuja",
                _ when isOwner => localPlayer.Carry.IsCarrying ? "DONO: E larga o ladrão" : "DONO",
                _ => "LADRÃO",
            };
        }

        // O dono só vê o total no fim da noite (GDD M8).
        private string LootText()
        {
            bool hidden = localPlayer.Role == PlayerRole.Owner && MatchManager.Instance != null
                          && MatchManager.Instance.Phase is not (MatchPhase.Results or MatchPhase.Finished);
            return hidden ? string.Empty : $"\nSaque R$ {kombi.Total} / {kombi.Goal}";
        }

        private string MatchText(MatchManager match)
        {
            string clock = $"{match.SecondsLeft / 60}:{match.SecondsLeft % 60:00}";
            string round = $"Noite {match.Night}/{match.Nights}";
            return match.Phase switch
            {
                MatchPhase.Preparation => $"\n{round}: preparação {clock}",
                MatchPhase.Night => $"\n{round}: {clock} até amanhecer",
                MatchPhase.Results => $"\nAmanheceu! Próxima noite em {clock}",
                MatchPhase.Finished => "\n" + (match.ThievesWon
                    ? "OS LADRÕES VENCERAM! Meta de saque batida"
                    : $"O DONO VENCEU! As {match.Nights} noites acabaram antes da meta") + StartHint(match),
                _ => StartHint(match),
            };
        }

        private static string StartHint(MatchManager match) =>
            match.IsServer ? "\nEnter começa a partida (precisa de dono e ladrão)" : string.Empty;

        private string CellText()
        {
            if (cell.TryGetComponent(out CellEscape escape))
            {
                string escaping = EscapeText(escape);
                if (escaping != null) return escaping;
            }
            if (cell.IsUsedBy(localPlayer))
                return $"\n{(localPlayer.Role == PlayerRole.Owner ? "Trancando" : "Resgatando")} {cell.Progress:P0}";
            if (cell.CanUse(localPlayer))
                return localPlayer.Role == PlayerRole.Owner ? "\nSegure E na porta para trancar" : "\nSegure E na porta da cela para resgatar";
            return string.Empty;
        }

        private string EscapeText(CellEscape escape)
        {
            switch (escape.ActivityOf(localPlayer))
            {
                case EscapeActivity.Digging:
                    return $"\nCavando {escape.Dig:P0}: clique no ritmo {(escape.IsBeatNow ? "● AGORA" : "○")}  (E para parar)";
                case EscapeActivity.Fishing:
                    return escape.IsHooked
                        ? $"\nPuxe devagar para baixo: {escape.Pull:P0}  (E para parar)"
                        : "\nEncaixe o gancho na argola, em cima da chave  (E para parar)";
                case EscapeActivity.Filling:
                    return $"\nTapando o buraco {escape.Fill:P0}";
            }

            if (localPlayer.Stun.IsImprisoned)
                return escape.Dig >= 1f ? "\nBuraco aberto: E nele para sair" : $"\nE no buraco cava ({escape.Dig:P0}), E no cabo pesca a chave";
            return escape.CanFill(localPlayer) ? "\nSegure E no monte de terra para tapar o buraco" : null;
        }

        private string StruggleText() => localPlayer.Carry.StruggleNormalized > 0f
            ? $"\nFuga {localPlayer.Carry.StruggleNormalized:P0}" : string.Empty;

        private string HandsText()
        {
            string text = Time.time < noticeUntil ? "\n" + notice : string.Empty;
            if (grabber == null) return text;

            PlayerInteraction interaction = localPlayer.Interaction;
            GrabbableObject held = interaction.HeldObject;
            if (inventory.IsReady) text += ToolText();
            if (held != null)
            {
                if (grabber.IsCharging)
                {
                    return text + "\n" + ForceBar(grabber.Charge);
                }
                string weight = held.Mass >= interaction.Settings.heavyMass ? "PESADO! " : string.Empty;
                return text + $"\n{weight}Segure o esquerdo para arremessar, R gira, roda aproxima, E solta";
            }
            return grabber.Aimed != null ? text + "\nE para pegar" : text;
        }

        // Arredonda para baixo: a barra só enche quando a carga está mesmo completa.
        private static string ForceBar(float charge)
        {
            int bars = Mathf.FloorToInt(charge * 10f);
            return $"Força [{new string('|', bars)}{new string('.', 10 - bars)}]";
        }

        private string ToolText()
        {
            if (inventory.Slot == OwnerTool.Shotgun)
            {
                Shotgun gun = inventory.GetComponent<Shotgun>();
                string ammo = gun.IsReloading ? "recarregando..." : gun.IsLoaded ? "carregada, esquerdo atira" : "sem bala, R recarrega";
                return $"\n1 Pá  [2 SHOTGUN]: {ammo}";
            }
            Shovel shovel = inventory.GetComponent<Shovel>();
            string hint = !shovel.IsCharging ? "segure o esquerdo para carregar"
                : shovel.Charge >= 1f ? ForceBar(1f) + " PRONTO! Solte" : ForceBar(shovel.Charge);
            return $"\n[1 PÁ]  2 Shotgun: {hint}";
        }

        private void Notify(string message)
        {
            notice = message;
            noticeUntil = Time.time + NoticeSeconds;
        }

        // O dono só ouve a buzina (GDD M8).
        private void Kombi_OnDeposit(int value, int bonus, int tier, ulong throwerClientId)
        {
            if (localPlayer == null || localPlayer.Role == PlayerRole.Owner) return;

            Notify(tier < 0 ? $"Entregue: R$ {value}"
                : $"{kombi.TierName(tier)} do jogador {throwerClientId + 1}! R$ {value} + bônus {bonus}");
        }

        private void Grabber_OnLostGrip() => Notify("Escapou das mãos!");
        private void Grabber_OnHit(bool head) => Notify(head ? "NA CABEÇA!" : "Acertou!");

        private void Player_OnLocalPlayerSpawned(Player player)
        {
            localPlayer = player;
            grabber = player.GetComponent<PlayerGrabber>();
            inventory = player.GetComponent<OwnerInventory>();
            if (grabber == null) return;
            grabber.OnLostGrip += Grabber_OnLostGrip;
            grabber.OnHit += Grabber_OnHit;
        }

        private void Player_OnLocalPlayerDespawned()
        {
            if (grabber != null)
            {
                grabber.OnLostGrip -= Grabber_OnLostGrip;
                grabber.OnHit -= Grabber_OnHit;
            }
            grabber = null;
            localPlayer = null;
            if (statusText != null) statusText.text = string.Empty;
        }
    }
}
