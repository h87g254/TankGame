using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Boomburrow
{
    /// <summary>Impact effect with flash, shockwave, sparks, dust, and smoke.</summary>
    public sealed class ExplosionView : MonoBehaviour
    {
        public static void Spawn(Vector2 pos, float radius, Color color)
        {
            var go = new GameObject("Explosion");
            go.transform.position = pos;
            go.AddComponent<ExplosionView>().Play(radius, color);
        }

        private void Play(float radius, Color color) => StartCoroutine(Run(radius, color));

        private SpriteRenderer Disc(string name, Color color, int order, float scale, Vector2 offset = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = offset;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PrimitiveSprites.Circle(64);
            sr.color = color;
            sr.sortingOrder = order;
            go.transform.localScale = Vector3.one * scale;
            return sr;
        }

        private IEnumerator Run(float radius, Color color)
        {
            float r = Mathf.Max(0.6f, radius);
            Color hot = Color.Lerp(color, Color.white, 0.7f);

            // Light the nearby tanks and terrain during the blast.
            var light = gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = Color.Lerp(color, Color.white, 0.35f);
            light.intensity = 3.2f;
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = r * 6f;
            light.falloffIntensity = 0.6f;
            light.blendStyleIndex = 0;

            var lightFlash = Disc("Light", new Color(color.r, color.g * 0.8f, color.b * 0.5f, 0.5f), 58, r * 4f);
            var flash = Disc("Flash", Color.white, 64, r * 0.7f);
            var core = Disc("Core", hot, 63, r * 0.5f);
            var ball = Disc("Ball", color, 61, r * 0.5f);
            var shock = Disc("Shock", new Color(1f, 0.95f, 0.85f, 0.6f), 62, r * 0.4f);

            // Sparks with gravity.
            const int sparkCount = 16;
            var sparks = new Transform[sparkCount];
            var sparkVel = new Vector2[sparkCount];
            for (int i = 0; i < sparkCount; i++)
            {
                Color s = Color.Lerp(new Color(1f, 0.9f, 0.5f), color, Random.value * 0.5f);
                sparks[i] = Disc("Spark", s, 62, r * Random.Range(0.06f, 0.12f)).transform;
                float ang = Random.Range(15f, 165f) * Mathf.Deg2Rad;
                float spd = Random.Range(4f, 9f);
                sparkVel[i] = new Vector2(Mathf.Cos(ang) * (Random.value < 0.5f ? -1f : 1f), Mathf.Sin(ang)) * spd;
            }

            // Smoke puffs.
            const int smokeCount = 5;
            var smoke = new Transform[smokeCount];
            for (int i = 0; i < smokeCount; i++)
            {
                var sr = Disc("Smoke", new Color(0.16f, 0.15f, 0.16f, 0.6f), 59, r * Random.Range(0.5f, 0.9f),
                    new Vector2(Random.Range(-r * 0.4f, r * 0.4f), Random.Range(-0.1f, r * 0.3f)));
                smoke[i] = sr.transform;
            }

            // Dust along the ground.
            const int dustCount = 6;
            var dust = new Transform[dustCount];
            var dustVel = new Vector2[dustCount];
            for (int i = 0; i < dustCount; i++)
            {
                dust[i] = Disc("Dust", new Color(0.3f, 0.27f, 0.23f, 0.5f), 60, r * 0.4f).transform;
                dustVel[i] = new Vector2((i < dustCount / 2 ? -1f : 1f) * Random.Range(2f, 5f), Random.Range(0.2f, 1f));
            }

            float t = 0f;
            const float life = 1.2f;
            while (t < life)
            {
                t += Time.deltaTime;
                float p = t / life;
                float dt = Time.deltaTime;

                light.intensity = 3.2f * Mathf.Clamp01(1f - t / 0.35f);

                float fp = Mathf.Clamp01(t / 0.08f);
                flash.transform.localScale = Vector3.one * Mathf.Lerp(r * 0.7f, r * 2f, fp);
                flash.color = new Color(1f, 1f, 1f, 1f - fp);

                lightFlash.color = new Color(color.r, color.g * 0.8f, color.b * 0.5f, 0.5f * (1f - Mathf.Clamp01(t / 0.25f)));

                float cp = Mathf.Clamp01(t / 0.22f);
                core.transform.localScale = Vector3.one * Mathf.Lerp(r * 0.5f, r * 1.4f, cp);
                core.color = new Color(hot.r, hot.g, hot.b, 1f - cp);

                float bp = Mathf.Clamp01(t / 0.4f);
                ball.transform.localScale = Vector3.one * Mathf.Lerp(r * 0.5f, r * 2.1f, bp);
                ball.color = new Color(color.r, color.g, color.b, 0.9f * (1f - bp));

                float sp = Mathf.Clamp01(t / 0.28f);
                shock.transform.localScale = Vector3.one * Mathf.Lerp(r * 0.4f, r * 3f, sp);
                shock.color = new Color(1f, 0.95f, 0.85f, 0.6f * (1f - sp));

                for (int i = 0; i < sparkCount; i++)
                {
                    sparkVel[i].y -= 16f * dt;
                    sparks[i].position += (Vector3)(sparkVel[i] * dt);
                    var sr = sparks[i].GetComponent<SpriteRenderer>();
                    var c = sr.color; c.a = 1f - Mathf.Clamp01(t / 0.7f); sr.color = c;
                }

                for (int i = 0; i < smokeCount; i++)
                {
                    smoke[i].position += Vector3.up * (0.6f * dt);
                    smoke[i].localScale = Vector3.one * (r * 0.7f + p * r * 0.8f);
                    var sr = smoke[i].GetComponent<SpriteRenderer>();
                    var c = sr.color; c.a = 0.6f * (1f - p); sr.color = c;
                }

                for (int i = 0; i < dustCount; i++)
                {
                    dustVel[i].y -= 4f * dt;
                    dust[i].position += (Vector3)(dustVel[i] * dt);
                    dust[i].localScale = Vector3.one * (r * 0.4f + p * r * 0.6f);
                    var sr = dust[i].GetComponent<SpriteRenderer>();
                    var c = sr.color; c.a = 0.5f * (1f - p); sr.color = c;
                }

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
