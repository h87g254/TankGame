using UnityEngine;

namespace Boomburrow
{
    /// <summary>
    /// Resolves shot flight, impact, terrain changes, and damage from plain data.
    /// </summary>
    public static class MatchResolver
    {
        public static ShotResult Resolve(in ShotRequest req, MatchSimContext ctx)
        {
            var result = new ShotResult { WeaponIndex = req.WeaponIndex };

            // Shooter and weapon.
            UnitSnapshot shooter = default;
            bool found = false;
            for (int i = 0; i < ctx.Units.Count; i++)
            {
                if (ctx.Units[i].Index == req.ShooterIndex) { shooter = ctx.Units[i]; found = true; break; }
            }
            if (!found || ctx.Weapons.Count == 0)
            {
                result.Path.Add(Vector2.zero);
                return result;
            }

            int wi = Mathf.Clamp(req.WeaponIndex, 0, ctx.Weapons.Count - 1);
            WeaponDefinition weapon = ctx.Weapons[wi];

            // Start just outside the shooter so the projectile does not clip itself.
            float rad = req.AngleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Vector2 start = shooter.Pos + dir * (shooter.Radius + 0.25f) + Vector2.up * 0.1f;

            Vector2 vel = ProjectileSimulator.LaunchVelocity(req.AngleDeg, req.Power, ctx.PowerToSpeed, weapon.speedMultiplier);

            SimResult sim = ProjectileSimulator.Simulate(
                start, vel, ctx.Gravity, ctx.WindX, ctx.Dt, ctx.MaxSteps,
                ctx.Field, ctx.Units, req.ShooterIndex, ctx.ProjectileRadius);

            result.Path = sim.Path;
            result.ImpactPoint = sim.Point;

            if (!sim.Hit)
                return result; // Missed the field.

            result.TerrainHit = sim.HitUnitIndex < 0;
            result.DirectHitUnit = sim.HitUnitIndex;

            // Terrain change from the weapon.
            if (weapon.terrainOp != TerrainOp.None && weapon.terrainRadius > 0f)
            {
                result.HasCarve = true;
                result.Carve = new CarveEvent(sim.Point, weapon.terrainRadius, weapon.terrainOp == TerrainOp.Build);
            }

            // Blast damage fades toward the edge.
            for (int i = 0; i < ctx.Units.Count; i++)
            {
                var u = ctx.Units[i];
                if (!u.Alive) continue;
                float dist = Vector2.Distance(u.Pos, sim.Point);
                if (dist > weapon.blastRadius) continue;

                float falloff = 1f - (dist / weapon.blastRadius);
                float dmg = weapon.damage * Mathf.Clamp01(falloff);

                // Direct hits should always feel decisive.
                if (u.Index == sim.HitUnitIndex) dmg = Mathf.Max(dmg, weapon.damage);

                if (dmg > 0.5f)
                    result.Damage.Add(new DamageHit { UnitIndex = u.Index, Damage = dmg });
            }

            return result;
        }
    }
}
