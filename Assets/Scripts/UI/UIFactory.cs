using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SandFlow.Audio;
using SandFlow.Rendering;

namespace SandFlow.UI
{
    public static class UIStyle
    {
        public static readonly Color Ink = new Color(0.24f, 0.22f, 0.36f);
        public static readonly Color Panel = new Color(1f, 0.99f, 0.97f);
        public static readonly Color Green = new Color(0.40f, 0.82f, 0.45f);
        public static readonly Color Blue = new Color(0.36f, 0.66f, 1f);
        public static readonly Color Orange = new Color(1f, 0.68f, 0.30f);
        public static readonly Color Pink = new Color(1f, 0.52f, 0.66f);
        public static readonly Color Purple = new Color(0.62f, 0.52f, 1f);
        public static readonly Color Red = new Color(1f, 0.38f, 0.38f);
        public static readonly Color Gray = new Color(0.72f, 0.72f, 0.80f);
        public static readonly Color Gold = new Color(1f, 0.80f, 0.20f);
        public static readonly Color Dark = new Color(0.16f, 0.14f, 0.26f, 0.55f);

        static Font font;
        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Color Darker(Color c, float k = 0.72f) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }
    }

    public class UIButton
    {
        public RectTransform root;
        public Image face, shadow;
        public Text label;
        public Image icon;
        public Button button;

        public void SetColor(Color c)
        {
            face.color = c;
            shadow.color = UIStyle.Darker(c, 0.68f);
        }
    }

    /// <summary>Squash + push-down feedback on press.</summary>
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 baseScale = Vector3.one;
        bool pressed;
        float k;

        void Awake() { baseScale = transform.localScale; }

        public void OnPointerDown(PointerEventData e) { pressed = true; }
        public void OnPointerUp(PointerEventData e) { pressed = false; }
        public void OnPointerExit(PointerEventData e) { pressed = false; }

        void Update()
        {
            k = Mathf.MoveTowards(k, pressed ? 1f : 0f, Time.unscaledDeltaTime * 12f);
            transform.localScale = baseScale * (1f - 0.06f * k);
            RectTransform rt = (RectTransform)transform;
            rt.anchoredPosition = new Vector2(0f, -8f * k);
        }
    }

    public static class UIFactory
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool raycast = false, float ppuMul = 1f)
        {
            RectTransform rt = Rect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border.sqrMagnitude > 0f)
            {
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = ppuMul;
            }
            else img.preserveAspect = true;
            return img;
        }

        public static Text Text(Transform parent, string value, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool shadow = false)
        {
            RectTransform rt = Rect("Text", parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = UIStyle.Font;
            t.text = value;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            if (shadow)
            {
                Shadow s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.28f);
                s.effectDistance = new Vector2(0f, -4f);
            }
            return t;
        }

        /// <summary>Rounded (or round) button with drop shadow, glossy top and press animation.</summary>
        public static UIButton Button(Transform parent, string name, Vector2 size, Color color, string label, int fontSize, Sprite icon, Action onClick, bool round = false)
        {
            UIButton b = new UIButton();
            b.root = Rect(name, parent);
            b.root.sizeDelta = size;
            Sprite shape = round ? ProcTex.CircleSprite : ProcTex.Rounded;
            float mul = round ? 1f : Mathf.Max(1f, 100f / Mathf.Max(1f, size.y * 0.5f));
            b.shadow = Image(b.root, "Shadow", shape, UIStyle.Darker(color, 0.68f), false, mul);
            Stretch(b.shadow.rectTransform, 0f, -10f, 0f, 10f);
            if (round) b.shadow.preserveAspect = false;

            RectTransform faceHolder = Rect("FaceHolder", b.root);
            Stretch(faceHolder);
            b.face = Image(faceHolder, "Face", shape, color, true, mul);
            Stretch(b.face.rectTransform);
            if (round) b.face.preserveAspect = false;
            Image gloss = Image(b.face.transform, "Gloss", shape, new Color(1f, 1f, 1f, 0.2f), false, mul * 1.6f);
            gloss.rectTransform.anchorMin = new Vector2(0.08f, 0.52f);
            gloss.rectTransform.anchorMax = new Vector2(0.92f, 0.93f);
            gloss.rectTransform.offsetMin = Vector2.zero;
            gloss.rectTransform.offsetMax = Vector2.zero;
            if (round) gloss.preserveAspect = false;

            b.button = b.face.gameObject.AddComponent<Button>();
            b.button.targetGraphic = b.face;
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            b.button.navigation = nav;
            ColorBlock cb = b.button.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.8f);
            cb.fadeDuration = 0.08f;
            b.button.colors = cb;
            b.face.gameObject.AddComponent<PressScale>();

            if (icon != null)
            {
                b.icon = Image(b.face.transform, "Icon", icon, Color.white);
                float s = Mathf.Min(size.x, size.y) * (string.IsNullOrEmpty(label) ? 0.56f : 0.5f);
                if (string.IsNullOrEmpty(label)) Place(b.icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(s, s));
                else Place(b.icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(size.y * 0.5f + 6f, 2f), new Vector2(s, s));
                Shadow sh = b.icon.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.2f);
                sh.effectDistance = new Vector2(0f, -3f);
            }
            if (!string.IsNullOrEmpty(label))
            {
                b.label = Text(b.face.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter, true);
                Stretch(b.label.rectTransform, icon != null ? size.y * 0.75f : 10f, 0f, 10f, 4f);
            }
            b.button.onClick.AddListener(() =>
            {
                AudioManager.Click();
                if (onClick != null) onClick();
            });
            return b;
        }

        public static CanvasGroup Group(GameObject go)
        {
            CanvasGroup g = go.GetComponent<CanvasGroup>();
            if (g == null) g = go.AddComponent<CanvasGroup>();
            return g;
        }

        /// <summary>White rounded card with soft drop shadow.</summary>
        public static Image Card(Transform parent, string name, Vector2 size, Color color)
        {
            RectTransform root = Rect(name, parent);
            root.sizeDelta = size;
            Image sh = Image(root, "Shadow", ProcTex.Rounded, new Color(0.1f, 0.05f, 0.2f, 0.22f), false, 0.8f);
            Stretch(sh.rectTransform, -6f, -22f, -6f, 8f);
            Image face = Image(root, "Face", ProcTex.Rounded, color, true, 0.8f);
            Stretch(face.rectTransform);
            return face;
        }
    }
}
