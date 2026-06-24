using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace Boomburrow
{
    /// <summary>Draws the heightfield with a Unity SpriteShape spline.</summary>
    [RequireComponent(typeof(SpriteShapeController))]
    public sealed class SpriteShapeTerrainRenderer : MonoBehaviour, ITerrainRenderer
    {
        [Tooltip("Use every Nth height sample as a spline point.")]
        [Range(1, 8)] public int splineStride = 2;

        [Tooltip("Flip the spline winding if the edge sprites appear on the wrong side.")]
        public bool reverseWinding = false;

        private SpriteShapeController _controller;
        private bool _warned;
        private readonly List<Vector3> _points = new List<Vector3>(256);

        private void Awake()
        {
            _controller = GetComponent<SpriteShapeController>();
        }

        public void Rebuild(TerrainField field)
        {
            if (_controller == null) _controller = GetComponent<SpriteShapeController>();
            if (_controller == null) return;

            if (_controller.spriteShape == null && !_warned)
            {
                Debug.LogWarning("[Boomburrow] SpriteShapeTerrainRenderer has no SpriteShape profile " +
                                 "assigned; terrain will be invisible. Run 'Boomburrow > Setup SpriteShape " +
                                 "Terrain' or assign one, or use MeshTerrainRenderer.", this);
                _warned = true;
            }

            // Top surface followed by the two bottom corners.
            _points.Clear();
            int stride = Mathf.Max(1, splineStride);
            for (int i = 0; i < field.SampleCount; i += stride)
                _points.Add(new Vector3(field.SampleX(i), field.GetSurface(i), 0f));

            int last = field.SampleCount - 1;
            if ((last % stride) != 0)
                _points.Add(new Vector3(field.SampleX(last), field.GetSurface(last), 0f));

            _points.Add(new Vector3(field.MaxX, field.FloorY, 0f));
            _points.Add(new Vector3(field.OriginX, field.FloorY, 0f));

            if (reverseWinding) _points.Reverse();

            Spline spline = _controller.spline;
            spline.Clear();
            for (int i = 0; i < _points.Count; i++)
            {
                spline.InsertPointAt(i, _points[i]);
                spline.SetTangentMode(i, ShapeTangentMode.Continuous);
            }
            spline.isOpenEnded = false;

            _controller.RefreshSpriteShape();
            if (_controller.autoUpdateCollider)
                _controller.BakeCollider();
        }
    }
}
