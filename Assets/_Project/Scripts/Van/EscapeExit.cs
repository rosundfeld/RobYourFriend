using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Saída do mapa. A Kombi foge ao cruzar o plano deste objeto no sentido +Z, dentro da largura.
    /// A barreira no vão segura personagens, corpos moles e objetos; só a Kombi passa.
    /// </summary>
    public class EscapeExit : MonoBehaviour
    {
        public static EscapeExit Instance { get; private set; }

        [Header("Saída")]
        [SerializeField, Min(1f)] private float width = 4f;
        [Tooltip("Colisor invisível no vão do muro.")]
        [SerializeField] private Collider barrier;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public Collider Barrier => barrier;

        public bool Crossed(Vector3 from, Vector3 to)
        {
            Vector3 before = transform.InverseTransformPoint(from);
            Vector3 after = transform.InverseTransformPoint(to);
            return before.z <= 0f && after.z > 0f && Mathf.Abs(after.x) <= width / 2f;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.up, new Vector3(width, 2f, 0.1f));
        }
    }
}
