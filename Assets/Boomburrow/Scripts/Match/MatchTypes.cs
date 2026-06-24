using System.Collections.Generic;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>Unit data used by the shot simulator.</summary>
    public struct UnitSnapshot
    {
        public int Index;
        public int Team;
        public Vector2 Pos;
        public float Radius;
        public bool Alive;
    }

    /// <summary>Data needed to resolve one shot.</summary>
    public sealed class MatchSimContext
    {
        public TerrainField Field;
        public float Gravity = 20f;
        public float WindX = 0f;
        public float PowerToSpeed = 0.28f;
        public float ProjectileRadius = 0.18f;
        public float Dt = 0.02f;
        public int MaxSteps = 1500;
        public List<UnitSnapshot> Units = new List<UnitSnapshot>();
        public List<WeaponDefinition> Weapons = new List<WeaponDefinition>();
    }

    /// <summary>Player input for a shot.</summary>
    public struct ShotRequest
    {
        public int ShooterIndex;
        public float AngleDeg;
        public float Power;     // 0..100
        public int WeaponIndex;

        public ShotRequest(int shooter, float angleDeg, float power, int weaponIndex)
        {
            ShooterIndex = shooter;
            AngleDeg = angleDeg;
            Power = power;
            WeaponIndex = weaponIndex;
        }
    }

    public struct DamageHit
    {
        public int UnitIndex;
        public float Damage;
    }

    /// <summary>Resolved shot data used by match playback.</summary>
    public sealed class ShotResult
    {
        public List<Vector2> Path = new List<Vector2>();
        public bool TerrainHit;
        public Vector2 ImpactPoint;
        public int DirectHitUnit = -1;
        public bool HasCarve;
        public CarveEvent Carve;
        public List<DamageHit> Damage = new List<DamageHit>();
        public int WeaponIndex;
    }
}
