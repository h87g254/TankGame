using UnityEngine;
using UnityEngine.UI;

namespace Boomburrow
{
    /// <summary>Shared UI colors and small uGUI builder helpers.</summary>
    public static class UiKit
    {
        public static readonly Color Amber = new Color(1f, 0.62f, 0.2f);
        public static readonly Color Glass = new Color(0.06f, 0.07f, 0.10f, 0.86f);
        public static readonly Color GlassLight = new Color(0.14f, 0.16f, 0.20f, 0.92f);
        public static readonly Color TextCol = new Color(0.93f, 0.94f, 0.96f);
        public static readonly Color TextDim = new Color(0.70f, 0.74f, 0.80f);
        public static readonly Color Good = new Color(0.42f, 0.82f, 0.42f);
        public static readonly Color Warn = new Color(0.95f, 0.74f, 0.30f);
        public static readonly Color Bad = new Color(0.90f, 0.35f, 0.30f);
        public static readonly Color Track = new Color(0f, 0f, 0f, 0.55f);

        private static Font _font;
        public static Font Font
        {
            get
            {
                if (_font == null)
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                            ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
                return _font;
            }
        }

        public static Sprite RoundedSprite => PrimitiveSprites.RoundedRect();

        public static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax,
            Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(RectTransform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = RoundedSprite; img.type = Image.Type.Sliced; img.color = color;
            return img;
        }

        /// <summary>Text that fills its parent rect (with small padding).</summary>
        public static Text Lbl(RectTransform parent, string text, int size, Color color, TextAnchor anchor, bool bold = false)
        {
            var rt = Rect("Text", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(10, 4); rt.offsetMax = new Vector2(-10, -4);
            return Configure(rt, text, size, color, anchor, bold);
        }

        /// <summary>Standalone positioned text.</summary>
        public static Text LblAt(Transform parent, string text, int size, Color color, TextAnchor anchor,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 sizeRt, bool bold = false)
        {
            var rt = Rect("Text", parent, aMin, aMax, pivot, pos, sizeRt);
            return Configure(rt, text, size, color, anchor, bold);
        }

        private static Text Configure(RectTransform rt, string text, int size, Color color, TextAnchor anchor, bool bold)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = text; t.fontSize = size; t.color = color; t.alignment = anchor;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>Create a track and fill bar.</summary>
        public static Image Bar(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color fillColor)
        {
            var track = Rect("Bar", parent, aMin, aMax, pivot, pos, size);
            Panel(track, Track);
            var fillRt = Rect("Fill", track, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
            return Panel(fillRt, fillColor);
        }

        public static InputField Input(Transform parent, string placeholder, Vector2 aMin, Vector2 aMax,
            Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = Rect("Input", parent, aMin, aMax, pivot, pos, size);
            var img = Panel(rt, new Color(0f, 0f, 0f, 0.5f));
            var input = rt.gameObject.AddComponent<InputField>();

            var txtRt = Rect("Text", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            txtRt.offsetMin = new Vector2(12, 2); txtRt.offsetMax = new Vector2(-12, -2);
            var txt = txtRt.gameObject.AddComponent<Text>();
            txt.font = Font; txt.fontSize = 20; txt.color = TextCol; txt.alignment = TextAnchor.MiddleLeft; txt.supportRichText = false;

            var phRt = Rect("Placeholder", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            phRt.offsetMin = new Vector2(12, 2); phRt.offsetMax = new Vector2(-12, -2);
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = Font; ph.fontSize = 20; ph.color = TextDim; ph.alignment = TextAnchor.MiddleLeft;
            ph.fontStyle = FontStyle.Italic; ph.text = placeholder;

            input.textComponent = txt; input.placeholder = ph; input.targetGraphic = img; input.text = "";
            return input;
        }

        public static Button Btn(Transform parent, string label, Vector2 aMin, Vector2 aMax, Vector2 pivot,
            Vector2 pos, Vector2 size, Color bg, System.Action onClick, bool amberText = false)
        {
            var rt = Rect(label, parent, aMin, aMax, pivot, pos, size);
            var img = Panel(rt, bg);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            Lbl(rt, label, 22, amberText ? Amber : TextCol, TextAnchor.MiddleCenter, amberText);
            if (onClick != null)
            {
                var captured = onClick;
                btn.onClick.AddListener(() => { if (AudioManager.Instance != null) AudioManager.Instance.PlayClick(); captured(); });
            }
            return btn;
        }
    }
}
