using UnityEngine;

namespace RobYourFriend
{
    public enum ProductCategory
    {
        Tool,
        Upgrade,
        Trap,
        Consumable,
    }

    [System.Flags]
    public enum StoreAudience
    {
        Thieves = 1,
        Owner = 2,
    }

    /// <summary>Produto da futura loja física (Docs/STORE_PLAN.md). Ainda não é usado pelo jogo.</summary>
    [CreateAssetMenu(fileName = "Product", menuName = "Rob your Friend/Store Product")]
    public class StoreProductSO : ScriptableObject
    {
        [Tooltip("Identificador estável: é o que vai pela rede.")]
        public string id;
        public string displayName;
        [Min(0)] public int price;
        public ProductCategory category;
        public StoreAudience availableTo = StoreAudience.Thieves;

        public bool IsAvailableTo(PlayerRole role) =>
            (availableTo & (role == PlayerRole.Owner ? StoreAudience.Owner : StoreAudience.Thieves)) != 0;
    }
}
