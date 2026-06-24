using UnityEngine;

namespace Boomburrow
{
    /// <summary>HUD adapter for the local match.</summary>
    public sealed class MatchHudUI : GameHud
    {
        public TurnManager match;

        protected override void OnInit()
        {
            if (match == null) match = FindFirstObjectByType<TurnManager>();
        }

        private CritterUnit Active => match != null ? match.ActiveUnit : null;

        protected override bool Ready => match != null;
        protected override bool IsOver => match.CurrentPhase == TurnManager.Phase.GameOver;
        protected override int Winner => match.Winner;
        protected override int ActiveTeam => Active != null ? Active.team : 0;
        protected override string TurnLabel => match.CurrentPhase == TurnManager.Phase.Resolving
            ? "INCOMING…" : $"TEAM {(Active != null ? Active.team : 0) + 1}'S TURN";
        protected override float ClockFraction => match.shotClock > 0.01f
            ? Mathf.Clamp01(match.TurnTimeRemaining / match.shotClock) : 0f;
        protected override float Wind => match.WindX;
        protected override float Angle => Active != null ? Active.angleDeg : 0f;
        protected override float Power => Active != null ? Active.power : 0f;
        protected override string WeaponName
        {
            get { var w = Active != null ? Active.CurrentWeapon : null; return w != null ? w.displayName : "-"; }
        }
        protected override int SlotCount => match.Units != null ? match.Units.Count : 0;
        protected override float HpFraction(int s)
        {
            var u = match.Units[s];
            return u != null && u.maxHP > 0f ? u.HP / u.maxHP : 0f;
        }
        protected override int HpValue(int s)
        {
            var u = match.Units[s];
            return u != null ? Mathf.CeilToInt(u.HP) : 0;
        }
        protected override bool CanAct => match.CurrentPhase == TurnManager.Phase.Aiming;

        protected override void OnFire()
        {
            if (match.CurrentPhase == TurnManager.Phase.Aiming && match.aim != null) match.aim.RequestFire();
        }

        protected override void OnCycleWeapon(int dir)
        {
            if (match.CurrentPhase != TurnManager.Phase.Aiming) return;
            var u = match.ActiveUnit;
            if (u == null || match.weapons == null || match.weapons.Count == 0) return;
            int n = match.weapons.Count;
            u.weaponIndex = (u.weaponIndex + dir + n) % n;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }

        protected override bool ShowPlayAgain => true;
        protected override void OnPlayAgain() { if (match != null) match.StartMatch(); }
        protected override string ControlsHint => "Drag / arrows aim · W/S power · Q/E weapon · SPACE or FIRE · ESC menu";
    }
}
