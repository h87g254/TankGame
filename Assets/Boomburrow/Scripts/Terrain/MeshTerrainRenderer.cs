using UnityEngine;

namespace Boomburrow
{
    /// <summary>Draws the heightfield as a colored mesh and updates a matching collider.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class MeshTerrainRenderer : MonoBehaviour, ITerrainRenderer
    {
        [Header("Look")]
        [Tooltip("Color used near the bottom of the terrain.")]
        public Color deepColor = new Color(0.07f, 0.06f, 0.07f);
        [Tooltip("Main terrain body color.")]
        public Color soilColor = new Color(0.17f, 0.15f, 0.14f);
        [Tooltip("Highlight color along the top edge.")]
        public Color rimColor = new Color(0.52f, 0.43f, 0.30f);
        public float rimThickness = 0.32f;
        public int sortingOrder = -10;
        [Tooltip("Optional material. A default sprite material is created if this is empty.")]
        public Material material;

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private PolygonCollider2D _collider;
        private Mesh _mesh;

        private void Awake() => EnsureRefs();

        private void EnsureRefs()
        {
            if (_filter == null) _filter = GetComponent<MeshFilter>();
            if (_renderer == null) _renderer = GetComponent<MeshRenderer>();
            if (_collider == null)
            {
                _collider = GetComponent<PolygonCollider2D>();
                if (_collider == null) _collider = gameObject.AddComponent<PolygonCollider2D>();
            }
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "TerrainMesh" };
                _mesh.MarkDynamic();
                _filter.sharedMesh = _mesh;
            }
            if (material == null)
            {
                var shader = Shader.Find("Sprites/Default");
                material = new Material(shader != null ? shader : Shader.Find("Unlit/Color"));
            }
            _renderer.sharedMaterial = material;
            _renderer.sortingOrder = sortingOrder;
        }

        public void Rebuild(TerrainField field)
        {
            EnsureRefs();

            int n = field.SampleCount;
            // Two stacked color bands: terrain body and top rim.
            int cols = n;
            var verts = new Vector3[cols * 3];
            var colors = new Color[cols * 3];

            for (int i = 0; i < cols; i++)
            {
                float x = field.SampleX(i);
                float surf = field.GetSurface(i);
                float rimBottom = Mathf.Max(field.FloorY, surf - rimThickness);

                int b = i * 3;
                verts[b + 0] = new Vector3(x, field.FloorY, 0f); // floor (deep)
                verts[b + 1] = new Vector3(x, rimBottom, 0f);    // body
                verts[b + 2] = new Vector3(x, surf, 0f);         // top rim
                colors[b + 0] = deepColor;
                colors[b + 1] = soilColor;
                colors[b + 2] = rimColor;
            }

            // 2 quads per gap (soil + grass) => 4 triangles => 12 indices.
            var tris = new int[(cols - 1) * 12];
            int ti = 0;
            for (int i = 0; i < cols - 1; i++)
            {
                int a = i * 3;
                int c = (i + 1) * 3;

                // Soil quad: a0,a1,c1,c0
                tris[ti++] = a + 0; tris[ti++] = a + 1; tris[ti++] = c + 1;
                tris[ti++] = a + 0; tris[ti++] = c + 1; tris[ti++] = c + 0;
                // Grass quad: a1,a2,c2,c1
                tris[ti++] = a + 1; tris[ti++] = a + 2; tris[ti++] = c + 2;
                tris[ti++] = a + 1; tris[ti++] = c + 2; tris[ti++] = c + 1;
            }

            _mesh.Clear();
            _mesh.vertices = verts;
            _mesh.colors = colors;
            _mesh.triangles = tris;
            _mesh.RecalculateBounds();

            RebuildCollider(field);
        }

        private void RebuildCollider(TerrainField field)
        {
            int n = field.SampleCount;
            var path = new Vector2[n + 2];
            for (int i = 0; i < n; i++)
                path[i] = new Vector2(field.SampleX(i), field.GetSurface(i));
            path[n] = new Vector2(field.MaxX, field.FloorY);
            path[n + 1] = new Vector2(field.OriginX, field.FloorY);

            _collider.pathCount = 1;
            _collider.SetPath(0, path);
        }
    }
}
