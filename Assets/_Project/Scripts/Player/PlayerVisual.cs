using UnityEngine;
using UnityEngine.Rendering;

namespace RobYourFriend
{
    /// <summary>
    /// Só aparência. Trocar a cápsula por um modelo animado não afeta o gameplay.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Header("Referências")]
        [SerializeField] private Renderer[] renderers;

        [Header("Cores por jogador")]
        [SerializeField] private Color[] playerColors = { Color.red, Color.blue, Color.green, Color.yellow, Color.magenta };

        public void SetColor(ulong clientId)
        {
            if (playerColors.Length == 0) return;

            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, playerColors[(int)(clientId % (ulong)playerColors.Length)]);
            foreach (Renderer part in renderers) part.SetPropertyBlock(block);
        }

        /// <summary>Em primeira pessoa o dono não vê o próprio corpo, mas mantém a sombra.</summary>
        public void HideForOwner()
        {
            foreach (Renderer part in renderers) part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }
}
