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
        [Tooltip("Também recebem a cor, mas continuam visíveis para o dono (braços e pernas moles).")]
        [SerializeField] private Renderer[] alwaysVisibleRenderers;

        [Header("Cores por jogador")]
        [SerializeField] private Color[] playerColors = { Color.red, Color.blue, Color.green, Color.yellow, Color.magenta };

        [SerializeField] private Color ownerColor = Color.white;

        public void SetColor(ulong clientId)
        {
            if (playerColors.Length > 0) Paint(playerColors[(int)(clientId % (ulong)playerColors.Length)]);
        }

        public void SetOwnerColor() => Paint(ownerColor);

        private void Paint(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            foreach (Renderer part in renderers) part.SetPropertyBlock(block);
            foreach (Renderer part in alwaysVisibleRenderers) part.SetPropertyBlock(block);
        }

        /// <summary>Em primeira pessoa o dono não vê o próprio corpo, mas mantém a sombra.</summary>
        public void HideForOwner()
        {
            foreach (Renderer part in renderers) part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }
}
