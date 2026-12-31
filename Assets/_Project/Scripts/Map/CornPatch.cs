using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Milharal sem colisor: os pés deitam para onde a Kombi vai e voltam devagar.
    /// Cada tela calcula o seu a partir da Kombi sincronizada; nada disto vai pela rede.
    /// </summary>
    public class CornPatch : MonoBehaviour
    {
        [Tooltip("Um por pé de milho, com o pivô no chão.")]
        [SerializeField] private Transform[] stalks;
        [Header("Reação à Kombi")]
        [Tooltip("Metade da largura e do comprimento da área que ela amassa.")]
        [SerializeField] private Vector2 pressHalfSize = new(1.4f, 2.3f);
        [SerializeField, Range(0f, 90f)] private float pressAngle = 80f;
        [Tooltip("Graus por segundo para levantar de volta. 0 deixa deitado.")]
        [SerializeField] private float recoverDegrees = 20f;
        [Tooltip("Além disto a Kombi nem é testada.")]
        [SerializeField] private float reach = 6f;

        private bool bent;

        public Transform[] Stalks => stalks;

        private void Update()
        {
            Van van = Van.Instance;
            bool near = van != null && (van.transform.position - transform.position).sqrMagnitude < reach * reach;
            if (!near && !bent) return;

            Tick(near ? van.transform : null, near ? van.Speed : 0f, Time.deltaTime);
        }

        /// <summary>Deita o que está sob o veículo em movimento e levanta o resto aos poucos.</summary>
        public void Tick(Transform vehicle, float speed, float deltaTime)
        {
            bool moving = vehicle != null && Mathf.Abs(speed) > 0.5f;
            bent = false;
            foreach (Transform stalk in stalks)
            {
                Vector3 local = moving ? vehicle.InverseTransformPoint(stalk.position) : default;
                if (moving && Mathf.Abs(local.x) < pressHalfSize.x && Mathf.Abs(local.z) < pressHalfSize.y)
                {
                    // Para a frente do movimento, abrindo um pouco para os lados.
                    Vector3 push = vehicle.forward * Mathf.Sign(speed) + vehicle.right * (local.x * 0.4f);
                    push.y = 0f;
                    stalk.rotation = Quaternion.AngleAxis(pressAngle, Vector3.Cross(Vector3.up, push.normalized));
                }
                else
                {
                    stalk.localRotation = Quaternion.RotateTowards(stalk.localRotation, Quaternion.identity,
                        recoverDegrees * deltaTime);
                }
                bent |= Quaternion.Angle(stalk.localRotation, Quaternion.identity) > 0.5f;
            }
        }
    }
}
