using System.Collections;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>Handles battlefield framing, projectile follow, impact focus, and camera shake.</summary>
    public sealed class CameraDirector : MonoBehaviour
    {
        public Camera cam;
        public float horizontalMargin = 2f;
        public float minSize = 6f;
        public float verticalCenter = -0.5f;
        public float shakeDecay = 6f;
        public float zoomDecay = 5f;
        public bool drift;
        public float driftAmp = 0.5f;
        public float driftSpeed = 0.12f;

        [Header("Camera easing")]
        public float moveLerp = 5f;       // ease speed toward focus/home
        public float sizeLerp = 4f;       // ease speed for zoom
        public float followLerp = 8f;     // ease speed while chasing the shell
        public float followZoom = 0.74f;  // fraction of home size while following the shell

        private TerrainField _field;
        private Vector3 _homePos = new Vector3(0f, -0.5f, -10f);
        private float _homeSize = 9f;

        private Vector3 _basePos = new Vector3(0f, -0.5f, -10f);
        private float _curSize = 9f;

        private Transform _follow;
        private bool _focus;
        private Vector3 _focusPos;
        private float _focusSize;

        private float _shake;
        private float _zoom;
        private int _hitstopToken;

        private void Awake()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
        }

        private void OnDisable()
        {
            // Reset hit-stop if this object is disabled.
            Time.timeScale = 1f;
        }

        // --------------------------------------------------------------------------- framing

        public float HomeSize => _homeSize;

        public void Frame(TerrainField field)
        {
            if (cam == null || field == null) return;
            cam.orthographic = true;
            _field = field;

            float aspect = cam.aspect > 0.01f ? cam.aspect : 16f / 9f;
            float halfWidth = field.Width * 0.5f + horizontalMargin;
            float sizeForWidth = halfWidth / aspect;
            _homeSize = Mathf.Max(minSize, sizeForWidth);

            float centerX = field.OriginX + field.Width * 0.5f;
            float z = cam.transform.position.z == 0f ? -10f : cam.transform.position.z;
            _homePos = new Vector3(centerX, verticalCenter, z);

            // Snap when a new field is framed.
            _basePos = _homePos;
            _curSize = _homeSize;
            _follow = null;
            _focus = false;
            cam.orthographicSize = _homeSize;
            cam.transform.position = _homePos;
        }

        /// <summary>Pull back to the full-field framing (used at the start of each aiming phase).</summary>
        public void FrameHome()
        {
            _follow = null;
            _focus = false;
        }

        /// <summary>Follow a moving target.</summary>
        public void Follow(Transform target)
        {
            _follow = target;
            _focus = false;
        }

        public void StopFollow()
        {
            _follow = null;
        }

        /// <summary>Focus on a world point.</summary>
        public void FocusImpact(Vector2 point, float sizeFraction = 0.7f)
        {
            _follow = null;
            _focus = true;
            _focusPos = new Vector3(point.x, point.y, _homePos.z);
            _focusSize = _homeSize * Mathf.Clamp(sizeFraction, 0.3f, 1f);
        }

        // --------------------------------------------------------------------------- impact kicks

        /// <summary>Add camera shake.</summary>
        public void Shake(float intensity) => _shake = Mathf.Max(_shake, intensity);

        /// <summary>Temporarily reduce the orthographic size.</summary>
        public void ZoomPunch(float amount) => _zoom = Mathf.Max(_zoom, amount);

        /// <summary>Briefly slow time for impact feedback.</summary>
        public void Hitstop(float duration, float scale = 0.05f)
        {
            if (!isActiveAndEnabled || duration <= 0f) return;
            StartCoroutine(HitstopRoutine(duration, Mathf.Clamp01(scale)));
        }

        private IEnumerator HitstopRoutine(float duration, float scale)
        {
            int id = ++_hitstopToken;
            Time.timeScale = scale;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (id == _hitstopToken) Time.timeScale = 1f;
        }

        // --------------------------------------------------------------------------- drive

        private void LateUpdate()
        {
            if (cam == null) return;

            float dt = Time.unscaledDeltaTime;

            // Resolve this frame's target.
            Vector3 tgtPos;
            float tgtSize, lerpP;
            if (_follow != null)
            {
                tgtPos = _follow.position;
                tgtSize = _homeSize * followZoom;
                lerpP = followLerp;
            }
            else if (_focus)
            {
                tgtPos = _focusPos;
                tgtSize = _focusSize;
                lerpP = moveLerp;
            }
            else
            {
                tgtPos = _homePos;
                tgtSize = _homeSize;
                lerpP = moveLerp;
            }
            tgtPos.z = _homePos.z;
            tgtPos = ClampToField(tgtPos, tgtSize);

            // Frame-rate-independent easing.
            _basePos = Vector3.Lerp(_basePos, tgtPos, 1f - Mathf.Exp(-lerpP * dt));
            _curSize = Mathf.Lerp(_curSize, tgtSize, 1f - Mathf.Exp(-sizeLerp * dt));

            // Add drift and shake on top.
            Vector3 pos = _basePos;
            if (drift)
            {
                float t = Time.time;
                pos += new Vector3(Mathf.Sin(t * driftSpeed) * driftAmp,
                                   Mathf.Sin(t * driftSpeed * 0.6f) * driftAmp * 0.4f, 0f);
            }
            if (_shake > 0.001f)
            {
                pos += (Vector3)(Random.insideUnitCircle * _shake);
                _shake = Mathf.Lerp(_shake, 0f, dt * shakeDecay);
            }
            cam.transform.position = pos;

            float size = _curSize;
            if (_zoom > 0.001f)
            {
                size = Mathf.Max(1f, _curSize - _zoom);
                _zoom = Mathf.Lerp(_zoom, 0f, dt * zoomDecay);
            }
            cam.orthographicSize = Mathf.Max(1f, size);
        }

        private Vector3 ClampToField(Vector3 pos, float size)
        {
            if (_field == null) return pos;
            float aspect = cam.aspect > 0.01f ? cam.aspect : 16f / 9f;
            float halfW = size * aspect;
            float minX = _field.OriginX + halfW;
            float maxX = _field.OriginX + _field.Width - halfW;
            pos.x = minX > maxX ? (_field.OriginX + _field.Width * 0.5f) : Mathf.Clamp(pos.x, minX, maxX);
            // Allow high shell follow without dropping too far below home.
            pos.y = Mathf.Clamp(pos.y, _homePos.y - 1f, _homePos.y + _homeSize * 0.9f);
            return pos;
        }
    }
}
