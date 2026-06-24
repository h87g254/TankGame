using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Boomburrow
{
    /// <summary>Muzzle flash effect for cannon fire.</summary>
    public sealed class MuzzleFlash : MonoBehaviour
    {
        public static void Spawn(Vector2 pos, Vector2 dir, Color color)
        {
            if (dir.sqrMagnitude < 1e-4f) dir = Vector2.right;
            dir.Normalize();
            var go = new GameObject("MuzzleFlash");
            go.transform.position = pos;
            go.AddComponent<MuzzleFlash>().Play(dir, color);
        }

        private void Play(Vector2 dir, Color color) => StartCoroutine(Run(dir, color));

        private SpriteRenderer Disc(string name, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PrimitiveSprites.Circle(64);
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private IEnumerator Run(Vector2 dir, Color color)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Color hot = Color.Lerp(color, Color.white, 0.8f);

            // Short light flash from the muzzle.
            var light = gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = Color.Lerp(color, Color.white, 0.4f);
            light.intensity = 2.4f;
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = 4f;
            light.falloffIntensity = 0.6f;
            light.blendStyleIndex = 0;

            var glow = Disc("Glow", new Color(color.r, color.g, color.b, 0.6f), 55);
            glow.transform.localScale = Vector3.one * 1.4f;

            var flash = Disc("Flash", hot, 56);
            flash.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            flash.transform.position = (Vector2)transform.position + dir * 0.45f;
            flash.transform.localScale = new Vector3(1.5f, 0.7f, 1f);

            // Sparks along the shot direction.
            const int n = 6;
            var sparks = new Transform[n];
            var vel = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                sparks[i] = Disc("Spark", new Color(1f, 0.85f, 0.5f, 1f), 56).transform;
                float spread = Random.Range(-22f, 22f) * Mathf.Deg2Rad;
                float a = ang * Mathf.Deg2Rad + spread;
                vel[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(5f, 10f);
                sparks[i].localScale = Vector3.one * Random.Range(0.06f, 0.12f);
            }

            var smoke = Disc("Smoke", new Color(0.2f, 0.19f, 0.2f, 0.5f), 54);
            smoke.transform.position = (Vector2)transform.position + dir * 0.4f;
            smoke.transform.localScale = Vector3.one * 0.5f;

            float t = 0f;
            const float life = 0.4f;
            while (t < life)
            {
                t += Time.deltaTime;
                float dt = Time.deltaTime;
                float p = t / life;

                light.intensity = 2.4f * Mathf.Clamp01(1f - t / 0.12f);

                float fp = Mathf.Clamp01(t / 0.07f);
                flash.color = new Color(hot.r, hot.g, hot.b, 1f - fp);
                flash.transform.localScale = new Vector3(Mathf.Lerp(1.5f, 2.2f, fp), 0.7f, 1f);
                glow.color = new Color(color.r, color.g, color.b, 0.6f * (1f - Mathf.Clamp01(t / 0.15f)));

                for (int i = 0; i < n; i++)
                {
                    vel[i].y -= 14f * dt;
                    sparks[i].position += (Vector3)(vel[i] * dt);
                    var sr = sparks[i].GetComponent<SpriteRenderer>();
                    var c = sr.color; c.a = 1f - p; sr.color = c;
                }

                smoke.transform.position += Vector3.up * (0.4f * dt);
                smoke.transform.localScale = Vector3.one * (0.5f + p * 0.6f);
                smoke.color = new Color(0.2f, 0.19f, 0.2f, 0.5f * (1f - p));

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
