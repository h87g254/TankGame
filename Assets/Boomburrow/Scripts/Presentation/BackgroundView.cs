using System.Collections.Generic;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>Code-built dusk backdrop used behind the terrain.</summary>
    public sealed class BackgroundView : MonoBehaviour
    {
        [Header("Bounds")]
        public float width = 120f;
        public float height = 80f;
        public Vector2 center = new Vector2(0f, 2f);

        private Material _mat;
        private bool _animate = true;
        public void SetAnimated(bool value) => _animate = value;

        private readonly List<Transform> _embers = new List<Transform>();
        private readonly List<Vector2> _emberVel = new List<Vector2>();
        private readonly List<Transform> _clouds = new List<Transform>();
        private readonly List<float> _cloudSpeed = new List<float>();
        private readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        private readonly List<float> _starPhase = new List<float>();

        private void Start()
        {
            _mat = new Material(Shader.Find("Sprites/Default"));
            BuildSky();
            BuildStars(46);
            BuildSun(new Vector2(center.x - width * 0.22f, center.y - height * 0.18f));
            BuildHazeBand(center.y - height * 0.16f, new Color(1f, 0.55f, 0.3f, 0.16f), -92);
            BuildMountains("FarMtn", center.y - height * 0.10f, 3.2f, new Color(0.32f, 0.32f, 0.48f), -90, 17f, 41f);
            BuildHazeBand(center.y - height * 0.20f, new Color(0.5f, 0.4f, 0.55f, 0.14f), -84);
            BuildMountains("MidMtn", center.y - height * 0.17f, 2.7f, new Color(0.18f, 0.20f, 0.35f), -80, 11f, 27f);
            BuildMountains("NearMtn", center.y - height * 0.24f, 2.3f, new Color(0.07f, 0.09f, 0.19f), -70, 6.5f, 17f);
            BuildClouds(4);
            BuildEmbers(20);
        }

        private void Update()
        {
            if (!_animate) return;
            float dt = Time.deltaTime;

            for (int i = 0; i < _clouds.Count; i++)
            {
                var t = _clouds[i];
                Vector3 p = t.position;
                p.x += _cloudSpeed[i] * dt;
                if (p.x > center.x + width * 0.6f) p.x = center.x - width * 0.6f;
                t.position = p;
            }

            for (int i = 0; i < _embers.Count; i++)
            {
                var t = _embers[i];
                Vector3 p = t.position;
                p += (Vector3)(_emberVel[i] * dt);
                p.x += Mathf.Sin(Time.time * 0.8f + i) * 0.15f * dt;
                if (p.y > center.y + height * 0.35f) { p.y = center.y - height * 0.3f; }
                t.position = p;
            }

            for (int i = 0; i < _stars.Count; i++)
            {
                var sr = _stars[i];
                float a = 0.5f + 0.4f * Mathf.Sin(Time.time * 1.5f + _starPhase[i]);
                var c = sr.color; c.a = a; sr.color = c;
            }
        }

        // ----------------------------------------------------------------- builders

        private void BuildSky()
        {
            Color[] stops =
            {
                new Color(1.00f, 0.52f, 0.28f), // horizon warm (bottom)
                new Color(0.90f, 0.42f, 0.34f),
                new Color(0.52f, 0.30f, 0.47f),
                new Color(0.24f, 0.22f, 0.46f),
                new Color(0.10f, 0.11f, 0.26f),
                new Color(0.04f, 0.05f, 0.13f), // deep indigo (top)
            };

            var (go, mesh) = MeshObject("Sky", -100);
            int rows = stops.Length;
            float hw = width * 0.5f, bottom = center.y - height * 0.5f;
            var verts = new Vector3[rows * 2];
            var cols = new Color[rows * 2];
            for (int r = 0; r < rows; r++)
            {
                float y = bottom + height * (r / (float)(rows - 1));
                verts[r * 2 + 0] = new Vector3(center.x - hw, y, 0f);
                verts[r * 2 + 1] = new Vector3(center.x + hw, y, 0f);
                cols[r * 2 + 0] = stops[r];
                cols[r * 2 + 1] = stops[r];
            }
            var tris = new int[(rows - 1) * 6];
            int ti = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                int a = r * 2, b = (r + 1) * 2;
                tris[ti++] = a; tris[ti++] = b; tris[ti++] = b + 1;
                tris[ti++] = a; tris[ti++] = b + 1; tris[ti++] = a + 1;
            }
            mesh.vertices = verts; mesh.colors = cols; mesh.triangles = tris; mesh.RecalculateBounds();
        }

        private void BuildSun(Vector2 pos)
        {
            var halo = Disc("SunHalo", transform, new Color(1f, 0.6f, 0.35f, 0.22f), -95);
            halo.transform.position = pos; halo.transform.localScale = Vector3.one * 9f;

            var sun = Disc("Sun", transform, new Color(1f, 0.88f, 0.6f, 1f), -94);
            sun.transform.position = pos; sun.transform.localScale = Vector3.one * 3.2f;

            // Thin light rays pivoting at the sun.
            float[] angles = { -34f, -14f, 6f, 24f, 44f };
            for (int i = 0; i < angles.Length; i++)
            {
                var pivot = new GameObject("Ray").transform;
                pivot.SetParent(transform, false);
                pivot.position = pos;
                pivot.localRotation = Quaternion.Euler(0f, 0f, angles[i]);
                var ray = Disc("RayQuad", pivot, new Color(1f, 0.7f, 0.4f, 0.06f), -93);
                ray.transform.localPosition = new Vector3(0f, 14f, 0f);
                ray.transform.localScale = new Vector3(0.6f, 28f, 1f);
            }
        }

        private void BuildHazeBand(float y, Color color, int order)
        {
            var band = MakeSprite("Haze", transform, PrimitiveSprites.Square(), color, order);
            band.transform.position = new Vector3(center.x, y, 0f);
            band.transform.localScale = new Vector3(width * 1.2f, height * 0.18f, 1f);
        }

        private void BuildMountains(string name, float baseY, float amp, Color color, int order, float f1, float f2)
        {
            var (go, mesh) = MeshObject(name, order);
            const int cols = 110;
            float minX = center.x - width * 0.5f;
            float step = width / (cols - 1);
            float bottomY = center.y - height * 0.5f;

            var verts = new Vector3[cols * 2];
            var colors = new Color[cols * 2];
            for (int i = 0; i < cols; i++)
            {
                float x = minX + i * step;
                float h = baseY + amp * (0.6f * Mathf.Sin(x / f1 + order)
                                       + 0.3f * Mathf.Sin(x / f2 + 2.1f)
                                       + 0.1f * Mathf.Sin(x * 0.7f));
                verts[i * 2 + 0] = new Vector3(x, bottomY, 0f);
                verts[i * 2 + 1] = new Vector3(x, h, 0f);
                colors[i * 2 + 0] = color * 0.7f;   // darker base (depth)
                colors[i * 2 + 1] = color;
            }
            var tris = new int[(cols - 1) * 6];
            int ti = 0;
            for (int i = 0; i < cols - 1; i++)
            {
                int a = i * 2, b = (i + 1) * 2;
                tris[ti++] = a; tris[ti++] = a + 1; tris[ti++] = b + 1;
                tris[ti++] = a; tris[ti++] = b + 1; tris[ti++] = b;
            }
            mesh.vertices = verts; mesh.colors = colors; mesh.triangles = tris; mesh.RecalculateBounds();
        }

        private void BuildStars(int count)
        {
            var rng = new GameRandom(0x57A45u);
            float top = center.y + height * 0.45f;
            float mid = center.y + height * 0.02f;
            for (int i = 0; i < count; i++)
            {
                var s = Disc("Star", transform, new Color(1f, 0.97f, 0.9f, 0.8f), -98);
                float x = rng.Range(center.x - width * 0.5f, center.x + width * 0.5f);
                float y = rng.Range(mid, top);
                s.transform.position = new Vector3(x, y, 0f);
                s.transform.localScale = Vector3.one * rng.Range(0.05f, 0.13f);
                _stars.Add(s);
                _starPhase.Add(rng.Range(0f, 6.28f));
            }
        }

        private void BuildClouds(int count)
        {
            var rng = new GameRandom(0xC10D2u);
            for (int i = 0; i < count; i++)
            {
                var cloud = MakeSprite("Cloud", transform, PrimitiveSprites.Circle(64),
                    new Color(0.12f, 0.10f, 0.18f, 0.72f), -65);
                float x = rng.Range(center.x - width * 0.5f, center.x + width * 0.5f);
                float y = rng.Range(center.y - height * 0.05f, center.y + height * 0.2f);
                cloud.transform.position = new Vector3(x, y, 0f);
                cloud.transform.localScale = new Vector3(rng.Range(7f, 13f), rng.Range(0.9f, 1.6f), 1f);
                _clouds.Add(cloud.transform);
                _cloudSpeed.Add(rng.Range(0.2f, 0.5f));
            }
        }

        private void BuildEmbers(int count)
        {
            var rng = new GameRandom(0xE3B5u);
            for (int i = 0; i < count; i++)
            {
                var e = Disc("Ember", transform, new Color(1f, 0.6f, 0.3f, 0.9f), -60);
                float x = rng.Range(center.x - width * 0.4f, center.x + width * 0.4f);
                float y = rng.Range(center.y - height * 0.3f, center.y + height * 0.2f);
                e.transform.position = new Vector3(x, y, 0f);
                e.transform.localScale = Vector3.one * rng.Range(0.06f, 0.15f);
                _embers.Add(e.transform);
                _emberVel.Add(new Vector2(rng.Range(-0.1f, 0.1f), rng.Range(0.3f, 0.8f)));
            }
        }

        // ----------------------------------------------------------------- helpers

        private (GameObject, Mesh) MeshObject(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.sortingOrder = order;
            var mesh = new Mesh { name = name };
            mf.sharedMesh = mesh;
            return (go, mesh);
        }

        private SpriteRenderer Disc(string name, Transform parent, Color color, int order)
            => MakeSprite(name, parent, PrimitiveSprites.Circle(64), color, order);

        private static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
