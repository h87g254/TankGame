using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Boomburrow
{
    /// <summary>Player tank visuals, health, aim state, and weapon loadout.</summary>
    public sealed class CritterUnit : MonoBehaviour
    {
        [Header("Identity")]
        public int index;
        public int team;
        public Color teamColor = new Color(0.95f, 0.55f, 0.25f);

        [Header("Stats")]
        public float maxHP = 100f;
        public float radius = 0.8f;
        [Tooltip("Vertical offset from the terrain surface to the tank pivot.")]
        public float restOffset = 0.5f;

        [Header("Tank art")]
        public Sprite hullSprite;
        public Sprite barrelSprite;
        [Tooltip("Optional 2D-lit material.")]
        public Material litMaterial;
        [Tooltip("Turret mount position relative to the hull pivot.")]
        public Vector2 barrelMountOffset = new Vector2(-0.1f, 0.28f);

        [Header("Aim state")]
        public float angleDeg = 45f;
        [Range(0f, 100f)] public float power = 55f;
        public int weaponIndex = 0;
        public List<WeaponDefinition> loadout = new List<WeaponDefinition>();

        [Header("Juice")]
        public float recoilKick = 0.28f;

        [Header("Tank lights (2D)")]
        public Color muzzleLightColor = new Color(1f, 0.72f, 0.38f);
        public float muzzleLightIntensity = 0.5f;
        public float muzzleLightRadius = 2.6f;
        public float muzzleLightDistance = 1.25f;
        public Color headlightColor = new Color(1f, 0.93f, 0.78f);
        public float headlightIntensity = 0.45f;
        public float headlightRadius = 4.5f;
        public float headlightDistance = 1.3f;

        public float HP { get; private set; }
        public bool Alive => HP > 0f;
        public Vector2 Position => transform.position;

        private SpriteRenderer _shadow;
        private SpriteRenderer _hull;
        private Transform _barrelPivot;
        private SpriteRenderer _barrel;
        private SpriteRenderer _pennant;
        private Vector3 _barrelBase;
        private float _barrelRecoil;
        private Light2D _muzzleLight;
        private Light2D _headlight;
        private float _muzzlePulse;

        private void Awake()
        {
            BuildVisuals();
            HP = maxHP;
        }

        private void BuildVisuals()
        {
            if (_hull != null) return;

            // Shadow
            _shadow = MakeSprite("Shadow", transform, PrimitiveSprites.Circle(), new Color(0f, 0f, 0f, 0.24f), 4);
            _shadow.transform.localScale = new Vector3(radius * 2.6f, radius * 0.8f, 1f);
            _shadow.transform.localPosition = new Vector3(0f, -restOffset * 0.9f, 0f);

            // Hull
            _hull = MakeSprite("Hull", transform, hullSprite != null ? hullSprite : PrimitiveSprites.Circle(), Color.white, 5);
            if (hullSprite != null)
            {
                _hull.color = Color.white;
                _hull.flipX = team == 1;
            }
            else
            {
                _hull.color = teamColor; // placeholder
                _hull.transform.localScale = Vector3.one * (radius * 2f);
            }

            // Barrel on a pivot at the turret mount.
            float mountX = team == 0 ? barrelMountOffset.x : -barrelMountOffset.x;
            _barrelPivot = new GameObject("BarrelPivot").transform;
            _barrelPivot.SetParent(transform, false);
            _barrelPivot.localPosition = new Vector3(mountX, barrelMountOffset.y, 0f);

            if (barrelSprite != null)
            {
                _barrel = MakeSprite("Barrel", _barrelPivot, barrelSprite, Color.white, 6);
                _barrelBase = Vector3.zero; // breech-pivoted sprite sits at the mount
            }
            else
            {
                _barrel = MakeSprite("Barrel", _barrelPivot, PrimitiveSprites.Square(), new Color(0.22f, 0.22f, 0.25f), 6);
                _barrel.transform.localScale = new Vector3(radius * 1.3f, radius * 0.3f, 1f);
                _barrelBase = new Vector3(radius * 0.7f, 0f, 0f);
            }
            _barrel.transform.localPosition = _barrelBase;

            // Team marker (subtle diamond) above the tank.
            _pennant = MakeSprite("Pennant", transform, PrimitiveSprites.Square(),
                new Color(teamColor.r, teamColor.g, teamColor.b, 0.9f), 7);
            _pennant.transform.localScale = Vector3.one * 0.26f;
            _pennant.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _pennant.transform.localPosition = new Vector3(0f, radius + 0.6f, 0f);

            // Use the lit material when one is assigned.
            if (litMaterial != null)
            {
                _hull.sharedMaterial = litMaterial;
                _barrel.sharedMaterial = litMaterial;
                _shadow.sharedMaterial = litMaterial;
                _pennant.sharedMaterial = litMaterial;
            }

            // Tank lights.
            _muzzleLight = MakePointLight("MuzzleLight", _barrelPivot, muzzleLightColor, muzzleLightIntensity, muzzleLightRadius);
            _muzzleLight.transform.localPosition = new Vector3(muzzleLightDistance, 0f, 0f);

            float fx = (team == 0 ? 1f : -1f) * headlightDistance;
            _headlight = MakePointLight("Headlight", transform, headlightColor, headlightIntensity, headlightRadius);
            _headlight.transform.localPosition = new Vector3(fx, 0.1f, 0f);
        }

        private static Light2D MakePointLight(string name, Transform parent, Color color, float intensity, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.pointLightInnerRadius = 0f;
            l.pointLightOuterRadius = radius;
            l.falloffIntensity = 0.7f;
            l.blendStyleIndex = 0;
            return l;
        }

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

        private void Update()
        {
            _barrelRecoil = Mathf.Lerp(_barrelRecoil, 0f, Time.deltaTime * 8f);
            _muzzlePulse = Mathf.Lerp(_muzzlePulse, 0f, Time.deltaTime * 6f);
            if (_muzzleLight != null) _muzzleLight.intensity = muzzleLightIntensity + _muzzlePulse * 1.4f;
        }

        private void LateUpdate()
        {
            if (_barrelPivot != null)
                _barrelPivot.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            if (_barrel != null)
                _barrel.transform.localPosition = _barrelBase - new Vector3(_barrelRecoil, 0f, 0f);
        }

        public void ResetForMatch()
        {
            HP = maxHP;
            if (_hull == null) BuildVisuals();
            if (_hull != null)
            {
                if (hullSprite != null) { _hull.color = Color.white; _hull.flipX = team == 1; }
                else _hull.color = teamColor;
            }
            if (_barrel != null) _barrel.enabled = true;
            if (_pennant != null) { _pennant.enabled = true; _pennant.color = new Color(teamColor.r, teamColor.g, teamColor.b, 0.9f); }
        }

        /// <summary>Snap to rest on the current terrain surface at this unit's X.</summary>
        public void Settle(DestructibleTerrain terrain)
        {
            if (terrain == null) return;
            Vector3 p = transform.position;
            p.y = terrain.HeightAt(p.x) + restOffset;
            transform.position = p;
        }

        public void PlayFireRecoil()
        {
            _barrelRecoil = recoilKick;
            _muzzlePulse = 1f;
        }

        public void ApplyDamage(float dmg)
        {
            if (!Alive) return;
            HP = Mathf.Max(0f, HP - dmg);
            if (!Alive) Die();
        }

        private void Die()
        {
            ShowDeath();
            StartCoroutine(SinkABit());
        }

        /// <summary>Apply the destroyed look.</summary>
        public void ShowDeath()
        {
            if (_hull == null) BuildVisuals();
            if (_hull != null) _hull.color = new Color(0.4f, 0.4f, 0.43f);
            if (_barrel != null) _barrel.color = new Color(0.4f, 0.4f, 0.43f);
            if (_pennant != null) _pennant.enabled = false;
            if (_muzzleLight != null) _muzzleLight.enabled = false;
            if (_headlight != null) _headlight.enabled = false;
        }

        private IEnumerator SinkABit()
        {
            float t = 0f;
            Vector3 from = transform.position;
            Vector3 to = from + Vector3.down * (radius * 0.4f);
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(from, to, t / 0.4f);
                yield return null;
            }
        }

        public WeaponDefinition CurrentWeapon
        {
            get
            {
                if (loadout == null || loadout.Count == 0) return null;
                return loadout[Mathf.Clamp(weaponIndex, 0, loadout.Count - 1)];
            }
        }

        public UnitSnapshot Snapshot() => new UnitSnapshot
        {
            Index = index,
            Team = team,
            Pos = Position,
            Radius = radius,
            Alive = Alive
        };
    }
}
