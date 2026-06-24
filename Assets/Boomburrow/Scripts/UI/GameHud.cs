using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Boomburrow
{
    /// <summary>Shared in-game HUD layout for local and network matches.</summary>
    public abstract class GameHud : MonoBehaviour
    {
        public Canvas canvasRoot;

        private Text _turnText, _windText, _angleText, _powerText, _weaponText, _gameOverText;
        private Image _clockFill;
        private readonly Text[] _hpText = new Text[2];
        private readonly Image[] _hpFill = new Image[2];
        private RectTransform _hudRoot, _gameOver;
        private Button _fireBtn, _prevBtn, _nextBtn, _againBtn;

        protected static Color TeamColor(int t) => t == 0
            ? new Color(0.95f, 0.55f, 0.25f) : new Color(0.3f, 0.7f, 0.85f);

        // Data hooks.
        protected abstract bool Ready { get; }
        protected abstract bool IsOver { get; }
        protected abstract int Winner { get; }
        protected abstract int ActiveTeam { get; }
        protected abstract string TurnLabel { get; }
        protected abstract float ClockFraction { get; } // < 0 hides the clock
        protected abstract float Wind { get; }
        protected abstract float Angle { get; }
        protected abstract float Power { get; }
        protected abstract string WeaponName { get; }
        protected abstract int SlotCount { get; }
        protected abstract float HpFraction(int slot);
        protected abstract int HpValue(int slot);
        protected abstract bool CanAct { get; }
        protected abstract void OnFire();
        protected abstract void OnCycleWeapon(int dir);
        protected abstract bool ShowPlayAgain { get; }
        protected abstract void OnPlayAgain();
        protected abstract string ControlsHint { get; }
        protected virtual void OnInit() { }
        protected virtual void BuildExtra(Transform root) { }
        protected virtual void RefreshExtra() { }
        protected virtual void OnMenu()
        {
            if (Application.CanStreamedLevelBeLoaded("Main")) SceneManager.LoadScene("Main");
        }

        protected void Start()
        {
            OnInit();
            if (canvasRoot == null) canvasRoot = GetComponentInChildren<Canvas>();
            BuildHud();
            BuildExtra(canvasRoot.transform);
        }

        private void BuildHud()
        {
            var root = canvasRoot.transform;
            _hudRoot = UiKit.Rect("HUD", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _hudRoot.offsetMin = Vector2.zero; _hudRoot.offsetMax = Vector2.zero;

            // Turn banner and shot clock.
            var banner = UiKit.Rect("Banner", _hudRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(470, 74));
            UiKit.Panel(banner, UiKit.Glass);
            AccentBar(banner);
            _turnText = UiKit.LblAt(banner, "TEAM 1'S TURN", 26, TeamColor(0), TextAnchor.MiddleCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(-20, 40), true);
            _windText = UiKit.LblAt(banner, "WIND —", 16, UiKit.TextDim, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(-20, 26));
            _clockFill = UiKit.Bar(_hudRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -94), new Vector2(430, 8), UiKit.Amber);

            BuildTeamPanel(0, true);
            BuildTeamPanel(1, false);

            // Control bar
            var ctrl = UiKit.Rect("Controls", _hudRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(820, 96));
            UiKit.Panel(ctrl, UiKit.Glass);
            _angleText = UiKit.LblAt(ctrl, "ANGLE  45°", 20, UiKit.TextCol, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -16), new Vector2(190, 30));
            _powerText = UiKit.LblAt(ctrl, "POWER  55", 20, UiKit.TextCol, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -52), new Vector2(190, 30));

            _prevBtn = ActionBtn(ctrl, "◄", new Vector2(-130, 0), new Vector2(46, 46), UiKit.GlassLight, () => OnCycleWeapon(-1), false);
            _weaponText = UiKit.LblAt(ctrl, "Mortar", 20, UiKit.Amber, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(170, 40), true);
            _nextBtn = ActionBtn(ctrl, "►", new Vector2(130, 0), new Vector2(46, 46), UiKit.GlassLight, () => OnCycleWeapon(1), false);
            _fireBtn = ActionBtn(ctrl, "FIRE", new Vector2(0, 0), new Vector2(150, 60), new Color(0.4f, 0.2f, 0.06f, 0.95f), OnFire, true);
            ((RectTransform)_fireBtn.transform).anchorMin = ((RectTransform)_fireBtn.transform).anchorMax = new Vector2(1, 0.5f);
            ((RectTransform)_fireBtn.transform).pivot = new Vector2(1, 0.5f);
            ((RectTransform)_fireBtn.transform).anchoredPosition = new Vector2(-20, 0);

            UiKit.LblAt(_hudRoot, ControlsHint, 14, UiKit.TextDim, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 122), new Vector2(900, 22));

            BuildGameOver(root);
        }

        private Button ActionBtn(Transform parent, string label, Vector2 pos, Vector2 size, Color bg, System.Action onClick, bool amber)
        {
            var b = UiKit.Btn(parent, label, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, bg, onClick, amber);
            var cb = b.colors; cb.disabledColor = new Color(0.4f, 0.4f, 0.45f, 0.5f); b.colors = cb;
            return b;
        }

        private void AccentBar(RectTransform banner)
        {
            var bar = UiKit.Rect("Accent", banner, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 3));
            bar.offsetMin = new Vector2(0, bar.offsetMin.y); bar.offsetMax = new Vector2(0, bar.offsetMax.y);
            UiKit.Panel(bar, UiKit.Amber);
        }

        private void BuildTeamPanel(int slot, bool left)
        {
            var anchor = new Vector2(left ? 0 : 1, 1);
            var pos = new Vector2(left ? 22 : -22, -18);
            var panel = UiKit.Rect("Team" + slot, _hudRoot, anchor, anchor, anchor, pos, new Vector2(320, 72));
            UiKit.Panel(panel, UiKit.Glass);
            UiKit.LblAt(panel, "TEAM " + (slot + 1), 18, TeamColor(slot), left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(-28, 28), true);
            _hpFill[slot] = UiKit.Bar(panel, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(-28, 16), UiKit.Good);
            _hpText[slot] = UiKit.LblAt(panel, "100", 14, UiKit.TextCol, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(-34, 16));
        }

        private void BuildGameOver(Transform root)
        {
            _gameOver = UiKit.Rect("GameOver", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _gameOver.offsetMin = Vector2.zero; _gameOver.offsetMax = Vector2.zero;
            _gameOver.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.62f);

            var card = UiKit.Rect("Card", _gameOver, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 280));
            UiKit.Panel(card, UiKit.Glass);
            _gameOverText = UiKit.LblAt(card, "TEAM 1 WINS", 44, UiKit.Amber, TextAnchor.MiddleCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(-40, 70), true);
            _againBtn = UiKit.Btn(card, "PLAY AGAIN", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(300, 64), new Color(0.4f, 0.2f, 0.06f, 0.95f), OnPlayAgain, true);
            UiKit.Btn(card, "MAIN MENU", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(300, 56), UiKit.GlassLight, OnMenu);

            _gameOver.gameObject.SetActive(false);
        }

        protected void Update()
        {
            Refresh();
            RefreshExtra();
        }

        private void Refresh()
        {
            bool ready = Ready;
            if (_hudRoot.gameObject.activeSelf != ready) _hudRoot.gameObject.SetActive(ready);
            bool over = ready && IsOver;
            if (_gameOver.gameObject.activeSelf != over) _gameOver.gameObject.SetActive(over);
            if (!ready) return;

            if (!over)
            {
                _turnText.text = TurnLabel;
                _turnText.color = TeamColor(ActiveTeam);

                float cf = ClockFraction;
                var track = _clockFill.transform.parent.gameObject;
                if (track.activeSelf != (cf >= 0f)) track.SetActive(cf >= 0f);
                if (cf >= 0f) _clockFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(cf), 1f);

                _windText.text = WindStr(Wind);
                _angleText.text = $"ANGLE  {Angle:0}°";
                _powerText.text = $"POWER  {Power:0}";
                _weaponText.text = WeaponName;

                bool act = CanAct;
                _fireBtn.interactable = act; _prevBtn.interactable = act; _nextBtn.interactable = act;
            }

            for (int s = 0; s < 2 && s < SlotCount; s++)
            {
                float f = HpFraction(s);
                _hpFill[s].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(f), 1f);
                _hpFill[s].color = f > 0.5f ? Color.Lerp(UiKit.Warn, UiKit.Good, (f - 0.5f) * 2f)
                                            : Color.Lerp(UiKit.Bad, UiKit.Warn, f * 2f);
                _hpText[s].text = HpValue(s).ToString();
            }

            if (over)
            {
                _gameOverText.text = Winner >= 0 ? $"TEAM {Winner + 1} WINS" : "DRAW";
                _gameOverText.color = Winner >= 0 ? TeamColor(Winner) : UiKit.TextCol;
                if (_againBtn != null) _againBtn.gameObject.SetActive(ShowPlayAgain);
            }
        }

        protected static string WindStr(float w)
        {
            string dir = w > 0.1f ? "►" : w < -0.1f ? "◄" : "—";
            return $"WIND  {dir}  {Mathf.Abs(w):0.0}";
        }
    }
}
