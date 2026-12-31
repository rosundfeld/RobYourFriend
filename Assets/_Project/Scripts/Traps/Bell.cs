using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Sino no barbante (GDD 12). Só a peça: quem decide se tocou é o servidor, no MatchManager.
    /// O desenho é livre no prefab; a área que dispara é o tamanho do BoxCollider (desligado, sem física).
    /// </summary>
    public class Bell : MonoBehaviour
    {
        [Header("Referências")]
        [Tooltip("Área que dispara. Redimensione no prefab.")]
        [SerializeField] private BoxCollider zone;
        [Tooltip("O alcance do som se ajusta aqui (Max Distance).")]
        [SerializeField] private AudioSource speaker;

        public bool Contains(Vector3 point)
        {
            Vector3 local = zone.transform.InverseTransformPoint(point) - zone.center;
            Vector3 half = zone.size / 2f;
            return Mathf.Abs(local.x) < half.x && Mathf.Abs(local.y) < half.y && Mathf.Abs(local.z) < half.z;
        }

        public void Ring() => speaker.PlayOneShot(Sfx.Clip(SfxKind.Bell));
    }
}
