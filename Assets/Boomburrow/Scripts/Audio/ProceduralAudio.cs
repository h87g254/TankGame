using UnityEngine;

namespace Boomburrow
{
    /// <summary>Creates fallback sound effects and music at runtime.</summary>
    public static class ProceduralAudio
    {
        private const int SR = 44100;

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Tank cannon shot.</summary>
        public static AudioClip CannonFire()
        {
            float dur = 0.38f;
            int n = (int)(SR * dur);
            var d = new float[n];
            var rng = new GameRandom(0xCA11u);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Exp(-t * 13f);
                float f = Mathf.Lerp(230f, 45f, Mathf.Clamp01(t / 0.18f));
                phase += 2.0 * Mathf.PI * f / SR;
                float tone = Mathf.Sin((float)phase);
                float noise = (rng.NextFloat() * 2f - 1f) * Mathf.Exp(-t * 42f);
                d[i] = Mathf.Clamp((tone * 0.7f + noise * 0.6f) * env * 1.2f, -1f, 1f);
            }
            return Make("sfx_fire", d);
        }

        /// <summary>Explosion hit.</summary>
        public static AudioClip Explosion()
        {
            float dur = 1.05f;
            int n = (int)(SR * dur);
            var d = new float[n];
            var rng = new GameRandom(0xB00Du);
            float lp = 0f;
            double sub = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Exp(-t * 3.4f);
                float white = rng.NextFloat() * 2f - 1f;
                lp += 0.06f * (white - lp);
                float crack = t < 0.06f ? white * Mathf.Exp(-t * 30f) * 0.8f : 0f;
                sub += 2.0 * Mathf.PI * 47f / SR;
                float subTone = Mathf.Sin((float)sub) * Mathf.Exp(-t * 2.4f);
                d[i] = Mathf.Clamp((lp * 1.7f + subTone * 0.8f + crack) * env, -1f, 1f);
            }
            return Make("sfx_explosion", d);
        }

        /// <summary>Short thud for generic impacts.</summary>
        public static AudioClip Impact()
        {
            float dur = 0.2f;
            int n = (int)(SR * dur);
            var d = new float[n];
            var rng = new GameRandom(0x1117u);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Exp(-t * 22f);
                float f = Mathf.Lerp(150f, 60f, Mathf.Clamp01(t / 0.1f));
                phase += 2.0 * Mathf.PI * f / SR;
                float noise = (rng.NextFloat() * 2f - 1f) * 0.3f;
                d[i] = Mathf.Clamp((Mathf.Sin((float)phase) * 0.8f + noise) * env, -1f, 1f);
            }
            return Make("sfx_impact", d);
        }

        /// <summary>UI click blip.</summary>
        public static AudioClip Click()
        {
            float dur = 0.07f;
            int n = (int)(SR * dur);
            var d = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Exp(-t * 55f);
                phase += 2.0 * Mathf.PI * 880f / SR;
                d[i] = Mathf.Sin((float)phase) * env * 0.5f;
            }
            return Make("sfx_click", d);
        }

        /// <summary>Game over sting.</summary>
        public static AudioClip GameOver()
        {
            float dur = 1.4f;
            int n = (int)(SR * dur);
            var d = new float[n];
            var rng = new GameRandom(0x60D5u);
            float lp = 0f;
            double p1 = 0, p2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Exp(-t * 2.0f);
                float f1 = Mathf.Lerp(330f, 165f, Mathf.Clamp01(t / 1.2f));
                float f2 = Mathf.Lerp(220f, 110f, Mathf.Clamp01(t / 1.2f));
                p1 += 2.0 * Mathf.PI * f1 / SR;
                p2 += 2.0 * Mathf.PI * f2 / SR;
                float white = rng.NextFloat() * 2f - 1f;
                lp += 0.04f * (white - lp);
                float v = (Mathf.Sin((float)p1) * 0.3f + Mathf.Sin((float)p2) * 0.3f + lp * 0.8f) * env;
                d[i] = Mathf.Clamp(v, -1f, 1f);
            }
            return Make("sfx_gameover", d);
        }

        /// <summary>Looping ambient bed.</summary>
        public static AudioClip MusicLoop()
        {
            float dur = 8f;
            int n = (int)(SR * dur);
            var d = new float[n];
            float baseHz = 1f / dur;

            // Quantize partials to whole cycles per loop.
            float[] targets = { 110f, 130.81f, 164.81f, 220f, 246.94f };
            float[] freqs = new float[targets.Length];
            float[] amps = { 0.10f, 0.08f, 0.08f, 0.06f, 0.05f };
            for (int k = 0; k < targets.Length; k++)
                freqs[k] = Mathf.Round(targets[k] / baseHz) * baseHz;

            double[] phase = new double[freqs.Length];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                // Slow swell over one loop.
                float lfo = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * (1f / dur) * t);
                float v = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    phase[k] += 2.0 * Mathf.PI * freqs[k] / SR;
                    v += Mathf.Sin((float)phase[k]) * amps[k];
                }
                d[i] = Mathf.Clamp(v * lfo * 0.9f, -1f, 1f);
            }
            return Make("music_ambient", d);
        }
    }
}
