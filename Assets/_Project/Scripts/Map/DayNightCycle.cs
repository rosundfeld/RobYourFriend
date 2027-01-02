using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobYourFriend
{
    /// <summary>
    /// Sol, céu, luz ambiente e névoa. Só visual: cada máquina calcula pela fase e pelo relógio
    /// que o servidor já sincroniza.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [Serializable]
        public struct Look
        {
            public Color sunColor;
            [Min(0f)] public float sunIntensity;
            [Tooltip("Altura do sol ou da lua, em graus.")]
            [Range(0f, 90f)] public float sunHeight;
            public Color ambient;
            public Color skyTint;
            [Min(0f)] public float skyBrightness;
            public Color fogColor;
            [Tooltip("0 desliga a névoa. 0.025 ainda deixa ver a uns 20 m.")]
            [Range(0f, 0.1f)] public float fogDensity;
            [Range(0f, 1f)] public float reflections;
        }

        [Header("Cena")]
        [SerializeField] private Light sun;
        [Tooltip("Material com o shader Skybox/Procedural.")]
        [SerializeField] private Material sky;

        [Header("Ciclo")]
        [Tooltip("Horário fora da partida: 0 dia, 0.5 anoitecer, 1 noite. Arraste para conferir o cenário.")]
        [SerializeField, Range(0f, 1f)] private float freeTime = 1f;
        [Tooltip("Segundos finais da noite em que amanhece.")]
        [SerializeField, Min(0f)] private float dawnSeconds = 30f;
        [Tooltip("Velocidade das trocas bruscas de fase (1 = do dia à noite em 1 s).")]
        [SerializeField, Min(0.01f)] private float blendSpeed = 0.15f;

        [Header("Aparência")]
        [SerializeField] private Look day;
        [SerializeField] private Look dusk;
        [SerializeField] private Look night;

        private Material skyInstance; // Em jogo, para não gravar no asset.
        private float darkness;

        /// <summary>0 dia, 0.5 anoitecer ou amanhecer, 1 noite.</summary>
        public static float Darkness(MatchPhase phase, int secondsLeft, float preparationSeconds,
            float dawnSeconds, float freeTime)
        {
            switch (phase)
            {
                case MatchPhase.Preparation:
                    return Mathf.Lerp(1f, 0.5f, secondsLeft / Mathf.Max(preparationSeconds, 1f));
                case MatchPhase.Night:
                    return secondsLeft >= dawnSeconds ? 1f : Mathf.Lerp(0.5f, 1f, secondsLeft / dawnSeconds);
                case MatchPhase.Results:
                case MatchPhase.Shop:
                    return 0f;
                default:
                    return freeTime;
            }
        }

        private void Awake()
        {
            if (sky != null) skyInstance = new Material(sky);
            darkness = freeTime;
            Apply(darkness);
        }

        private void OnDestroy()
        {
            if (skyInstance != null) Destroy(skyInstance);
        }

        private void OnValidate()
        {
            if (gameObject.scene.IsValid()) InspectorCheck.Warn(this);
            Apply(Application.isPlaying ? darkness : freeTime);
        }

        private void Update()
        {
            MatchManager match = MatchManager.Instance;
            float target = match == null
                ? freeTime
                : Darkness(match.Phase, match.SecondsLeft, match.PreparationSeconds, dawnSeconds, freeTime);
            float next = Mathf.MoveTowards(darkness, target, blendSpeed * Time.deltaTime);
            if (next == darkness) return;
            darkness = next;
            Apply(darkness);
        }

        public void Apply(float time)
        {
            if (sun == null) return;
            Look from = time < 0.5f ? day : dusk;
            Look to = time < 0.5f ? dusk : night;
            float t = time < 0.5f ? time * 2f : time * 2f - 1f;

            sun.color = Color.Lerp(from.sunColor, to.sunColor, t);
            sun.intensity = Mathf.Lerp(from.sunIntensity, to.sunIntensity, t);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(from.sunHeight, to.sunHeight, t),
                sun.transform.eulerAngles.y, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(from.ambient, to.ambient, t);
            RenderSettings.reflectionIntensity = Mathf.Lerp(from.reflections, to.reflections, t);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(from.fogColor, to.fogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(from.fogDensity, to.fogDensity, t);

            Material material = skyInstance != null ? skyInstance : sky;
            if (material == null) return;
            material.SetColor("_SkyTint", Color.Lerp(from.skyTint, to.skyTint, t));
            material.SetColor("_GroundColor", RenderSettings.fogColor);
            material.SetFloat("_Exposure", Mathf.Lerp(from.skyBrightness, to.skyBrightness, t));
            RenderSettings.skybox = material;
        }
    }
}
