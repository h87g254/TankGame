using UnityEngine;

namespace Boomburrow
{
    /// <summary>Legacy IMGUI HUD for quick local testing.</summary>
    public sealed class MatchHud : MonoBehaviour
    {
        public TurnManager match;

        private GUIStyle _h1, _label, _banner;
        private bool _styled;

        private void Awake()
        {
            if (match == null) match = FindFirstObjectByType<TurnManager>();
        }

        private void EnsureStyles()
        {
            if (_styled) return;
            _h1 = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            _banner = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _styled = true;
        }

        private void OnGUI()
        {
            if (match == null) return;
            EnsureStyles();

            const float pad = 12f;
            GUILayout.BeginArea(new Rect(pad, pad, 360f, 220f));

            CritterUnit active = match.ActiveUnit;
            int team = active != null ? active.team : -1;
            GUI.color = team == 0 ? new Color(1f, 0.7f, 0.45f) : new Color(0.5f, 0.85f, 0.9f);
            GUILayout.Label(match.CurrentPhase == TurnManager.Phase.GameOver
                ? "Match over"
                : $"Team {team + 1}'s turn", _h1);
            GUI.color = Color.white;

            if (active != null && match.CurrentPhase != TurnManager.Phase.GameOver)
            {
                var w = active.CurrentWeapon;
                GUILayout.Label($"Angle: {active.angleDeg:0}°    Power: {active.power:0}", _label);
                GUILayout.Label($"Weapon (Q/E): {(w != null ? w.displayName : "-")}", _label);
                string windDir = match.WindX > 0.1f ? "→" : match.WindX < -0.1f ? "←" : "—";
                GUILayout.Label($"Wind: {windDir} {Mathf.Abs(match.WindX):0.0}", _label);
                GUILayout.Label($"Shot clock: {Mathf.CeilToInt(Mathf.Max(0f, match.TurnTimeRemaining))}s", _label);
            }

            GUILayout.Space(6f);
            var units = match.Units;
            if (units != null)
            {
                for (int i = 0; i < units.Count; i++)
                {
                    var u = units[i];
                    if (u == null) continue;
                    GUILayout.Label($"Team {u.team + 1} HP: {Mathf.CeilToInt(u.HP)}", _label);
                }
            }

            GUILayout.EndArea();

            // Controls hint, bottom-left.
            GUILayout.BeginArea(new Rect(pad, Screen.height - 70f, 720f, 60f));
            GUILayout.Label("Drag / arrows to aim · W/S or Up/Down power · Q/E weapon · SPACE or right-click to fire · ESC menu", _label);
            GUILayout.EndArea();

            if (match.CurrentPhase == TurnManager.Phase.GameOver)
            {
                GUI.color = match.Winner == 0 ? new Color(1f, 0.7f, 0.45f) : new Color(0.5f, 0.85f, 0.9f);
                var r = new Rect(0f, Screen.height * 0.35f, Screen.width, 80f);
                GUI.Label(r, match.Winner >= 0 ? $"Team {match.Winner + 1} wins!" : "Draw", _banner);
                GUI.color = Color.white;
                var r2 = new Rect(0f, Screen.height * 0.35f + 70f, Screen.width, 40f);
                GUI.Label(r2, "Press R to play again", _h1);
            }
        }
    }
}
