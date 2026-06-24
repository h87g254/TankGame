using System.Collections.Generic;
using UnityEngine;

namespace Boomburrow
{
    public struct SimResult
    {
        public bool Hit;            // terrain or unit hit
        public Vector2 Point;       // impact or final point
        public int HitUnitIndex;    // -1 if it hit terrain
        public List<Vector2> Path;  // sampled flight path
    }

    /// <summary>Fixed-step projectile simulation against terrain and unit snapshots.</summary>
    public static class ProjectileSimulator
    {
        public static SimResult Simulate(
            Vector2 start,
            Vector2 velocity,
            float gravity,
            float windX,
            float dt,
            int maxSteps,
            TerrainField field,
            IReadOnlyList<UnitSnapshot> targets,
            int shooterIndex,
            float projectileRadius)
        {
            var path = new List<Vector2>(128);
            Vector2 pos = start;
            Vector2 vel = velocity;
            Vector2 accel = new Vector2(windX, -gravity);

            path.Add(pos);

            for (int step = 0; step < maxSteps; step++)
            {
                // Semi-implicit Euler.
                vel += accel * dt;
                Vector2 prev = pos;
                pos += vel * dt;
                path.Add(pos);

                // Unit hit test.
                if (targets != null)
                {
                    for (int u = 0; u < targets.Count; u++)
                    {
                        var t = targets[u];
                        if (!t.Alive || t.Index == shooterIndex) continue;
                        float rr = t.Radius + projectileRadius;
                        if (SegmentHitsCircle(prev, pos, t.Pos, rr))
                        {
                            return new SimResult { Hit = true, Point = pos, HitUnitIndex = t.Index, Path = path };
                        }
                    }
                }

                // Terrain hit test.
                if (field.ContainsX(pos.x))
                {
                    float surf = field.HeightAt(pos.x);
                    if (pos.y <= surf)
                    {
                        // Place the impact on the terrain surface.
                        float clampedX = Mathf.Clamp(pos.x, field.OriginX, field.MaxX);
                        var impact = new Vector2(clampedX, surf);
                        return new SimResult { Hit = true, Point = impact, HitUnitIndex = -1, Path = path };
                    }
                }

                // Below the field.
                if (pos.y < field.FloorY - 2f)
                    break;

                // Past the field and falling.
                if ((pos.x < field.OriginX - 5f || pos.x > field.MaxX + 5f) && vel.y < 0f)
                    break;
            }

            return new SimResult { Hit = false, Point = pos, HitUnitIndex = -1, Path = path };
        }

        private static bool SegmentHitsCircle(Vector2 a, Vector2 b, Vector2 c, float radius)
        {
            Vector2 ab = b - a;
            float abLen2 = ab.sqrMagnitude;
            if (abLen2 < 1e-8f) return (a - c).sqrMagnitude <= radius * radius;
            float t = Mathf.Clamp01(Vector2.Dot(c - a, ab) / abLen2);
            Vector2 closest = a + ab * t;
            return (closest - c).sqrMagnitude <= radius * radius;
        }

        /// <summary>Convert aim and power into launch velocity.</summary>
        public static Vector2 LaunchVelocity(float angleDeg, float power, float powerToSpeed, float weaponSpeedMul)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float speed = power * powerToSpeed * weaponSpeedMul;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * speed;
        }
    }
}
