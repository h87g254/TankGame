using System.Collections.Generic;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>
    /// Owns the terrain heightfield, keeps the carve log, and asks the renderer to redraw.
    /// </summary>
    public sealed class DestructibleTerrain : MonoBehaviour
    {
        [Header("Field shape")]
        public int sampleCount = 256;
        public float originX = -20f;
        public float width = 40f;
        public float floorY = -7f;
        public float ceilingY = 9f;

        [Header("Generation")]
        public TerrainGenSettings genSettings = new TerrainGenSettings();

        public TerrainField Field { get; private set; }
        public uint Seed { get; private set; }
        public IReadOnlyList<CarveEvent> CarveLog => _carveLog;

        private readonly List<CarveEvent> _carveLog = new List<CarveEvent>();
        private ITerrainRenderer _renderer;

        private void Awake()
        {
            _renderer = GetComponent<ITerrainRenderer>();
            if (_renderer == null)
                Debug.LogError("[Boomburrow] DestructibleTerrain needs an ITerrainRenderer component " +
                               "(MeshTerrainRenderer or SpriteShapeTerrainRenderer) on the same GameObject.", this);
        }

        /// <summary>Build a fresh battlefield from a seed.</summary>
        public void Build(uint seed)
        {
            Seed = seed;
            Field = new TerrainField(sampleCount, originX, width, floorY, ceilingY);
            TerrainGenerator.Generate(Field, seed, genSettings);
            _carveLog.Clear();
            RenderNow();
        }

        /// <summary>Rebuild terrain from a seed and an ordered carve log.</summary>
        public void RebuildFromSeedAndLog(uint seed, IList<CarveEvent> log)
        {
            Build(seed);
            for (int i = 0; i < log.Count; i++)
            {
                Field.ApplyCarve(log[i]);
                _carveLog.Add(log[i]);
            }
            RenderNow();
        }

        /// <summary>Apply one terrain edit and redraw.</summary>
        public void ApplyCarve(in CarveEvent e)
        {
            if (Field == null) return;
            Field.ApplyCarve(e);
            _carveLog.Add(e);
            RenderNow();
        }

        public float HeightAt(float worldX) => Field != null ? Field.HeightAt(worldX) : 0f;
        public Vector2 NormalAt(float worldX) => Field != null ? Field.NormalAt(worldX) : Vector2.up;

        private void RenderNow()
        {
            if (_renderer == null) _renderer = GetComponent<ITerrainRenderer>();
            _renderer?.Rebuild(Field);
        }
    }
}
