using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Boomburrow
{
    /// <summary>Runtime-built main menu with a live battlefield backdrop.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        [Header("Scene refs (set by builder)")]
        public Canvas canvasRoot;
        public CameraDirector cameraDirector;
        public DestructibleTerrain terrain;
        public CritterUnit playerTank;
        public CritterUnit enemyTank;
        public ProjectileView projectilePrefab;
        public List<WeaponDefinition> weapons = new List<WeaponDefinition>();

        [Header("Config")]
        public string localScene = "Match";
        public string onlineScene = "Network";
        public string version = "v0.1";

        // ---- palette -----------------------------------------------------------------------------
        private static readonly Color Amber       = new Color(1f, 0.66f, 0.22f);
        private static readonly Color AmberBright = new Color(1f, 0.82f, 0.46f);
        private static readonly Color Ink         = new Color(0.015f, 0.02f, 0.035f);
        private static readonly Color Glass       = new Color(0.05f, 0.06f, 0.09f, 0.93f);
        private static readonly Color GlassLight  = new Color(0.13f, 0.15f, 0.19f, 0.95f);
        private static readonly Color GlassActive = new Color(0.28f, 0.18f, 0.06f, 0.97f);
        private static readonly Color TextCol     = new Color(0.94f, 0.95f, 0.97f);
        private static readonly Color TextDim     = new Color(0.62f, 0.67f, 0.74f);

        // ---- runtime state -----------------------------------------------------------------------
        private Font _font;
        private Sprite _panel, _soft, _glow, _square;
        private Camera _cam;
        private BackgroundView _background;
        private bool _reducedMotion;
        private bool _demoBusy;
        private float _ambientTimer = 6f;
        private float _time;

        private Image _intro;
        private Image _titleGlow;
        private RectTransform _accentRule;
        private float _accentRuleWidth;

        private RectTransform _playPanel, _weaponsPanel, _settingsPanel;
        private CanvasGroup _playCg, _weaponsCg, _settingsCg;
        private InputField _roomField;
        private Text _weaponInfo;
        private int _section = -1;
        private Coroutine _switchRoutine;

        // nav
        private const int NavCount = 4; // PLAY, ARSENAL, SETTINGS, QUIT
        private readonly string[] _navNames = { "PLAY", "ARSENAL", "SETTINGS", "QUIT" };
        private readonly RectTransform[] _navLabelRt = new RectTransform[NavCount];
        private readonly Text[] _navLabel = new Text[NavCount];
        private readonly float[] _navY = new float[NavCount];
        private readonly bool[] _navHover = new bool[NavCount];
        private RectTransform _navIndicator;

        private readonly List<Button> _weaponBtns = new List<Button>();

        private void Start()
        {
            _cam = cameraDirector != null && cameraDirector.cam != null ? cameraDirector.cam : Camera.main;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                    ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            _panel = PrimitiveSprites.RoundedRect();
            _soft = PrimitiveSprites.RoundedRectSoft();
            _glow = PrimitiveSprites.RadialGlow();
            _square = PrimitiveSprites.Square();
            _background = FindFirstObjectByType<BackgroundView>();
            _reducedMotion = PlayerPrefs.GetInt("bb_reducedmotion", 0) == 1;

            BuildDiorama();
            ApplyReducedMotion();
            BuildUI();
            StartCoroutine(Intro());
        }

        // ----------------------------------------------------------------- diorama

        private void BuildDiorama()
        {
            if (terrain == null) return;
            terrain.Build(unchecked((uint)System.Environment.TickCount) | 1u);

            if (playerTank != null)
            {
                playerTank.index = 0; playerTank.team = 0;
                playerTank.transform.position = new Vector3(terrain.Field.OriginX + terrain.Field.Width * 0.30f, 0f, 0f);
                playerTank.Settle(terrain);
            }
            if (enemyTank != null)
            {
                enemyTank.index = 1; enemyTank.team = 1;
                enemyTank.transform.position = new Vector3(terrain.Field.OriginX + terrain.Field.Width * 0.74f, 0f, 0f);
                enemyTank.Settle(terrain);
            }
            if (cameraDirector != null) cameraDirector.Frame(terrain.Field);
        }

        private void ApplyReducedMotion()
        {
            if (cameraDirector != null) cameraDirector.drift = !_reducedMotion;
            if (_background != null) _background.SetAnimated(!_reducedMotion);
        }

        // ----------------------------------------------------------------- update / ambient

        private void Update()
        {
            _time += Time.deltaTime;
            AnimateNav();
            AnimateChrome();

            if (_reducedMotion || terrain == null || terrain.Field == null) return;

            // Player tank turret tracks the cursor (unless a demo shot is mid-flight).
            if (playerTank != null && _cam != null && Pointer.current != null && !_demoBusy)
            {
                Vector2 sp = Pointer.current.position.ReadValue();
                Vector3 wp = _cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, -_cam.transform.position.z));
                Vector2 dir = (Vector2)wp - playerTank.Position;
                if (dir.sqrMagnitude > 0.5f)
                {
                    float ang = Mathf.Clamp(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 3f, 177f);
                    playerTank.angleDeg = Mathf.LerpAngle(playerTank.angleDeg, ang, Time.deltaTime * 8f);
                }
            }

            // Occasional background explosion.
            _ambientTimer -= Time.deltaTime;
            if (_ambientTimer <= 0f)
            {
                _ambientTimer = Random.Range(7f, 14f);
                float x = Random.Range(terrain.Field.OriginX + 2f, terrain.Field.MaxX - 2f);
                ExplosionView.Spawn(new Vector2(x, terrain.HeightAt(x)), Random.Range(1.6f, 2.6f), new Color(1f, 0.6f, 0.25f));
                if (AudioManager.Instance != null) AudioManager.Instance.PlayExplosion(1.6f);
            }
        }

        private void AnimateChrome()
        {
            // Title glow gently breathes.
            if (_titleGlow != null)
            {
                float pulse = _reducedMotion ? 0.22f : 0.18f + 0.10f * (0.5f + 0.5f * Mathf.Sin(_time * 1.6f));
                var c = _titleGlow.color; c.a = pulse; _titleGlow.color = c;
            }
        }

        private void AnimateNav()
        {
            float k = Time.deltaTime * 12f;
            for (int i = 0; i < NavCount; i++)
            {
                if (_navLabel[i] == null) continue;
                bool sel = i == _section && i < 3;
                bool hov = _navHover[i];
                Color tgt = sel ? Amber : hov ? AmberBright : (i == 3 ? new Color(0.74f, 0.5f, 0.42f) : TextCol);
                _navLabel[i].color = Color.Lerp(_navLabel[i].color, tgt, k);

                float baseX = 44f;
                float tx = (sel || hov) ? baseX + 16f : baseX;
                var p = _navLabelRt[i].anchoredPosition;
                p.x = Mathf.Lerp(p.x, tx, k);
                _navLabelRt[i].anchoredPosition = p;
            }

            if (_navIndicator != null)
            {
                int s = Mathf.Clamp(_section, 0, 2);
                float ty = _navY[s] - 18f;
                var p = _navIndicator.anchoredPosition;
                p.y = Mathf.Lerp(p.y, ty, k);
                _navIndicator.anchoredPosition = p;
                var img = _navIndicator.GetComponent<Image>();
                if (img != null) { var c = img.color; c.a = Mathf.Lerp(c.a, _section < 3 && _section >= 0 ? 1f : 0f, k); img.color = c; }
            }

            // Intro accent rule "draws in".
            if (_accentRule != null && _accentRuleWidth > 0f)
            {
                var sz = _accentRule.sizeDelta;
                float target = _reducedMotion ? _accentRuleWidth : Mathf.Min(_accentRuleWidth, _accentRuleWidth * Mathf.Clamp01((_time - 0.6f) / 0.7f));
                sz.x = Mathf.Lerp(sz.x, target, Time.deltaTime * 8f);
                _accentRule.sizeDelta = sz;
            }
        }

        // ----------------------------------------------------------------- UI build

        private void BuildUI()
        {
            var root = canvasRoot.transform;

            // Vignette and scrims for legibility.
            var vig = FullScreen(root, "Vignette");
            var vigImg = Img(vig, PrimitiveSprites.Vignette(), new Color(Ink.r, Ink.g, Ink.b, 1f), Image.Type.Simple);
            vigImg.raycastTarget = false;

            var leftScrim = Rect("LeftScrim", root, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(940, 0));
            leftScrim.offsetMin = new Vector2(0, 0); leftScrim.offsetMax = new Vector2(940, 0);
            var lsImg = Img(leftScrim, PrimitiveSprites.Gradient(new Color(Ink.r, Ink.g, Ink.b, 0.92f), new Color(Ink.r, Ink.g, Ink.b, 0f), true),
                Color.white, Image.Type.Simple);
            lsImg.raycastTarget = false;

            var botScrim = Rect("BottomScrim", root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 220));
            botScrim.offsetMin = new Vector2(0, 0); botScrim.offsetMax = new Vector2(0, 220);
            var bsImg = Img(botScrim, PrimitiveSprites.Gradient(new Color(Ink.r, Ink.g, Ink.b, 0.85f), new Color(Ink.r, Ink.g, Ink.b, 0f), false),
                Color.white, Image.Type.Simple);
            bsImg.raycastTarget = false;

            BuildTopBar(root);
            BuildTitle(root);
            BuildNav(root);
            BuildCard(root);
            BuildFooter(root);

            // Intro overlay (on top of everything).
            _intro = Img(FullScreen(root, "Intro"), null, Color.black, Image.Type.Simple);
            _intro.sprite = _square; _intro.color = Color.black;
            _intro.transform.SetAsLastSibling();

            ShowSection(0, instant: true);
        }

        private void BuildTopBar(Transform root)
        {
            var bar = Rect("TopBar", root, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 76));
            bar.offsetMin = new Vector2(0, bar.offsetMin.y); bar.offsetMax = new Vector2(0, bar.offsetMax.y);
            var g = Img(bar, PrimitiveSprites.Gradient(new Color(Ink.r, Ink.g, Ink.b, 0.0f), new Color(Ink.r, Ink.g, Ink.b, 0.7f), false), Color.white, Image.Type.Simple);
            g.raycastTarget = false;

            // Right-side build tag.
            var tagRt = Rect("BuildTag", bar, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-44, 0), new Vector2(360, 36));
            var dot = Rect("Dot", tagRt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(10, 10));
            Img(dot, PrimitiveSprites.Circle(), Amber, Image.Type.Simple).raycastTarget = false;
            var tt = TxtAt(tagRt, Spaced("ALPHA BUILD  " + version), 16, TextDim, TextAnchor.MiddleRight,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            tt.rectTransform.offsetMin = new Vector2(18, 0);
        }

        private void BuildTitle(Transform root)
        {
            var block = Rect("Title", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(118, -120), new Vector2(1000, 220));

            // Glow behind the wordmark.
            var glowRt = Rect("Glow", block, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(-120, 60), new Vector2(900, 320));
            _titleGlow = Img(glowRt, _glow, new Color(Amber.r, Amber.g, Amber.b, 0.2f), Image.Type.Simple);
            _titleGlow.raycastTarget = false;

            // Wordmark with weight (outline + drop shadow) and letter-spacing.
            var wm = TxtAt(block, Spaced("BOOMBURROW"), 84, TextCol, TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1000, 110), bold: true);
            AddShadow(wm, new Color(0, 0, 0, 0.85f), new Vector2(4, -5));
            AddOutline(wm, new Color(0, 0, 0, 0.6f), new Vector2(2, 2));

            // Animated amber rule.
            _accentRule = Rect("Rule", block, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -104), new Vector2(0, 4));
            _accentRuleWidth = 360f;
            Img(_accentRule, _square, Amber, Image.Type.Simple).raycastTarget = false;

            // Tagline.
            TxtAt(block, Spaced("REAL-TIME DESTRUCTIBLE ARTILLERY"), 19, TextDim, TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -120), new Vector2(1000, 30));
        }

        private void BuildNav(Transform root)
        {
            var nav = Rect("Nav", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(118, -40), new Vector2(560, 340));

            // Sliding indicator.
            _navIndicator = Rect("Indicator", nav, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -16), new Vector2(5, 34));
            Img(_navIndicator, _square, Amber, Image.Type.Simple).raycastTarget = false;
            var glowI = Rect("IndGlow", _navIndicator, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            Img(glowI, _glow, new Color(Amber.r, Amber.g, Amber.b, 0.35f), Image.Type.Simple).raycastTarget = false;
            glowI.SetAsFirstSibling();

            float y = -2f;
            for (int i = 0; i < NavCount; i++)
            {
                if (i == 3) y -= 26f; // gap before QUIT
                _navY[i] = y;
                int idx = i;

                var row = Rect("Nav_" + _navNames[i], nav, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(0, 60));
                row.offsetMin = new Vector2(0, row.offsetMin.y); row.offsetMax = new Vector2(0, row.offsetMax.y);
                var hit = Img(row, _square, new Color(1, 1, 1, 0.004f), Image.Type.Simple); // tiny alpha keeps the raycast target alive
                hit.raycastTarget = true;

                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                if (i < 3) btn.onClick.AddListener(() => ShowSection(idx));
                else btn.onClick.AddListener(Quit);

                var lblRt = Rect("L", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(480, 60));
                var lbl = Configure(lblRt, Spaced(_navNames[i]), 32, i == 3 ? new Color(0.74f, 0.5f, 0.42f) : TextCol, TextAnchor.MiddleLeft, true);
                AddShadow(lbl, new Color(0, 0, 0, 0.7f), new Vector2(2, -2));
                _navLabel[i] = lbl; _navLabelRt[i] = lblRt;

                AddHover(row.gameObject, i);
                y -= 74f;
            }
        }

        private void BuildCard(Transform root)
        {
            var card = Rect("Card", root, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-110, -6), new Vector2(640, 600));

            // Soft drop shadow.
            var sh = Rect("CardShadow", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(680, 632));
            Img(sh, _soft, new Color(0, 0, 0, 0.55f), Image.Type.Sliced).raycastTarget = false;

            // Glass body.
            Img(card, _panel, Glass, Image.Type.Sliced).raycastTarget = true;
            // Top edge accent.
            var edge = Rect("CardEdge", card, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(0, 3));
            edge.offsetMin = new Vector2(28, edge.offsetMin.y); edge.offsetMax = new Vector2(-28, edge.offsetMax.y);
            Img(edge, _square, new Color(Amber.r, Amber.g, Amber.b, 0.85f), Image.Type.Simple).raycastTarget = false;

            _playPanel = SectionPanel(card, "PlayPanel", out _playCg);
            BuildPlayPanel(_playPanel);
            _weaponsPanel = SectionPanel(card, "WeaponsPanel", out _weaponsCg);
            BuildWeaponsPanel(_weaponsPanel);
            _settingsPanel = SectionPanel(card, "SettingsPanel", out _settingsCg);
            BuildSettingsPanel(_settingsPanel);
        }

        private RectTransform SectionPanel(RectTransform card, string name, out CanvasGroup cg)
        {
            var p = Rect(name, card, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            p.offsetMin = Vector2.zero; p.offsetMax = Vector2.zero;
            cg = p.gameObject.AddComponent<CanvasGroup>();
            return p;
        }

        private void BuildFooter(Transform root)
        {
            var hint = Rect("Hints", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1300, 28));
            TxtAt(hint, "POINT TO AIM   ·   CLICK A WEAPON TO TEST-FIRE   ·   LOCAL = HOTSEAT   ·   ONLINE = ROOM CODE",
                15, TextDim, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var ver = Rect("VerTag", root, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(124, 40), new Vector2(420, 24));
            TxtAt(ver, "BOOMBURROW  ·  " + version + "  ·  © 2026", 14, new Color(0.5f, 0.55f, 0.62f), TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        // ----------------------------------------------------------------- sections

        private void BuildPlayPanel(RectTransform p)
        {
            Header(p, "PLAY", "Choose how you want to drop in");

            CardButton(p, "LOCAL MATCH", "Two players, one screen — alternating turns", -132f, true,
                () => SceneManager.LoadScene(localScene));

            Divider(p, -224f);
            Label(p, Spaced("ONLINE"), -244f, 20, Amber, true);
            Label(p, "Open the same room name as a friend to meet on the battlefield.", -278f, 15, TextDim);

            _roomField = MakeInput(p, "room name  (e.g. burrow-42)", -322f);
            CardButton(p, "PLAY ONLINE", "Photon Fusion · shared session", -394f, false, () =>
            {
                NetworkLauncher.PendingSession = string.IsNullOrWhiteSpace(_roomField.text) ? "boomburrow" : _roomField.text.Trim();
                SceneManager.LoadScene(onlineScene);
            });
        }

        private void BuildWeaponsPanel(RectTransform p)
        {
            Header(p, "ARSENAL", "Click any shell to test-fire it live");
            float y = -118f;
            _weaponBtns.Clear();
            for (int i = 0; i < weapons.Count; i++)
            {
                int idx = i;
                var w = weapons[i];
                var rt = Rect("W_" + i, p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(0, 44));
                rt.offsetMin = new Vector2(24, rt.offsetMin.y); rt.offsetMax = new Vector2(-24, rt.offsetMax.y);
                var img = Img(rt, _panel, GlassLight, Image.Type.Sliced); img.raycastTarget = true;
                var b = rt.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                var cb = b.colors; cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f); cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f); cb.fadeDuration = 0.07f; b.colors = cb;
                b.onClick.AddListener(() => { if (AudioManager.Instance != null) AudioManager.Instance.PlayClick(); SelectWeapon(idx); });
                _weaponBtns.Add(b);

                // colour swatch
                var sw = Rect("Sw", rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(16, 16));
                Img(sw, PrimitiveSprites.Circle(), w != null ? w.projectileColor : Color.white, Image.Type.Simple).raycastTarget = false;

                TxtAt(rt, w != null ? w.displayName : "—", 19, TextCol, TextAnchor.MiddleLeft,
                    new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(300, 44));
                TxtAt(rt, w != null ? ("DMG " + w.damage.ToString("0")) : "", 14, TextDim, TextAnchor.MiddleRight,
                    new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(120, 44));
                y -= 50f;
            }
            _weaponInfo = Label(p, "Select a weapon to read its stats and watch it carve the terrain.", y - 8f, 15, TextDim);
            _weaponInfo.alignment = TextAnchor.UpperLeft;
        }

        private void BuildSettingsPanel(RectTransform p)
        {
            Header(p, "SETTINGS", "Audio & accessibility");
            var a = AudioManager.Instance;
            VolumeRow(p, "MASTER", -132f, () => a != null ? a.masterVolume : 0.85f, v => { if (a != null) { a.masterVolume = v; a.ApplyMix(); } });
            VolumeRow(p, "MUSIC", -186f, () => a != null ? a.musicVolume : 0.45f, v => { if (a != null) { a.musicVolume = v; a.ApplyMix(); } });
            VolumeRow(p, "SFX", -240f, () => a != null ? a.sfxVolume : 0.9f, v => { if (a != null) { a.sfxVolume = v; a.ApplyMix(); } });

            Divider(p, -300f);
            var motion = CardButton(p, _reducedMotion ? "REDUCED MOTION:  ON" : "REDUCED MOTION:  OFF",
                "Calms camera drift, parallax and intro effects", -320f, false, null);
            motion.onClick.AddListener(() =>
            {
                _reducedMotion = !_reducedMotion;
                PlayerPrefs.SetInt("bb_reducedmotion", _reducedMotion ? 1 : 0);
                ApplyReducedMotion();
                var t = motion.GetComponentInChildren<Text>();
                if (t != null) t.text = _reducedMotion ? "REDUCED MOTION:  ON" : "REDUCED MOTION:  OFF";
            });
        }

        // ----------------------------------------------------------------- section switching

        private void ShowSection(int i, bool instant = false)
        {
            if (i == _section) return;
            if (!instant && AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            _section = i;

            if (_switchRoutine != null) StopCoroutine(_switchRoutine);
            var target = i == 0 ? (_playPanel, _playCg) : i == 1 ? (_weaponsPanel, _weaponsCg) : (_settingsPanel, _settingsCg);

            if (instant || _reducedMotion)
            {
                Snap(_playPanel, _playCg, i == 0);
                Snap(_weaponsPanel, _weaponsCg, i == 1);
                Snap(_settingsPanel, _settingsCg, i == 2);
                return;
            }
            _switchRoutine = StartCoroutine(SwitchTo(target.Item1, target.Item2));
        }

        private void Snap(RectTransform rt, CanvasGroup cg, bool on)
        {
            rt.gameObject.SetActive(on);
            cg.alpha = on ? 1f : 0f;
            rt.anchoredPosition = Vector2.zero;
        }

        private IEnumerator SwitchTo(RectTransform panel, CanvasGroup cg)
        {
            // Fade/slide out whoever is visible.
            foreach (var pair in new[] { (_playPanel, _playCg), (_weaponsPanel, _weaponsCg), (_settingsPanel, _settingsCg) })
            {
                if (pair.Item1 == panel || !pair.Item1.gameObject.activeSelf) continue;
                StartCoroutine(FadeOut(pair.Item1, pair.Item2));
            }

            panel.gameObject.SetActive(true);
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            float t = 0f;
            const float dur = 0.22f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                cg.alpha = u;
                panel.anchoredPosition = new Vector2(Mathf.Lerp(34f, 0f, EaseOut(u)), 0f);
                yield return null;
            }
            cg.alpha = 1f; cg.blocksRaycasts = true;
            panel.anchoredPosition = Vector2.zero;
        }

        private IEnumerator FadeOut(RectTransform panel, CanvasGroup cg)
        {
            cg.blocksRaycasts = false;
            float t = 0f; const float dur = 0.14f;
            float a0 = cg.alpha;
            while (t < dur)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(a0, 0f, t / dur);
                yield return null;
            }
            cg.alpha = 0f;
            panel.gameObject.SetActive(false);
        }

        private static float EaseOut(float u) => 1f - (1f - u) * (1f - u);

        // ----------------------------------------------------------------- weapon demo

        private void SelectWeapon(int i)
        {
            var w = weapons[Mathf.Clamp(i, 0, weapons.Count - 1)];
            if (_weaponInfo != null && w != null)
                _weaponInfo.text = $"{w.displayName.ToUpper()}\nDamage {w.damage:0}   Blast {w.blastRadius:0.0}\nTerrain {w.terrainRadius:0.0} ({w.terrainOp})";
            for (int s = 0; s < _weaponBtns.Count; s++)
            {
                bool active = s == i;
                if (_weaponBtns[s].targetGraphic is Image img) img.color = active ? GlassActive : GlassLight;
                var txt = _weaponBtns[s].GetComponentInChildren<Text>();
                if (txt != null) txt.color = active ? Amber : TextCol;
            }
            FireDemo(i);
        }

        private void FireDemo(int weaponIndex)
        {
            if (_demoBusy || terrain == null || playerTank == null) return;
            StartCoroutine(DemoRoutine(weaponIndex));
        }

        private IEnumerator DemoRoutine(int wi)
        {
            _demoBusy = true;
            var weapon = weapons.Count > 0 ? weapons[Mathf.Clamp(wi, 0, weapons.Count - 1)] : null;
            playerTank.weaponIndex = wi;
            playerTank.PlayFireRecoil();

            float ra = playerTank.angleDeg * Mathf.Deg2Rad;
            Vector2 mdir = new Vector2(Mathf.Cos(ra), Mathf.Sin(ra));
            Vector2 muzzle = playerTank.Position + mdir * (playerTank.radius + 0.5f) + Vector2.up * 0.25f;
            MuzzleFlash.Spawn(muzzle, mdir, weapon != null ? weapon.projectileColor : new Color(1f, 0.85f, 0.4f));
            if (AudioManager.Instance != null) AudioManager.Instance.PlayFire();

            var ctx = BuildDemoContext();
            var result = MatchResolver.Resolve(new ShotRequest(0, playerTank.angleDeg, 62f, wi), ctx);

            if (projectilePrefab != null && result.Path != null && result.Path.Count > 0)
            {
                var proj = Instantiate(projectilePrefab);
                yield return proj.PlayRoutine(result.Path, 18f, weapon);
            }

            if (result.TerrainHit || result.DirectHitUnit >= 0)
            {
                float vis = weapon != null ? Mathf.Max(weapon.blastRadius, weapon.terrainRadius) : 1.5f;
                ExplosionView.Spawn(result.ImpactPoint, vis, weapon != null ? weapon.explosionColor : new Color(1f, 0.6f, 0.2f));
                if (AudioManager.Instance != null) AudioManager.Instance.PlayExplosion(vis);
                if (cameraDirector != null) { cameraDirector.Shake(Mathf.Clamp(vis * 0.14f, 0.1f, 0.5f)); cameraDirector.ZoomPunch(vis * 0.08f); }
            }
            if (result.HasCarve) terrain.ApplyCarve(result.Carve);

            playerTank.Settle(terrain);
            if (enemyTank != null) enemyTank.Settle(terrain);
            _demoBusy = false;
        }

        private MatchSimContext BuildDemoContext()
        {
            var ctx = new MatchSimContext { Field = terrain.Field, WindX = Random.Range(-3f, 3f), Weapons = weapons };
            ctx.Units.Add(playerTank.Snapshot());
            if (enemyTank != null) ctx.Units.Add(enemyTank.Snapshot());
            return ctx;
        }

        // ----------------------------------------------------------------- intro

        private IEnumerator Intro()
        {
            if (_reducedMotion) { _intro.gameObject.SetActive(false); yield break; }

            _intro.color = Color.black;
            yield return new WaitForSeconds(0.45f);

            if (terrain != null && terrain.Field != null)
            {
                float ex = terrain.Field.OriginX + terrain.Field.Width * 0.7f;
                ExplosionView.Spawn(new Vector2(ex, terrain.HeightAt(ex)), 2.6f, new Color(1f, 0.6f, 0.2f));
                if (AudioManager.Instance != null) AudioManager.Instance.PlayExplosion(2.6f);
                if (cameraDirector != null) cameraDirector.Shake(0.4f);
            }

            float t = 0f;
            while (t < 1.5f)
            {
                t += Time.deltaTime;
                _intro.color = new Color(0f, 0f, 0f, Mathf.Lerp(1f, 0f, t / 1.5f));
                yield return null;
            }
            _intro.gameObject.SetActive(false);
        }

        private void Quit()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ----------------------------------------------------------------- UI primitives

        private RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private RectTransform FullScreen(Transform parent, string name)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        private Image Img(RectTransform rt, Sprite sprite, Color color, Image.Type type)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.type = type; img.color = color;
            return img;
        }

        private Text Configure(RectTransform rt, string text, int size, Color color, TextAnchor anchor, bool bold)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = _font; t.text = text; t.fontSize = size; t.color = color; t.alignment = anchor;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private Text TxtAt(RectTransform parent, string text, int size, Color color, TextAnchor anchor,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 sizeRt, bool bold = false)
        {
            var rt = Rect("Text", parent, aMin, aMax, pivot, pos, sizeRt);
            if (aMin == Vector2.zero && aMax == Vector2.one) { rt.offsetMin = new Vector2(8, 4); rt.offsetMax = new Vector2(-8, -4); }
            return Configure(rt, text, size, color, anchor, bold);
        }

        private void AddShadow(Graphic g, Color c, Vector2 dist)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = c; s.effectDistance = dist;
        }

        private void AddOutline(Graphic g, Color c, Vector2 dist)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = c; o.effectDistance = dist;
        }

        private void Header(RectTransform p, string text, string sub)
        {
            var rt = Rect("Header", p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(0, 44));
            rt.offsetMin = new Vector2(26, rt.offsetMin.y); rt.offsetMax = new Vector2(-26, rt.offsetMax.y);
            var h = Configure(rt, Spaced(text), 30, Amber, TextAnchor.MiddleLeft, true);
            AddShadow(h, new Color(0, 0, 0, 0.7f), new Vector2(2, -2));

            var sr = Rect("Sub", p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -68), new Vector2(0, 24));
            sr.offsetMin = new Vector2(28, sr.offsetMin.y); sr.offsetMax = new Vector2(-26, sr.offsetMax.y);
            Configure(sr, sub, 15, TextDim, TextAnchor.MiddleLeft, false);

            var rule = Rect("HRule", p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -94), new Vector2(0, 2));
            rule.offsetMin = new Vector2(28, rule.offsetMin.y); rule.offsetMax = new Vector2(-28, rule.offsetMax.y);
            Img(rule, _square, new Color(1, 1, 1, 0.08f), Image.Type.Simple).raycastTarget = false;
        }

        private void Divider(RectTransform p, float y)
        {
            var rule = Rect("Div", p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(0, 1));
            rule.offsetMin = new Vector2(28, rule.offsetMin.y); rule.offsetMax = new Vector2(-28, rule.offsetMax.y);
            Img(rule, _square, new Color(1, 1, 1, 0.06f), Image.Type.Simple).raycastTarget = false;
        }

        private Text Label(RectTransform p, string text, float y, int size, Color color, bool bold = false)
        {
            var rt = Rect("Label", p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(0, 60));
            rt.offsetMin = new Vector2(28, rt.offsetMin.y); rt.offsetMax = new Vector2(-28, rt.offsetMax.y);
            return Configure(rt, text, size, color, TextAnchor.UpperLeft, bold);
        }

        /// <summary>Create a large card-style action button.</summary>
        private Button CardButton(RectTransform parent, string title, string sub, float y, bool primary, System.Action onClick)
        {
            float h = string.IsNullOrEmpty(sub) ? 56f : 70f;
            var rt = Rect(title, parent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(0, h));
            rt.offsetMin = new Vector2(26, rt.offsetMin.y); rt.offsetMax = new Vector2(-26, rt.offsetMax.y);

            var img = Img(rt, _panel, primary ? new Color(0.32f, 0.20f, 0.06f, 0.96f) : GlassLight, Image.Type.Sliced);
            img.raycastTarget = true;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors; cb.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f); cb.fadeDuration = 0.07f; btn.colors = cb;

            // amber left accent
            var acc = Rect("Acc", rt, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(4, 0));
            acc.offsetMin = new Vector2(0, 8); acc.offsetMax = new Vector2(4, -8);
            Img(acc, _square, primary ? Amber : new Color(Amber.r, Amber.g, Amber.b, 0.5f), Image.Type.Simple).raycastTarget = false;

            if (string.IsNullOrEmpty(sub))
            {
                var t = TxtAt(rt, title, 22, primary ? Amber : TextCol, TextAnchor.MiddleLeft,
                    new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
                t.rectTransform.offsetMin = new Vector2(22, 4); t.rectTransform.offsetMax = new Vector2(-16, -4);
            }
            else
            {
                TxtAt(rt, title, 22, primary ? AmberBright : TextCol, TextAnchor.LowerLeft,
                    new Vector2(0, 0.5f), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(0, 0), true);
                TxtAt(rt, sub, 14, TextDim, TextAnchor.UpperLeft,
                    new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(22, -2), new Vector2(0, 0));
            }

            if (onClick != null)
            {
                var captured = onClick;
                btn.onClick.AddListener(() => { if (AudioManager.Instance != null) AudioManager.Instance.PlayClick(); captured(); });
            }
            else
            {
                btn.onClick.AddListener(() => { if (AudioManager.Instance != null) AudioManager.Instance.PlayClick(); });
            }
            return btn;
        }

        private InputField MakeInput(RectTransform parent, string placeholder, float y)
        {
            var rt = Rect("Input", parent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(0, 46));
            rt.offsetMin = new Vector2(28, rt.offsetMin.y); rt.offsetMax = new Vector2(-28, rt.offsetMax.y);
            var img = Img(rt, _panel, new Color(0f, 0f, 0f, 0.5f), Image.Type.Sliced);
            var input = rt.gameObject.AddComponent<InputField>();

            var txtRt = Rect("Text", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            txtRt.offsetMin = new Vector2(14, 2); txtRt.offsetMax = new Vector2(-14, -2);
            var txt = txtRt.gameObject.AddComponent<Text>();
            txt.font = _font; txt.fontSize = 20; txt.color = TextCol; txt.alignment = TextAnchor.MiddleLeft; txt.supportRichText = false;

            var phRt = Rect("Placeholder", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            phRt.offsetMin = new Vector2(14, 2); phRt.offsetMax = new Vector2(-14, -2);
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = _font; ph.fontSize = 19; ph.color = TextDim; ph.alignment = TextAnchor.MiddleLeft;
            ph.fontStyle = FontStyle.Italic; ph.text = placeholder;

            input.textComponent = txt; input.placeholder = ph; input.targetGraphic = img; input.text = "";
            return input;
        }

        private void VolumeRow(RectTransform p, string label, float y, System.Func<float> getter, System.Action<float> setter)
        {
            var row = Rect(label + "Row", p, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(0, 40));
            row.offsetMin = new Vector2(28, row.offsetMin.y); row.offsetMax = new Vector2(-28, row.offsetMax.y);

            var lblRt = Rect("Lbl", row, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(110, 0));
            Configure(lblRt, Spaced(label), 16, TextCol, TextAnchor.MiddleLeft, false);

            var track = Rect("Track", row, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(120, 0), new Vector2(-240, 12));
            Img(track, _square, new Color(0, 0, 0, 0.55f), Image.Type.Simple).raycastTarget = false;
            float v0 = Mathf.Clamp01(getter());
            var fill = Rect("Fill", track, new Vector2(0, 0), new Vector2(v0, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
            Img(fill, _square, Amber, Image.Type.Simple).raycastTarget = false;

            void Adjust(float d)
            {
                float v = Mathf.Clamp01(getter() + d);
                setter(v);
                fill.anchorMax = new Vector2(v, 1);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            }
            MakeSmallButton(row, "–", new Vector2(-58, 0), () => Adjust(-0.1f));
            MakeSmallButton(row, "+", new Vector2(0, 0), () => Adjust(0.1f));
        }

        private void MakeSmallButton(RectTransform parent, string label, Vector2 pos, System.Action onClick)
        {
            var rt = Rect("Btn" + label, parent, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), pos, new Vector2(50, 32));
            var img = Img(rt, _panel, GlassLight, Image.Type.Sliced);
            var btn = rt.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
            var cb = btn.colors; cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f); btn.colors = cb;
            btn.onClick.AddListener(() => onClick());
            TxtAt(rt, label, 24, TextCol, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
        }

        private void AddHover(GameObject go, int navIndex)
        {
            var trigger = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => _navHover[navIndex] = true);
            trigger.triggers.Add(enter);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => _navHover[navIndex] = false);
            trigger.triggers.Add(exit);
        }

        private static string Spaced(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new System.Text.StringBuilder(s.Length * 2);
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append(s[i]);
                if (i < s.Length - 1) sb.Append(' ');
            }
            return sb.ToString();
        }
    }
}
