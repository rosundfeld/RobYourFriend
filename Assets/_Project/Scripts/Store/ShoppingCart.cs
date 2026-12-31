using System.Collections.Generic;

namespace RobYourFriend
{
    /// <summary>
    /// Carrinho de um lado, sem cena e sem rede. Na loja física o servidor é o dono desta instância
    /// (Docs/STORE_PLAN.md). Ainda não é usado pelo jogo.
    /// </summary>
    public class ShoppingCart
    {
        private readonly Dictionary<StoreProductSO, int> items = new();
        private readonly PlayerRole role;

        public ShoppingCart(PlayerRole role) => this.role = role;

        public IReadOnlyDictionary<StoreProductSO, int> Items => items;
        public bool IsPaid { get; private set; }
        /// <summary>Sai quem pagou ou quem não pegou nada.</summary>
        public bool CanExit => IsPaid || items.Count == 0;

        public int Subtotal(StoreProductSO product) =>
            items.TryGetValue(product, out int quantity) ? quantity * product.price : 0;

        public int Total
        {
            get
            {
                int total = 0;
                foreach (StoreProductSO product in items.Keys) total += Subtotal(product);
                return total;
            }
        }

        public bool Add(StoreProductSO product)
        {
            if (IsPaid || !product.IsAvailableTo(role)) return false;
            items[product] = items.GetValueOrDefault(product) + 1;
            return true;
        }

        public bool Remove(StoreProductSO product)
        {
            if (IsPaid || !items.TryGetValue(product, out int quantity)) return false;
            if (quantity == 1) items.Remove(product);
            else items[product] = quantity - 1;
            return true;
        }

        /// <summary>Paga no caixa: ou o total inteiro sai do dinheiro, ou nada muda.</summary>
        public bool TryPay(ref int cash)
        {
            if (IsPaid || items.Count == 0 || cash < Total) return false;
            cash -= Total;
            return IsPaid = true;
        }
    }
}
