using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Barra de progresso: estica o preenchimento pelas âncoras, sem sprite.</summary>
    public class HudBar : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;

        public void Set(float value) => fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);

        /// <summary>Negativo: sem barra.</summary>
        public void SetOrHide(float value)
        {
            gameObject.SetActive(value >= 0f);
            if (value >= 0f) Set(value);
        }
    }
}
