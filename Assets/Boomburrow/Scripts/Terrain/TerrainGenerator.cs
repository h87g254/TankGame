using UnityEngine;

namespace Boomburrow
{
    /// <summary>Inspector settings for procedural terrain generation.</summary>
    [System.Serializable]
    public class TerrainGenSettings
    {
        [Tooltip("Average surface height in world units.")]
        public float baseHeight = -1.5f;

        [Tooltip("Total vertical variation from low points to high points.")]
        public float amplitude = 3.0f;

        [Tooltip("Number of height layers. Higher values add more detail.")]
        [Range(1, 6)] public int octaves = 4;

        [Tooltip("How quickly each octave shrinks in amplitude.")]
        [Range(0.2f, 0.9f)] public float persistence = 0.5f;

        [Tooltip("Base wavelength of the largest hills, in world units.")]
        public float baseWavelength = 22f;

        [Tooltip("Flatten the very edges so units never spawn on a cliff.")]
        public bool levelEdges = true;
    }

    /// <summary>Fills a terrain field from a seed and generation settings.</summary>
    public static class TerrainGenerator
    {
        private struct Octave { public float amp; public float freq; public float phase; }

        public static void Generate(TerrainField field, uint seed, TerrainGenSettings s)
        {
            var rng = new GameRandom(seed);

            // Choose the octave parameters up front.
            var octaves = new Octave[s.octaves];
            float amp = 1f;
            float ampSum = 0f;
            for (int o = 0; o < s.octaves; o++)
            {
                float wavelength = s.baseWavelength / Mathf.Pow(2f, o);
                octaves[o] = new Octave
                {
                    amp = amp,
                    freq = (2f * Mathf.PI) / Mathf.Max(0.01f, wavelength),
                    phase = rng.Range(0f, 2f * Mathf.PI)
                };
                ampSum += amp;
                amp *= s.persistence;
            }

            float norm = ampSum > 0f ? (s.amplitude * 0.5f) / ampSum : 0f;

            for (int i = 0; i < field.SampleCount; i++)
            {
                float x = field.SampleX(i);
                float sum = 0f;
                for (int o = 0; o < octaves.Length; o++)
                {
                    var oc = octaves[o];
                    sum += oc.amp * Mathf.Sin(x * oc.freq + oc.phase);
                }

                float height = s.baseHeight + sum * norm;

                if (s.levelEdges)
                {
                    // Flatten the edges for cleaner spawns.
                    float edge = Mathf.Min(i, field.SampleCount - 1 - i) / (field.SampleCount * 0.08f);
                    float blend = Mathf.Clamp01(edge);
                    height = Mathf.Lerp(s.baseHeight, height, blend);
                }

                field.SetSurface(i, height);
            }
        }
    }
}
