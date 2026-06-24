using System.Collections;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>
    /// Multiplayer match controller. Replicates match state and replays shots on each client.
    /// </summary>
    public sealed class NetworkMatch : NetworkBehaviour
    {
        public static NetworkMatch Instance { get; private set; }

        [Networked] public int Seed { get; set; }
        [Networked] public int TurnTeam { get; set; }
        [Networked] public float WindX { get; set; }
        [Networked] public int ShotCount { get; set; }
        [Networked] public int WinnerTeam { get; set; }

        [Header("Sim (match TurnManager)")]
        public float gravity = 20f;
        public float powerToSpeed = 0.28f;
        public float projectileRadius = 0.18f;
        public float dt = 0.02f;
        public int maxSteps = 1500;
        public float projectileVisualSpeed = 18f;
        public float windMax = 6f;

        private readonly List<NetworkTank> _tanks = new List<NetworkTank>();
        private bool _terrainBuilt;
        private bool _aiming;
        private bool _shotPending;
        private int _lastTurnTeam = -1;

        private NetworkSceneRefs R => NetworkSceneRefs.Instance;

        public override void Spawned()
        {
            Instance = this;
            if (HasStateAuthority)
            {
                Seed = unchecked((int)(uint)Random.Range(int.MinValue, int.MaxValue));
                if (Seed == 0) Seed = 12345;
                TurnTeam = 0;
                WinnerTeam = -1;
                WindX = Random.Range(-windMax, windMax);
            }
            // Pick up tanks that spawned before the match object.
            foreach (var t in FindObjectsByType<NetworkTank>(FindObjectsSortMode.None)) RegisterTank(t);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this) Instance = null;
        }

        public void RegisterTank(NetworkTank t) { if (t != null && !_tanks.Contains(t)) _tanks.Add(t); }
        public void UnregisterTank(NetworkTank t) { _tanks.Remove(t); }

        public override void Render()
        {
            if (!_terrainBuilt && Seed != 0 && R != null && R.terrain != null)
            {
                R.terrain.Build((uint)Seed);
                if (R.cameraDirector != null) R.cameraDirector.Frame(R.terrain.Field);
                _terrainBuilt = true;
                _lastTurnTeam = TurnTeam;
            }

            // Reframe when the turn changes.
            if (_terrainBuilt && TurnTeam != _lastTurnTeam)
            {
                _lastTurnTeam = TurnTeam;
                if (R != null && R.cameraDirector != null) R.cameraDirector.FrameHome();
            }

            UpdateLocalAim();
        }

        public bool IsLocalPlayersTurn(NetworkTank t)
        {
            return t != null && t.HasInputAuthority && t.Team == TurnTeam && WinnerTeam < 0 && t.IsAlive && BothPresent;
        }

        /// <summary>True once both teams have a tank in the room.</summary>
        public bool BothPresent
        {
            get
            {
                bool t0 = false, t1 = false;
                for (int i = 0; i < _tanks.Count; i++)
                {
                    if (_tanks[i] == null) continue;
                    if (_tanks[i].Team == 0) t0 = true; else if (_tanks[i].Team == 1) t1 = true;
                }
                return t0 && t1;
            }
        }

        private NetworkTank LocalTank()
        {
            for (int i = 0; i < _tanks.Count; i++)
                if (_tanks[i] != null && _tanks[i].HasInputAuthority) return _tanks[i];
            return null;
        }

        private NetworkTank TankOfTeam(int team)
        {
            for (int i = 0; i < _tanks.Count; i++)
                if (_tanks[i] != null && _tanks[i].Team == team) return _tanks[i];
            return null;
        }

        private void UpdateLocalAim()
        {
            if (R == null || R.aim == null || !_terrainBuilt) return;
            var lt = LocalTank();

            // Release the local fire-lock once the turn moves on.
            if (_shotPending && (lt == null || lt.Team != TurnTeam || WinnerTeam >= 0)) _shotPending = false;

            bool myTurn = lt != null && IsLocalPlayersTurn(lt) && !_shotPending;

            if (myTurn && !_aiming) { PushAimParams(); R.aim.Begin(lt.Visual); _aiming = true; }
            else if (!myTurn && _aiming) { R.aim.End(); _aiming = false; }

            if (myTurn)
            {
                PushAimParams();
                if (R.aim.ConsumeFireRequest())
                {
                    R.aim.End();
                    _aiming = false;
                    _shotPending = true;
                    RpcFire(lt.Team, lt.Visual.angleDeg, lt.Visual.power, lt.Visual.weaponIndex);
                }
            }
        }

        private void PushAimParams()
        {
            R.aim.gravity = gravity;
            R.aim.windX = WindX;
            R.aim.powerToSpeed = powerToSpeed;
            R.aim.dt = dt;
            R.aim.maxSteps = maxSteps;
            R.aim.projectileRadius = projectileRadius;
            R.aim.terrain = R.terrain;
            R.aim.weapons = R.weapons;
        }

        [Rpc(RpcSources.All, RpcTargets.All)]
        public void RpcFire(int shooterTeam, float angle, float power, int weaponIndex)
        {
            StartCoroutine(PlayShot(shooterTeam, angle, power, weaponIndex));
        }

        private IEnumerator PlayShot(int shooterTeam, float angle, float power, int weaponIndex)
        {
            if (R == null || R.terrain == null) yield break;
            var shooter = TankOfTeam(shooterTeam);
            if (shooter == null) yield break;

            WeaponDefinition weapon = (R.weapons != null && R.weapons.Count > 0)
                ? R.weapons[Mathf.Clamp(weaponIndex, 0, R.weapons.Count - 1)] : null;

            shooter.Visual.PlayFireRecoil();

            // Muzzle flash and fire sound.
            float ra = angle * Mathf.Deg2Rad;
            Vector2 mdir = new Vector2(Mathf.Cos(ra), Mathf.Sin(ra));
            Vector2 muzzle = shooter.Visual.Position + mdir * (shooter.Visual.radius + 0.5f) + Vector2.up * 0.25f;
            MuzzleFlash.Spawn(muzzle, mdir, weapon != null ? weapon.projectileColor : new Color(1f, 0.85f, 0.4f));
            if (R.cameraDirector != null) R.cameraDirector.Shake(0.06f);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayFire();

            // Resolve from shared shot data.
            var ctx = BuildContext();
            var result = MatchResolver.Resolve(new ShotRequest(shooterTeam, angle, power, weaponIndex), ctx);

            if (R.projectilePrefab != null && result.Path != null && result.Path.Count > 0)
            {
                var proj = Instantiate(R.projectilePrefab);
                if (R.cameraDirector != null) R.cameraDirector.Follow(proj.transform);
                yield return proj.PlayRoutine(result.Path, projectileVisualSpeed, weapon);
                if (R.cameraDirector != null) R.cameraDirector.StopFollow();
            }

            bool hit = result.TerrainHit || result.DirectHitUnit >= 0;
            if (hit)
            {
                Color boom = weapon != null ? weapon.explosionColor : new Color(1f, 0.6f, 0.2f);
                float vis = weapon != null ? Mathf.Max(weapon.blastRadius, weapon.terrainRadius) : 1.5f;
                ExplosionView.Spawn(result.ImpactPoint, vis, boom);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayExplosion(vis);
                if (R.cameraDirector != null)
                {
                    R.cameraDirector.FocusImpact(result.ImpactPoint, 0.68f);
                    R.cameraDirector.Shake(Mathf.Clamp(vis * 0.14f, 0.1f, 0.6f));
                    R.cameraDirector.ZoomPunch(Mathf.Clamp(vis * 0.1f, 0.06f, 0.5f));
                    R.cameraDirector.Hitstop(Mathf.Clamp(vis * 0.03f, 0.03f, 0.08f));
                }
            }

            if (result.HasCarve) R.terrain.ApplyCarve(result.Carve);

            if (result.Damage != null)
            {
                for (int i = 0; i < result.Damage.Count; i++)
                {
                    var dmg = result.Damage[i];
                    var tk = TankOfTeam(dmg.UnitIndex);
                    if (tk == null) continue;

                    // Use replicated HP so the death popup matches on both clients.
                    bool lethal = tk.IsAlive && (tk.HP - dmg.Damage) <= 0f;
                    if (tk.Visual != null)
                    {
                        Vector2 dp = tk.Visual.Position + Vector2.up * (tk.Visual.radius + 0.9f);
                        DamageNumber.Spawn(dp, dmg.Damage,
                            lethal ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.55f, 0.35f), lethal);
                    }
                    if (lethal && R.cameraDirector != null)
                    {
                        R.cameraDirector.Hitstop(0.11f, 0.04f);
                        R.cameraDirector.Shake(0.4f);
                    }

                    tk.ApplyDamageIfOwned(dmg.Damage);
                }
            }

            yield return new WaitForSeconds(0.5f);

            // Only the match authority advances shared state.
            if (HasStateAuthority)
            {
                ShotCount++;
                AdvanceTurn();
            }
        }

        private void AdvanceTurn()
        {
            var alive = new HashSet<int>();
            for (int i = 0; i < _tanks.Count; i++)
                if (_tanks[i] != null && _tanks[i].IsAlive) alive.Add(_tanks[i].Team);

            if (alive.Count <= 1)
            {
                WinnerTeam = alive.Count == 1 ? FirstOf(alive) : -1;
                return;
            }

            // Next living team.
            int next = TurnTeam;
            for (int step = 0; step < 8; step++)
            {
                next = (next + 1) % 2;
                if (alive.Contains(next)) break;
            }
            TurnTeam = next;
            WindX = Random.Range(-windMax, windMax);
        }

        private static int FirstOf(HashSet<int> set)
        {
            foreach (var v in set) return v;
            return -1;
        }

        private MatchSimContext BuildContext()
        {
            var ctx = new MatchSimContext
            {
                Field = R.terrain.Field,
                Gravity = gravity,
                WindX = WindX,
                PowerToSpeed = powerToSpeed,
                ProjectileRadius = projectileRadius,
                Dt = dt,
                MaxSteps = maxSteps,
                Weapons = R.weapons
            };
            for (int i = 0; i < _tanks.Count; i++)
            {
                var t = _tanks[i];
                if (t == null) continue;
                ctx.Units.Add(new UnitSnapshot
                {
                    Index = t.Team,
                    Team = t.Team,
                    Pos = t.Visual.Position,
                    Radius = t.Visual.radius,
                    Alive = t.IsAlive
                });
            }
            return ctx;
        }

        // HUD accessors.
        public bool Ready => _terrainBuilt;
        public NetworkTank TeamTank(int team) => TankOfTeam(team);
        public NetworkTank Local() => LocalTank();
    }
}
