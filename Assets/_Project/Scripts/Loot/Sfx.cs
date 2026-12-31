using UnityEngine;

namespace RobYourFriend
{
    public enum SfxKind
    {
        Grab,
        Release,
        Throw,
        Hit,
        Horn,
        Basket,
        Shot,
        Reload,
        Swing,
        Head,
        Ready,
        Rooster,
        Engine,
        Starter,
        Bell,
        Scrape,
        Dig,
        Tick,
        Clink,
        Squawk,
        Slip,
        Bark,
    }

    /// <summary>
    /// Ponto único dos sons de manipulação.
    /// shortcut: tons gerados por código; trocar por AudioClips quando houver áudio de verdade.
    /// </summary>
    public static class Sfx
    {
        private const int SampleRate = 22050;
        private static readonly AudioClip[] Clips = new AudioClip[System.Enum.GetValues(typeof(SfxKind)).Length];

        public static AudioClip Clip(SfxKind kind)
        {
            int index = (int)kind;
            if (Clips[index] == null) Clips[index] = Create(kind);
            return Clips[index];
        }

        public static void Play(SfxKind kind, Vector3 position, float volume = 0.5f) =>
            AudioSource.PlayClipAtPoint(Clip(kind), position, volume);

        private static AudioClip Create(SfxKind kind) => kind switch
        {
            SfxKind.Grab => Tone("Grab", 0.08f, 300f, 450f),
            SfxKind.Release => Tone("Release", 0.08f, 300f, 200f),
            SfxKind.Throw => Tone("Throw", 0.18f, 200f, 600f),
            SfxKind.Hit => Tone("Hit", 0.12f, 140f, 60f),
            SfxKind.Horn => Tone("Horn", 0.3f, 392f, 392f),
            SfxKind.Basket => Tone("Basket", 0.5f, 520f, 1040f),
            SfxKind.Shot => Noise("Shot", 0.4f),
            SfxKind.Reload => Tone("Reload", 0.15f, 900f, 500f),
            SfxKind.Swing => Tone("Swing", 0.2f, 500f, 150f),
            SfxKind.Ready => Tone("Ready", 0.1f, 1200f, 1200f),
            SfxKind.Rooster => Tone("Rooster", 0.9f, 500f, 1100f),
            SfxKind.Engine => Loop("Engine", 55f, 1f),
            SfxKind.Starter => Loop("Starter", 110f, 9f),
            SfxKind.Bell => Tone("Bell", 0.8f, 1600f, 1580f),
            SfxKind.Scrape => Noise("Scrape", 0.12f),
            SfxKind.Dig => Tone("Dig", 0.15f, 220f, 90f),
            SfxKind.Tick => Tone("Tick", 0.03f, 1800f, 1800f),
            SfxKind.Clink => Tone("Clink", 0.2f, 2400f, 1900f),
            SfxKind.Squawk => Tone("Squawk", 0.35f, 900f, 1500f),
            SfxKind.Slip => Tone("Slip", 0.3f, 900f, 200f),
            SfxKind.Bark => Tone("Bark", 0.18f, 420f, 170f),
            _ => Tone("Head", 0.25f, 700f, 180f),
        };

        // Um segundo que emenda em si mesmo: dente de serra pulsando (frequências inteiras).
        private static AudioClip Loop(string name, float hertz, float pulses)
        {
            var samples = new float[SampleRate];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)SampleRate;
                float wave = Mathf.Repeat(t * hertz, 1f) * 2f - 1f;
                float beat = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * pulses * t);
                samples[i] = wave * beat * 0.5f;
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip Noise(string name, float seconds)
        {
            var samples = new float[(int)(seconds * SampleRate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float fade = 1f - i / (float)samples.Length;
                samples[i] = Random.Range(-1f, 1f) * fade * fade;
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip Tone(string name, float seconds, float from, float to)
        {
            var samples = new float[(int)(seconds * SampleRate)];
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)samples.Length;
                phase += 2f * Mathf.PI * Mathf.Lerp(from, to, t) / SampleRate;
                samples[i] = Mathf.Sin(phase) * (1f - t);
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
