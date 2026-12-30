namespace RobYourFriend
{
    /// <summary>
    /// Qualquer coisa que o jogador usa com a tecla de interagir (saque hoje; porta, cela e chave depois).
    /// Um novo interagível implementa isto, sem alterar PlayerInteraction.
    /// </summary>
    public interface IInteractable
    {
        void Interact(PlayerInteraction player);
    }
}
