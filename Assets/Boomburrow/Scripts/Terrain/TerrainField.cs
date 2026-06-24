using UnityEngine;

namespace Boomburrow
{
    /// <summary>Sampled terrain surface used by collision, placement, and rendering.</summary>
    public sealed class TerrainField
    {
        private readonly float[] _surface;

        public int SampleCount { get; }
        public float OriginX { get; }
        public float Width { get; }
        public float Step { get; }
        public float FloorY { get; }
        public float CeilingY { get; }

        public float MaxX => OriginX + Width;

        public TerrainField(int sampleCount, float originX, float width, float floorY, float ceilingY)
        {
            SampleCount = Mathf.Max(2, sampleCount);
            OriginX = originX;
            Width = width;
            Step = width / (SampleCount - 1);
            FloorY = floorY;
            CeilingY = ceilingY;
            _surface = new float[SampleCount];
        }

        public float SampleX(int i) => OriginX + i * Step;

        public float GetSurface(int i) => _surface[i];

        public void SetSurface(int i, float value)
        {
            _surface[i] = Mathf.Clamp(value, FloorY, CeilingY);
        }

        /// <summary>Linearly interpolated surface height at an arbitrary world X.</summary>
        public float HeightAt(float worldX)
        {
            float f = (worldX - OriginX) / Step;
            if (f <= 0f) return _surface[0];
            if (f >= SampleCount - 1) return _surface[SampleCount - 1];
            int i = (int)f;
            float t = f - i;
            return Mathf.Lerp(_surface[i], _surface[i + 1], t);
        }

        /// <summary>Upward surface normal at a world X.</summary>
        public Vector2 NormalAt(float worldX)
        {
            float h0 = HeightAt(worldX - Step);
            float h1 = HeightAt(worldX + Step);
            Vector2 n = new Vector2(-(h1 - h0), 2f * Step);
            return n.sqrMagnitude > 1e-6f ? n.normalized : Vector2.up;
        }

        public bool ContainsX(float worldX) => worldX >= OriginX && worldX <= MaxX;

        /// <summary>Apply a circular crater or mound to the surface.</summary>
        public void ApplyCarve(in CarveEvent e)
        {
            if (e.Radius <= 0f) return;

            int iMin = Mathf.Clamp(Mathf.FloorToInt((e.X - e.Radius - OriginX) / Step), 0, SampleCount - 1);
            int iMax = Mathf.Clamp(Mathf.CeilToInt((e.X + e.Radius - OriginX) / Step), 0, SampleCount - 1);

            for (int i = iMin; i <= iMax; i++)
            {
                float dx = SampleX(i) - e.X;
                float r2 = e.Radius * e.Radius - dx * dx;
                if (r2 <= 0f) continue;
                float h = Mathf.Sqrt(r2);

                if (e.Additive)
                {
                    // Raise terrain to the top of the circle.
                    float top = e.Y + h;
                    if (top > _surface[i]) SetSurface(i, top);
                }
                else
                {
                    // Lower terrain to the bottom of the circle.
                    float bottom = e.Y - h;
                    if (bottom < _surface[i]) SetSurface(i, bottom);
                }
            }
        }

        /// <summary>Raw surface heights for renderers.</summary>
        public float[] SurfaceBuffer => _surface;
    }
}
