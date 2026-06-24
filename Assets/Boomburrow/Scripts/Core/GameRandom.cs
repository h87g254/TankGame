namespace Boomburrow
{
    /// <summary>Small deterministic PRNG used for seeded terrain and match values.</summary>
    public sealed class GameRandom
    {
        private uint _state;

        public GameRandom(uint seed)
        {
            // Xorshift gets stuck at zero.
            _state = seed == 0u ? 0x9E3779B9u : seed;
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float NextFloat()
        {
            // 24 bits maps cleanly into float mantissa precision.
            return (NextUInt() >> 8) * (1.0f / 16777216.0f);
        }

        public float Range(float minInclusive, float maxExclusive)
        {
            return minInclusive + (maxExclusive - minInclusive) * NextFloat();
        }

        public int RangeInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            uint span = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt() % span);
        }
    }
}
