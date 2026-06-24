using Fusion;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>Replicated tank state backed by the regular CritterUnit visuals.</summary>
    [RequireComponent(typeof(CritterUnit))]
    public sealed class NetworkTank : NetworkBehaviour
    {
        private static readonly Color ColorA = new Color(0.95f, 0.55f, 0.25f);
        private static readonly Color ColorB = new Color(0.3f, 0.7f, 0.85f);

        [Networked] public int Team { get; set; }
        [Networked] public float PosX { get; set; }
        [Networked] public float HP { get; set; }
        [Networked] public float AimAngle { get; set; }
        [Networked] public float AimPower { get; set; }
        [Networked] public int WeaponIndex { get; set; }
        [Networked] public NetworkBool Alive { get; set; }

        private CritterUnit _visual;
        private bool _deadShown;

        public CritterUnit Visual => _visual;
        public bool IsAlive => Alive;

        public override void Spawned()
        {
            _visual = GetComponent<CritterUnit>();
            _visual.index = Team;
            _visual.team = Team;
            _visual.teamColor = Team == 0 ? ColorA : ColorB;

            if (HasStateAuthority)
            {
                HP = _visual.maxHP;
                Alive = true;
            }

            if (NetworkMatch.Instance != null) NetworkMatch.Instance.RegisterTank(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (NetworkMatch.Instance != null) NetworkMatch.Instance.UnregisterTank(this);
        }

        public override void Render()
        {
            if (_visual == null) return;
            var refs = NetworkSceneRefs.Instance;

            // Networked X, terrain-snapped Y.
            Vector3 p = transform.position;
            p.x = PosX;
            if (refs != null && refs.terrain != null && refs.terrain.Field != null)
                p.y = refs.terrain.HeightAt(PosX) + _visual.restOffset;
            transform.position = p;

            // Owner drives aim on its turn; other clients mirror the networked values.
            bool myTurn = HasInputAuthority && NetworkMatch.Instance != null && NetworkMatch.Instance.IsLocalPlayersTurn(this);
            if (myTurn)
            {
                AimAngle = _visual.angleDeg;
                AimPower = _visual.power;
                WeaponIndex = _visual.weaponIndex;
            }
            else
            {
                _visual.angleDeg = AimAngle;
                _visual.power = AimPower;
                _visual.weaponIndex = WeaponIndex;
            }

            if (!Alive && !_deadShown)
            {
                _deadShown = true;
                _visual.ShowDeath();
            }
        }

        /// <summary>Apply damage on the tank owner.</summary>
        public void ApplyDamageIfOwned(float dmg)
        {
            if (!HasStateAuthority || !Alive) return;
            HP = Mathf.Max(0f, HP - dmg);
            if (HP <= 0f) Alive = false;
        }
    }
}
