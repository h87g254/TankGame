using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Boomburrow
{
    /// <summary>Handles aiming input and draws the trajectory preview.</summary>
    public sealed class AimController : MonoBehaviour
    {
        [Header("References")]
        public Camera cam;
        public DestructibleTerrain terrain;
        public LineRenderer previewLine;
        public List<WeaponDefinition> weapons = new List<WeaponDefinition>();

        [Header("Simulation")]
        public float gravity = 20f;
        public float windX = 0f;
        public float powerToSpeed = 0.28f;
        public float dt = 0.02f;
        public int maxSteps = 1500;
        public float projectileRadius = 0.18f;

        [Header("Feel")]
        public float keyboardAngleSpeed = 45f;   // deg/sec
        public float keyboardPowerSpeed = 40f;    // power/sec
        [Range(0.1f, 1f)] public float aimAssistFraction = 0.55f; // portion of arc shown
        public float dragPowerPerUnit = 7f;

        private CritterUnit _unit;
        private bool _active;
        private bool _fireRequested;
        private SpriteRenderer _reticle;

        private void Awake()
        {
            var go = new GameObject("AimReticle");
            go.transform.SetParent(transform, false);
            _reticle = go.AddComponent<SpriteRenderer>();
            _reticle.sprite = PrimitiveSprites.Circle(48);
            _reticle.color = new Color(1f, 1f, 1f, 0.5f);
            _reticle.sortingOrder = 45;
            _reticle.transform.localScale = Vector3.one * 0.5f;
            _reticle.enabled = false;
        }

        public void Configure(Camera camera, DestructibleTerrain t, List<WeaponDefinition> w)
        {
            cam = camera;
            terrain = t;
            weapons = w;
        }

        public void Begin(CritterUnit unit)
        {
            _unit = unit;
            _active = true;
            _fireRequested = false;
            if (previewLine != null)
            {
                previewLine.enabled = true;
                Color c = unit != null ? unit.teamColor : Color.white;
                previewLine.startColor = new Color(c.r, c.g, c.b, 0.9f);
                previewLine.endColor = new Color(c.r, c.g, c.b, 0.08f);
            }
            if (_reticle != null) _reticle.enabled = true;
        }

        public void End()
        {
            _active = false;
            if (previewLine != null) previewLine.enabled = false;
            if (_reticle != null) _reticle.enabled = false;
        }

        public bool ConsumeFireRequest()
        {
            if (_fireRequested) { _fireRequested = false; return true; }
            return false;
        }

        /// <summary>Called by the HUD fire button.</summary>
        public void RequestFire() => _fireRequested = true;

        private void Update()
        {
            if (!_active || _unit == null) return;

            HandleKeyboard();
            HandlePointer();
            HandleWeaponSwitch();
            HandleFireInput();
            UpdatePreview();
        }

        private void HandleKeyboard()
        {
            var k = Keyboard.current;
            if (k == null) return;

            float aDir = (k.leftArrowKey.isPressed || k.aKey.isPressed ? 1f : 0f)
                       - (k.rightArrowKey.isPressed || k.dKey.isPressed ? 1f : 0f);
            // Left raises the barrel on either side.
            if (aDir != 0f) _unit.angleDeg = Mathf.Clamp(_unit.angleDeg + aDir * keyboardAngleSpeed * Time.deltaTime, 1f, 179f);

            float pDir = (k.upArrowKey.isPressed || k.wKey.isPressed ? 1f : 0f)
                       - (k.downArrowKey.isPressed || k.sKey.isPressed ? 1f : 0f);
            if (pDir != 0f) _unit.power = Mathf.Clamp(_unit.power + pDir * keyboardPowerSpeed * Time.deltaTime, 0f, 100f);
        }

        private void HandlePointer()
        {
            var p = Pointer.current;
            if (p == null || cam == null) return;
            if (!p.press.isPressed) return;
            // Ignore presses on HUD controls.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Vector2 screen = p.position.ReadValue();
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            Vector2 dir = (Vector2)world - _unit.Position;
            if (dir.sqrMagnitude < 0.09f) return; // dead-zone near the unit

            _unit.angleDeg = Mathf.Repeat(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 360f);
            // Keep aim in the upper half for artillery feel.
            if (_unit.angleDeg > 180f) _unit.angleDeg = 180f - (_unit.angleDeg - 180f);
            _unit.angleDeg = Mathf.Clamp(_unit.angleDeg, 1f, 179f);
            _unit.power = Mathf.Clamp(dir.magnitude * dragPowerPerUnit, 5f, 100f);
        }

        private void HandleWeaponSwitch()
        {
            var k = Keyboard.current;
            if (k == null || weapons.Count == 0) return;
            if (k.qKey.wasPressedThisFrame)
                _unit.weaponIndex = (_unit.weaponIndex - 1 + weapons.Count) % weapons.Count;
            if (k.eKey.wasPressedThisFrame)
                _unit.weaponIndex = (_unit.weaponIndex + 1) % weapons.Count;
        }

        private void HandleFireInput()
        {
            var k = Keyboard.current;
            if (k != null && k.spaceKey.wasPressedThisFrame) _fireRequested = true;

            var m = Mouse.current;
            if (m != null && m.rightButton.wasPressedThisFrame) _fireRequested = true;
        }

        private void UpdatePreview()
        {
            if (previewLine == null || terrain == null || terrain.Field == null) return;

            WeaponDefinition w = _unit.CurrentWeapon;
            float speedMul = w != null ? w.speedMultiplier : 1f;

            float rad = _unit.angleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Vector2 start = _unit.Position + dir * (_unit.radius + 0.25f) + Vector2.up * 0.1f;
            Vector2 vel = ProjectileSimulator.LaunchVelocity(_unit.angleDeg, _unit.power, powerToSpeed, speedMul);

            SimResult sim = ProjectileSimulator.Simulate(
                start, vel, gravity, windX, dt, maxSteps, terrain.Field, null, _unit.index, projectileRadius);

            int shown = Mathf.Max(2, Mathf.RoundToInt(sim.Path.Count * aimAssistFraction));
            shown = Mathf.Min(shown, sim.Path.Count);
            previewLine.positionCount = shown;
            for (int i = 0; i < shown; i++)
                previewLine.SetPosition(i, sim.Path[i]);

            // Reticle at the predicted impact.
            if (_reticle != null)
            {
                if (sim.Hit)
                {
                    _reticle.enabled = true;
                    _reticle.transform.position = sim.Point;
                    float pulse = 0.45f + 0.08f * Mathf.Sin(Time.time * 6f);
                    _reticle.transform.localScale = Vector3.one * pulse;
                    Color c = _unit != null ? _unit.teamColor : Color.white;
                    _reticle.color = new Color(c.r, c.g, c.b, 0.55f);
                }
                else
                {
                    _reticle.enabled = false;
                }
            }
        }
    }
}
