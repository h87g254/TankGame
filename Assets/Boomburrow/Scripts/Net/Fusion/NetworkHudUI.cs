using UnityEngine;
using UnityEngine.UI;

namespace Boomburrow
{
    /// <summary>HUD adapter and connect panel for network matches.</summary>
    public sealed class NetworkHudUI : GameHud
    {
        public NetworkLauncher launcher;

        private RectTransform _connect;
        private InputField _room;
        private Text _status;

        private NetworkMatch M => NetworkMatch.Instance;
        private NetworkSceneRefs R => NetworkSceneRefs.Instance;
        private NetworkTank ActiveTank => M != null ? M.TeamTank(M.TurnTeam) : null;

        protected override void OnInit()
        {
            if (launcher == null) launcher = FindFirstObjectByType<NetworkLauncher>();
        }

        protected override bool Ready => M != null && M.Ready;
        protected override bool IsOver => M != null && M.WinnerTeam >= 0;
        protected override int Winner => M != null ? M.WinnerTeam : -1;
        protected override int ActiveTeam => M != null ? M.TurnTeam : 0;
        protected override string TurnLabel
        {
            get
            {
                if (M != null && !M.BothPresent) return "WAITING FOR OPPONENT…";
                var lt = M != null ? M.Local() : null;
                bool mine = lt != null && M != null && lt.Team == M.TurnTeam;
                return mine ? "YOUR TURN" : $"TEAM {(M != null ? M.TurnTeam : 0) + 1}'S TURN";
            }
        }
        protected override float ClockFraction => -1f; // no multiplayer shot clock yet
        protected override float Wind => M != null ? M.WindX : 0f;
        protected override float Angle => ActiveTank != null ? ActiveTank.AimAngle : 0f;
        protected override float Power => ActiveTank != null ? ActiveTank.AimPower : 0f;
        protected override string WeaponName
        {
            get
            {
                var t = ActiveTank;
                if (t == null || R == null || R.weapons == null || R.weapons.Count == 0) return "-";
                var w = R.weapons[Mathf.Clamp(t.WeaponIndex, 0, R.weapons.Count - 1)];
                return w != null ? w.displayName : "-";
            }
        }
        protected override int SlotCount => 2;
        protected override float HpFraction(int s)
        {
            var t = M != null ? M.TeamTank(s) : null;
            if (t == null || t.Visual == null) return 0f;
            float mx = t.Visual.maxHP;
            return mx > 0f ? t.HP / mx : 0f;
        }
        protected override int HpValue(int s)
        {
            var t = M != null ? M.TeamTank(s) : null;
            return t != null ? Mathf.CeilToInt(t.HP) : 0;
        }
        protected override bool CanAct
        {
            get { var lt = M != null ? M.Local() : null; return lt != null && M.BothPresent && lt.Team == M.TurnTeam && M.WinnerTeam < 0; }
        }
        protected override void OnFire()
        {
            if (CanAct && R != null && R.aim != null) R.aim.RequestFire();
        }
        protected override void OnCycleWeapon(int dir)
        {
            if (!CanAct) return;
            var lt = M.Local();
            if (lt == null || lt.Visual == null || R == null || R.weapons == null || R.weapons.Count == 0) return;
            int n = R.weapons.Count;
            lt.Visual.weaponIndex = (lt.Visual.weaponIndex + dir + n) % n;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }
        protected override bool ShowPlayAgain => false; // multiplayer restart is not wired yet
        protected override void OnPlayAgain() { }
        protected override string ControlsHint => "Drag / arrows aim · W/S power · Q/E weapon · SPACE or FIRE · ESC menu";

        // Connect panel.

        protected override void BuildExtra(Transform root)
        {
            _connect = UiKit.Rect("Connect", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 350));
            UiKit.Panel(_connect, UiKit.Glass);
            UiKit.LblAt(_connect, "PLAY ONLINE", 26, UiKit.Amber, TextAnchor.MiddleCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(-40, 40), true);
            UiKit.LblAt(_connect, "Open the same room name as a friend to meet.", 14, UiKit.TextDim, TextAnchor.MiddleCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -66), new Vector2(-40, 20));
            UiKit.LblAt(_connect, "Room name", 14, UiKit.TextDim, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(34, -98), new Vector2(-68, 20));
            _room = UiKit.Input(_connect, "boomburrow",
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -136), new Vector2(-64, 44));
            UiKit.Btn(_connect, "CONNECT", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0, -194), new Vector2(320, 54), new Color(0.4f, 0.2f, 0.06f, 0.95f), DoConnect, true);
            UiKit.Btn(_connect, "BACK TO MENU", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0, -256), new Vector2(220, 40), UiKit.GlassLight, BackToMenu, false);
            _status = UiKit.LblAt(_connect, "", 13, UiKit.TextDim, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(-30, 34));
            _connect.gameObject.SetActive(false);
        }

        private void DoConnect()
        {
            if (launcher != null) launcher.Connect(_room != null ? _room.text : "");
        }

        private void BackToMenu()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            UnityEngine.SceneManagement.SceneManager.LoadScene("Main");
        }

        protected override void RefreshExtra()
        {
            if (_connect == null) return;
            bool show = launcher != null && !launcher.Running && !Ready;
            if (_connect.gameObject.activeSelf != show) _connect.gameObject.SetActive(show);
            if (show && _status != null && launcher != null) _status.text = launcher.Status;
        }
    }
}
