namespace RobYourFriend
{
    /// <summary>Estados do GDD (18.4). Derrubado entra depois. Preso é um estado à parte (PlayerStun.IsImprisoned), porque o preso anda.</summary>
    public enum PlayerCondition
    {
        Normal,
        KnockedOut,
        Carried,
        GettingUp,
    }
}
