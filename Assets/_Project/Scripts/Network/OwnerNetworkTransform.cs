using Unity.Netcode.Components;

namespace RobYourFriend
{
    /// <summary>NetworkTransform em que o dono do objeto (e não o servidor) define a posição.</summary>
    public class OwnerNetworkTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative() => false;
    }
}
