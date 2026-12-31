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
        private int lastBeep;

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
            statusText.text += VanText();
            if (localPlayer.Role == PlayerRole.Owner && MatchManager.Instance != null && MatchManager.Instance.BellStock > 0)
                statusText.text += $"\n3 arma um sino à sua frente ({MatchManager.Instance.BellStock})";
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
                _ when localPlayer.Stun.IsInPoliceCustody => "A POLÍCIA CHEGOU! VOCÊ FOI PRESO!",
                _ when localPlayer.Stun.IsImprisoned => "PRESO! Espere um resgate ou fuja" + PoliceText(),
                _ when isOwner => localPlayer.Carry.IsCarrying ? "DONO: E larga o ladrão" : "DONO",
                _ => "LADRÃO",
            };
        }

        private string PoliceText()
        {
            float left = localPlayer.Stun.PoliceSecondsLeft;
            if (left < 0f) return string.Empty;

            CombatSettingsSO combat = localPlayer.Stun.Settings;
            int seconds = Mathf.CeilToInt(left);
            string text = left > combat.policeSeconds - 3f
                ? $"A POLÍCIA CHEGA EM {combat.policeSeconds:0} SEGUNDOS!"
                : $"TEMPO PARA ESCAPAR: 00:{seconds:00}";
            if (left > combat.policeWarningSeconds) return "\n" + text;

            if (seconds != lastBeep)
            {
                lastBeep = seconds;
                Sfx.Play(SfxKind.Ready, localPlayer.Interaction.ViewPoint.position, 1f);
            }
            return $"\n<color=red><size={statusText.fontSize * 3 / 2}>{text}</size></color>";
        }

        // O dono só vê o total no fim da noite (GDD M8).
        private string LootText()
        {
            bool hidden = localPlayer.Role == PlayerRole.Owner && MatchManager.Instance != null
                          && MatchManager.Instance.Phase is not (MatchPhase.Results or MatchPhase.Shop or MatchPhase.Finished);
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
                MatchPhase.Results => (match.Escaped > 0 ? EscapedText(match) : match.AllArrested ? "\nTODOS PRESOS!" : "\nAmanheceu!") + $" Próxima noite em {clock}",
                MatchPhase.Shop => $"\nLOJA {clock}" + ShopText(match),
                MatchPhase.Finished => (match.Escaped > 0 ? EscapedText(match) : match.AllArrested ? "\nTODOS PRESOS!" : string.Empty) + "\n" + (match.ThievesWon
                    ? "OS LADRÕES VENCERAM! Meta de saque batida"
                    : $"O DONO VENCEU! As {match.Nights} noites acabaram antes da meta") + StartHint(match),
                _ => StartHint(match),
            };
        }

        private string ShopText(MatchManager match)
        {
            bool isOwner = localPlayer.Role == PlayerRole.Owner;
            bool owned = isOwner ? match.HasPadlock : match.HasSpoon;
            string item = isOwner ? "Cadeado reforçado (resgate mais lento)" : "Colher de sopa (cava mais rápido)";
            string state = owned ? "COMPRADO" : $"R$ {match.PriceFor(localPlayer.Role)}, tecla 1";
            string text = $"\nCaixa R$ {match.CashFor(localPlayer.Role)}\n{item}: {state}";
            if (isOwner) text += $"\nSino no barbante: R$ {match.BellPrice}, tecla 2 ({match.BellsOwned}/{match.MaxBells})";
            return text;
        }

        private static string EscapedText(MatchManager match) =>
            $"\nFUGA! {match.Escaped} ladrão(ões) na Kombi: +R$ {match.EscapeBonus}";

        private string VanText()
        {
            Van van = Van.Instance;
            if (van == null || !van.IsSpawned) return string.Empty;

            string text = string.Empty;
            bool thief = localPlayer.Role == PlayerRole.Thief;
            if (thief && EscapeExit.Instance != null && !Van.IsSeated(localPlayer)
                && EscapeExit.Instance.IsAtBarrier(localPlayer.transform.position))
                text += "\nVOCÊ SÓ PODE FUGIR DE KOMBI!";

            if (localPlayer.Interaction.TryAim(out RaycastHit aim) && van.KnockedTarget(localPlayer, aim.collider) != null)
                text += "\nE tira o ladrão da Kombi";

            int seat = van.SeatOf(localPlayer);
            if (seat < 0)
            {
                if (thief && MatchManager.Instance != null && MatchManager.Instance.EscapeOpen)
                    text += "\nTUDO ENTREGUE! Fujam de Kombi";
                if (van.CanEnter(localPlayer) && localPlayer.Interaction.TryAim(out RaycastHit hit)
                    && van.KnockedTarget(localPlayer, hit.collider) == null && hit.collider.GetComponentInParent<Van>() != null)
                    text += "\nPressione E para entrar na Kombi";
                return text;
            }

            string gear = van.Gear switch { VanGear.First => "1", VanGear.Reverse => "R", _ => "N" };
            if (seat != Van.DriverSeat)
                return text + (van.IsWheelFree ? "\nF assume o volante, E desce" : "\nPassageiro. E desce");
            if (!van.EngineOn)
                return text + (van.Ignition > 0f ? $"\nVirando a chave {van.Ignition:P0}" : "\nMotor desligado: segure F na chave. E desce");
            return text + $"\nMarcha [{gear}]  (1, N, R)" + (van.Gear == VanGear.Neutral
                ? "\nEngate uma marcha" : "\nW acelera, S freia, A/D vira");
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
                if (held.Size == LootSize.Large)
                    return text + (held.IsHelped ? "\nEm dupla! Andem juntos, E solta" : "\nPESADO! Arrastando: chame outro ladrão. E solta");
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
