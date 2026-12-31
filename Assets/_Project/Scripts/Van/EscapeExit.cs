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
        [Tooltip("A esta distância da barreira o ladrão a pé vê o aviso.")]
        [SerializeField, Min(0.1f)] private float warnDistance = 0.8f;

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

        public bool IsAtBarrier(Vector3 position)
        {
            if (barrier == null) return false;
            Vector3 chest = position + Vector3.up;
            return Vector3.Distance(barrier.ClosestPoint(chest), chest) <= warnDistance;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.up, new Vector3(width, 2f, 0.1f));
        }
    }
}
