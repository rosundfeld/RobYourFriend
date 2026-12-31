using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Números da fuga: ignição, direção e som da Kombi.</summary>
    [CreateAssetMenu(fileName = "VanSettings", menuName = "Rob your Friend/Van Settings")]
    public class VanSettingsSO : ScriptableObject
    {
        [Header("Ignição")]
        [Tooltip("Segundos segurando a chave até o motor pegar. Soltar recomeça.")]
        [Min(0f)] public float ignitionSeconds = 2.5f;

        [Header("Direção (m/s e m/s²)")]
        [Min(1f)] public float maxForwardSpeed = 8f;
        [Min(0.5f)] public float maxReverseSpeed = 4f;
        [Min(0.5f)] public float acceleration = 3f;
        [Min(0.5f)] public float brakeDeceleration = 10f;
        [Tooltip("Perda de velocidade sem acelerar ou sem motorista.")]
        [Min(0f)] public float coastDeceleration = 2.5f;
        [Tooltip("Graus por segundo com o volante todo virado.")]
        [Min(10f)] public float turnDegrees = 80f;
        [Tooltip("Quanto maior, menos a Kombi derrapa de lado.")]
        [Min(0f)] public float grip = 6f;
        [Tooltip("Acima disso não troca entre 1ª e ré, nem dá para descer.")]
        [Min(0.1f)] public float slowSpeed = 1f;

        [Header("Atropelamento")]
        [Tooltip("Velocidade relativa (m/s) a partir da qual o dono é nocauteado.")]
        [Min(0.5f)] public float ramMinSpeed = 3f;
        [Tooltip("Quanto da velocidade da Kombi passa para o Ragdoll.")]
        [Min(0f)] public float ramImpulse = 1.2f;
        [Min(0f)] public float ramMaxImpulse = 10f;
        [Tooltip("Empurrão no dono quando a Kombi encosta devagar.")]
        [Min(0f)] public float ramPush = 4f;

        [Header("Som do motor (o alerta do dono)")]
        [Range(0f, 1f)] public float engineVolume = 1f;
        [Tooltip("Distância em metros em que o som some.")]
        [Min(5f)] public float engineRange = 60f;
    }
}
