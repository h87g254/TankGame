using UnityEngine;

namespace Boomburrow
{
    /// <summary>What a weapon's impact does to the ground.</summary>
    public enum TerrainOp
    {
        Crater, // remove terrain (the default artillery feel)
        Build,  // add terrain (walls / bridges)
        None    // pure damage, leaves ground intact
    }

    /// <summary>Weapon tuning data used by aiming, simulation, and presentation.</summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "Boomburrow/Weapon", order = 0)]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Mortar";

        [Header("Damage")]
        [Tooltip("Damage at the center of the blast. Falls off toward the edge.")]
        public float damage = 34f;
        [Tooltip("Damage radius in world units.")]
        public float blastRadius = 2.2f;

        [Header("Terrain")]
        public TerrainOp terrainOp = TerrainOp.Crater;
        [Tooltip("Size of the crater or mound created on impact.")]
        public float terrainRadius = 2.0f;

        [Header("Ballistics")]
        [Tooltip("Launch speed multiplier for this weapon.")]
        public float speedMultiplier = 1f;

        [Header("Presentation")]
        public Color projectileColor = new Color(0.95f, 0.85f, 0.35f);
        public float projectileScale = 0.35f;
        public Color explosionColor = new Color(1f, 0.6f, 0.2f);
    }
}
