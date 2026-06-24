using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Boomburrow
{
    /// <summary>
    /// Runs a local match. It builds each shot request, asks the active authority to resolve it,
    /// then applies the result to the scene.
    /// </summary>
    public sealed class TurnManager : MonoBehaviour
    {
        public enum Phase { Setup, Aiming, Resolving, GameOver }

        [Header("Scene refs")]
        public DestructibleTerrain terrain;
        public CritterUnit[] units = new CritterUnit[0];
        public AimController aim;
        public CameraDirector cameraDirector;
        public ProjectileView projectilePrefab;
        [Tooltip("Shot resolver for this match. Leave empty to use local hotseat rules.")]
        public MonoBehaviour authorityBehaviour;

        [Header("Content")]
        public List<WeaponDefinition> weapons = new List<WeaponDefinition>();

        [Header("Simulation")]
        public float gravity = 20f;
        public float powerToSpeed = 0.28f;
        public float projectileRadius = 0.18f;
        public float dt = 0.02f;
        public int maxSteps = 1500;
        public float projectileVisualSpeed = 18f;

        [Header("Match rules")]
        public float shotClock = 25f;
        public float windMax = 6f;
        public bool randomizeSeed = true;
        public uint fixedSeed = 12345u;
        public float[] spawnXFractions = { 0.15f, 0.85f };

        // HUD read state.
        public Phase CurrentPhase { get; private set; } = Phase.Setup;
        public int ActiveIndex { get; private set; }
        public CritterUnit ActiveUnit => (units != null && ActiveIndex < units.Length) ? units[ActiveIndex] : null;
        public float WindX { get; private set; }
        public int Winner { get; private set; } = -1;
        public float TurnTimeRemaining { get; private set; }
        public uint CurrentSeed { get; private set; }
        public IReadOnlyList<CritterUnit> Units => units;

        // Keeps the wind rolls separate from terrain generation.
        private const uint WindSeedMix = 0x5DEECE66u;

        private INetworkAuthority _authority;
        private GameRandom _windRng;

        private void Start()
        {
            _authority = authorityBehaviour as INetworkAuthority;
            if (_authority == null)
            {
                _authority = gameObject.AddComponent<LocalAuthority>();
                Debug.LogWarning("[Boomburrow] No INetworkAuthority assigned; defaulted to LocalAuthority.");
            }

            if (aim != null) aim.Configure(cameraDirector != null ? cameraDirector.cam : Camera.main, terrain, weapons);

            StartMatch();
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame && Application.CanStreamedLevelBeLoaded("Main"))
            {
                SceneManager.LoadScene("Main");
                return;
            }

            switch (CurrentPhase)
            {
                case Phase.Aiming:
                    TickAiming();
                    break;
                case Phase.GameOver:
                    if (keys != null && keys.rKey.wasPressedThisFrame) StartMatch();
                    break;
            }
        }

        public void StartMatch()
        {
            StopAllCoroutines();
            CurrentPhase = Phase.Setup;
            Winner = -1;

            // Pick the terrain seed for this match.
            CurrentSeed = randomizeSeed
                ? unchecked((uint)Random.Range(int.MinValue, int.MaxValue))
                : fixedSeed;
            _windRng = new GameRandom(CurrentSeed ^ WindSeedMix);

            terrain.Build(CurrentSeed);

            // Place and reset units along the terrain.
            for (int i = 0; i < units.Length; i++)
            {
                var u = units[i];
                if (u == null) continue;
                u.index = i;
                float frac = i < spawnXFractions.Length ? spawnXFractions[i] : (float)(i + 1) / (units.Length + 1);
                float x = terrain.Field.OriginX + terrain.Field.Width * frac;
                u.transform.position = new Vector3(x, 0f, 0f);
                u.ResetForMatch();
                u.Settle(terrain);
                u.angleDeg = x < (terrain.Field.OriginX + terrain.Field.Width * 0.5f) ? 50f : 130f;
                u.power = 55f;
                u.weaponIndex = 0;
                u.loadout = weapons;
            }

            if (cameraDirector != null) cameraDirector.Frame(terrain.Field);

            ActiveIndex = 0;
            BeginTurn();
        }

        private void BeginTurn()
        {
            if (CheckForWinner()) return;

            // Skip dead units.
            int guard = 0;
            while (!units[ActiveIndex].Alive && guard++ < units.Length) ActiveIndex = (ActiveIndex + 1) % units.Length;

            WindX = _windRng.Range(-windMax, windMax);
            TurnTimeRemaining = shotClock;
            CurrentPhase = Phase.Aiming;

            if (cameraDirector != null) cameraDirector.FrameHome();

            if (aim != null)
            {
                PushSimParamsToAim();
                aim.Begin(units[ActiveIndex]);
            }
        }

        private void TickAiming()
        {
            TurnTimeRemaining -= Time.deltaTime;
            bool timeUp = TurnTimeRemaining <= 0f;
            bool fired = aim != null && aim.ConsumeFireRequest();
            if (fired || timeUp)
                FireActive();
        }

        private void FireActive()
        {
            CurrentPhase = Phase.Resolving;
            if (aim != null) aim.End();

            CritterUnit shooter = units[ActiveIndex];
            shooter.PlayFireRecoil();

            // Flash from the barrel tip.
            float ra = shooter.angleDeg * Mathf.Deg2Rad;
            Vector2 mdir = new Vector2(Mathf.Cos(ra), Mathf.Sin(ra));
            Vector2 muzzle = shooter.Position + mdir * (shooter.radius + 0.5f) + Vector2.up * 0.25f;
            WeaponDefinition mw = shooter.CurrentWeapon;
            MuzzleFlash.Spawn(muzzle, mdir, mw != null ? mw.projectileColor : new Color(1f, 0.85f, 0.4f));
            if (cameraDirector != null) cameraDirector.Shake(0.06f);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayFire();

            var ctx = BuildContext();
            var req = new ShotRequest(shooter.index, shooter.angleDeg, shooter.power, shooter.weaponIndex);
            ShotResult result = _authority.ResolveShot(req, ctx);

            StartCoroutine(PlayResult(result));
        }

        private IEnumerator PlayResult(ShotResult result)
        {
            WeaponDefinition weapon = weapons.Count > 0
                ? weapons[Mathf.Clamp(result.WeaponIndex, 0, weapons.Count - 1)]
                : null;

            // Play the resolved projectile path.
            if (projectilePrefab != null && result.Path != null && result.Path.Count > 0)
            {
                ProjectileView proj = Instantiate(projectilePrefab);
                if (cameraDirector != null) cameraDirector.Follow(proj.transform);
                yield return proj.PlayRoutine(result.Path, projectileVisualSpeed, weapon);
                if (cameraDirector != null) cameraDirector.StopFollow();
            }

            // Apply impact feedback, terrain change, and damage.
            bool hit = result.TerrainHit || result.DirectHitUnit >= 0;
            if (hit)
            {
                Color boom = weapon != null ? weapon.explosionColor : new Color(1f, 0.6f, 0.2f);
                float vis = weapon != null ? Mathf.Max(weapon.blastRadius, weapon.terrainRadius) : 1.5f;
                ExplosionView.Spawn(result.ImpactPoint, vis, boom);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayExplosion(vis);
                if (cameraDirector != null)
                {
                    cameraDirector.FocusImpact(result.ImpactPoint, 0.68f);
                    cameraDirector.Shake(Mathf.Clamp(vis * 0.14f, 0.1f, 0.6f));
                    cameraDirector.ZoomPunch(Mathf.Clamp(vis * 0.1f, 0.06f, 0.5f));
                    cameraDirector.Hitstop(Mathf.Clamp(vis * 0.03f, 0.03f, 0.08f));
                }
            }

            if (result.HasCarve) terrain.ApplyCarve(result.Carve);

            if (result.Damage != null)
            {
                for (int i = 0; i < result.Damage.Count; i++)
                {
                    var d = result.Damage[i];
                    if (d.UnitIndex < 0 || d.UnitIndex >= units.Length) continue;
                    var u = units[d.UnitIndex];
                    if (u == null) continue;

                    bool wasAlive = u.Alive;
                    u.ApplyDamage(d.Damage);
                    bool lethal = wasAlive && !u.Alive;

                    Vector2 dp = u.Position + Vector2.up * (u.radius + 0.9f);
                    DamageNumber.Spawn(dp, d.Damage,
                        lethal ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.55f, 0.35f), lethal);

                    if (lethal && cameraDirector != null)
                    {
                        cameraDirector.Hitstop(0.11f, 0.04f);
                        cameraDirector.Shake(0.4f);
                    }
                }
            }

            // Settle survivors onto the updated ground.
            for (int i = 0; i < units.Length; i++)
                if (units[i] != null && units[i].Alive) units[i].Settle(terrain);

            yield return new WaitForSeconds(0.5f);

            if (CheckForWinner()) yield break;

            ActiveIndex = (ActiveIndex + 1) % units.Length;
            BeginTurn();
        }

        private MatchSimContext BuildContext()
        {
            var ctx = new MatchSimContext
            {
                Field = terrain.Field,
                Gravity = gravity,
                WindX = WindX,
                PowerToSpeed = powerToSpeed,
                ProjectileRadius = projectileRadius,
                Dt = dt,
                MaxSteps = maxSteps,
                Weapons = weapons
            };
            for (int i = 0; i < units.Length; i++)
                if (units[i] != null) ctx.Units.Add(units[i].Snapshot());
            return ctx;
        }

        private void PushSimParamsToAim()
        {
            aim.gravity = gravity;
            aim.windX = WindX;
            aim.powerToSpeed = powerToSpeed;
            aim.dt = dt;
            aim.maxSteps = maxSteps;
            aim.projectileRadius = projectileRadius;
            aim.terrain = terrain;
            aim.weapons = weapons;
        }

        /// <summary>Win when only one team has living units left.</summary>
        private bool CheckForWinner()
        {
            int aliveTeams = 0;
            int lastTeam = -1;
            var seen = new HashSet<int>();
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i] != null && units[i].Alive && !seen.Contains(units[i].team))
                {
                    seen.Add(units[i].team);
                    aliveTeams++;
                    lastTeam = units[i].team;
                }
            }

            if (aliveTeams <= 1)
            {
                Winner = lastTeam;
                CurrentPhase = Phase.GameOver;
                if (aim != null) aim.End();
                if (cameraDirector != null) cameraDirector.FrameHome();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayGameOver();
                return true;
            }
            return false;
        }
    }
}
