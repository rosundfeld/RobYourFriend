using UnityEngine;
using UnityEngine.UI;

namespace RobYourFriend
{
    /// <summary>Entre as noites e no fim: o que aconteceu, a loja e quanto falta para a próxima etapa.</summary>
    public class ResultsWidget : HudWidget
    {
        [Header("Elementos")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text summaryText;
        [SerializeField] private GameObject shop;
        [SerializeField] private Text cashText;
        [SerializeField] private Text firstItemText;
        [SerializeField] private GameObject secondItem;
        [SerializeField] private Text secondItemText;
        [Tooltip("Só o dono.")]
        [SerializeField] private GameObject thirdItem;
        [SerializeField] private Text thirdItemText;
        [Tooltip("Só o dono.")]
        [SerializeField] private GameObject fourthItem;
        [SerializeField] private Text fourthItemText;
        [SerializeField] private Text nextText;

        public override void Refresh(Player player)
        {
            Show(BetweenNights);
            if (!BetweenNights) return;

            MatchManager match = Match;
            bool finished = match.Phase == MatchPhase.Finished;
            titleText.text = finished ? match.ThievesWon ? "OS LADRÕES VENCERAM" : "O DONO VENCEU"
                : match.Phase == MatchPhase.Shop ? "LOJA"
                : match.Escaped > 0 ? "FUGA!" : match.AllArrested ? "TODOS PRESOS!" : "AMANHECEU";
            summaryText.text = Summary(match, finished);
            nextText.text = finished ? Restart(match)
                : match.Phase == MatchPhase.Shop ? $"Noite {match.Night + 1} em {Clock(match.SecondsLeft)}"
                : $"Loja em {Clock(match.SecondsLeft)}";

            bool shopping = match.Phase == MatchPhase.Shop;
            shop.SetActive(shopping);
            if (shopping) Shop(match, player.Role);
        }

        private static string Restart(MatchManager match)
        {
            CountRoles(out int owners, out int thieves);
            if (owners == 0) return "Falta um dono para recomeçar";
            if (thieves == 0) return "Falta um ladrão para recomeçar";
            return match.IsServer ? "[Enter] nova partida" : "Esperando o host começar outra partida";
        }

        private string Summary(MatchManager match, bool finished)
        {
            Kombi kombi = Hud.Kombi;
            string loot = kombi != null && kombi.IsSpawned ? $"Saque: R$ {kombi.Total} de {kombi.Goal}" : string.Empty;
            string event_ = match.Escaped > 0 ? $"{match.Escaped} {(match.Escaped == 1 ? "fugiu" : "fugiram")} na Kombi (+R$ {match.EscapeBonus})"
                : match.AllArrested ? "A polícia levou todos os ladrões" : string.Empty;
            if (finished)
                event_ = match.ThievesWon ? "Meta de saque batida" : $"{match.Nights} noites sem bater a meta";
            return event_.Length == 0 ? loot : $"{event_}\n{loot}";
        }

        private void Shop(MatchManager match, PlayerRole role)
        {
            bool owner = role == PlayerRole.Owner;
            int cash = match.CashFor(role);
            cashText.text = $"{(owner ? "Seu caixa" : "Caixa da equipe")}:  R$ {cash}";
            firstItemText.text = Item(1, owner ? "Cadeado reforçado" : "Colher de sopa",
                owner ? "resgate mais lento (partida toda)" : "cava 2× mais rápido (1 noite)", match.PriceFor(role), cash,
                (owner ? match.HasPadlock : match.HasSpoon) ? "COMPRADO" : null);

            secondItem.SetActive(true);
            thirdItem.SetActive(true);
            if (!owner)
            {
                secondItemText.text = Item(2, $"Galinha de borracha ({match.RubberChickensOrdered}/{match.MaxRubberChickens})",
                    "distração (1 noite)", match.RubberChickenPrice, cash,
                    match.RubberChickensOrdered >= match.MaxRubberChickens ? "NO LIMITE" : null);
                thirdItemText.text = Item(3, "Carrinho de mão", "objeto grande sozinho, mas barulhento (partida toda)",
                    match.CartPrice, cash, match.HasCart ? "COMPRADO" : null);
            }
            if (owner)
                secondItemText.text = Item(2, $"Sino no barbante ({match.BellsOwned}/{match.MaxBells})", "depois, arme com [3]",
                    match.BellPrice, cash, match.BellsOwned >= match.MaxBells ? "NO LIMITE" : null);

            if (owner)
                thirdItemText.text = Item(3, $"Balde ensaboado ({match.SoapsOwned}/{match.MaxSoaps})", "depois, pegue com [4] e arremesse",
                    match.SoapPrice, cash, match.SoapsOwned >= match.MaxSoaps ? "NO LIMITE" : null);

            fourthItem.SetActive(owner);
            if (owner)
                fourthItemText.text = Item(4, "Cachorro de guarda", "depois, solte com [5]",
                    match.DogPrice, cash, match.HasDog ? "COMPRADO" : null);
        }

        private static string Item(int key, string name, string effect, int price, int cash, string state) =>
            $"[{key}]  {name}  ·  {effect}\n{state ?? (cash >= price ? $"R$ {price}  ·  tecla [{key}] compra" : $"R$ {price}  ·  faltam R$ {price - cash}")}";
    }
}
