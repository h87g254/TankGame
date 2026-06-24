using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>Animates a projectile along a resolved flight path.</summary>
    public sealed class ProjectileView : MonoBehaviour
    {
        private SpriteRenderer _core;
        private SpriteRenderer _glow;
        private TrailRenderer _tracer;
        private TrailRenderer _smoke;

        private void Awake()
        {
            _core = GetComponent<SpriteRenderer>();
            if (_core == null) _core = gameObject.AddComponent<SpriteRenderer>();
            _core.sprite = PrimitiveSprites.Circle(32);
            _core.color = Color.white;
            _core.sortingOrder = 51;

            _glow = MakeChildSprite("Glow", 50);
            _glow.transform.localScale = Vector3.one * 2.2f;

            _tracer = gameObject.AddComponent<TrailRenderer>();
            ConfigureTrail(_tracer, 0.26f, 0.22f, 49);

            var smokeGo = new GameObject("SmokeTrail");
            smokeGo.transform.SetParent(transform, false);
            _smoke = smokeGo.AddComponent<TrailRenderer>();
            ConfigureTrail(_smoke, 0.7f, 0.32f, 48);
        }

        private SpriteRenderer MakeChildSprite(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PrimitiveSprites.Circle(64);
            sr.sortingOrder = order;
            return sr;
        }

        private static void ConfigureTrail(TrailRenderer tr, float time, float width, int order)
        {
            tr.time = time;
            tr.widthMultiplier = width;
            tr.numCapVertices = 3;
            tr.minVertexDistance = 0.04f;
            tr.material = new Material(Shader.Find("Sprites/Default"));
            tr.sortingOrder = order;
        }

        public IEnumerator PlayRoutine(List<Vector2> path, float unitsPerSecond, WeaponDefinition weapon)
        {
            if (_core == null) Awake();

            Color col = weapon != null ? weapon.projectileColor : new Color(1f, 0.85f, 0.4f);
            float scale = weapon != null ? Mathf.Max(0.1f, weapon.projectileScale) : 0.35f;

            _core.color = Color.Lerp(col, Color.white, 0.7f);
            transform.localScale = Vector3.one * scale;
            _glow.color = new Color(col.r, col.g, col.b, 0.5f);

            _tracer.startColor = new Color(col.r, col.g, col.b, 0.9f);
            _tracer.endColor = new Color(col.r, col.g, col.b, 0f);
            _smoke.startColor = new Color(0.5f, 0.48f, 0.46f, 0.35f);
            _smoke.endColor = new Color(0.4f, 0.4f, 0.4f, 0f);

            if (path == null || path.Count == 0)
            {
                Destroy(gameObject);
                yield break;
            }

            transform.position = path[0];
            _tracer.Clear();
            _smoke.Clear();
            float speed = Mathf.Max(1f, unitsPerSecond);

            for (int i = 1; i < path.Count; i++)
            {
                Vector2 a = path[i - 1], b = path[i];
                float segLen = Vector2.Distance(a, b);
                float dur = segLen / speed;
                float t = 0f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    transform.position = Vector2.Lerp(a, b, dur > 0f ? t / dur : 1f);
                    yield return null;
                }
                transform.position = b;
            }

            Destroy(gameObject);
        }
    }
}
