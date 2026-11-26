using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SandFlow.Core;
using SandFlow.Rendering;

namespace SandFlow.UI
{
    /// <summary>Builds the whole uGUI hierarchy in code. Screens are rebuilt on every show; popups are modal.</summary>
    public partial class UIManager : MonoBehaviour
    {
        enum ScreenKind { None, Menu, LevelSelect, Hud, Shop }

        public static UIManager I { get; private set; }
        static readonly List<RaycastResult> raycastHits = new List<RaycastResult>();

        GameManager gm;
        Canvas canvas;
        CanvasScaler scaler;
        public RectTransform Frame { get; private set; }
        RectTransform screenLayer, popupLayer, fxLayer;
        RectTransform currentScreen;
        RectTransform popupRoot;
        ScreenKind screenKind;
        Vector2Int lastScreen;
        Rect lastSafe;

        readonly List<Text> coinLabels = new List<Text>();
        readonly List<RectTransform> coinPills = new List<RectTransform>();
        int shownCoins;

        public bool PopupOpen { get { return popupRoot != null; } }
        public bool BlocksWorldInput { get { return popupRoot != null || screenKind != ScreenKind.Hud; } }
        public RectTransform FxLayer { get { return fxLayer; } }

        public void Init(GameManager g)
        {
            I = this;
            gm = g;
            EnsureEventSystem();

            GameObject cgo = new GameObject("Canvas", typeof(RectTransform));
            cgo.layer = 5;
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            canvas.pixelPerfect = false;
            scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            cgo.AddComponent<GraphicRaycaster>();

            Frame = UIFactory.Rect("Frame", cgo.transform);
            UIFactory.Stretch(Frame);
            screenLayer = UIFactory.Stretch(UIFactory.Rect("Screens", Frame));
            popupLayer = UIFactory.Stretch(UIFactory.Rect("Popups", Frame));
            fxLayer = UIFactory.Stretch(UIFactory.Rect("Fx", Frame));
            UpdateFrame(true);

            shownCoins = SaveSystem.Data.coins;
            SaveSystem.Changed += OnSaveChanged;
        }

        void OnDestroy()
        {
            SaveSystem.Changed -= OnSaveChanged;
        }

        void OnSaveChanged()
        {
            shownCoins = SaveSystem.Data.coins;
            RefreshCoins();
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            UnityEngine.InputSystem.UI.InputSystemUIInputModule module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        /// <summary>True when a UI element that accepts raycasts is under the given screen position.</summary>
        public static bool IsPointerOverUI(Vector2 screenPos)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            PointerEventData ped = new PointerEventData(es);
            ped.position = screenPos;
            raycastHits.Clear();
            es.RaycastAll(ped, raycastHits);
            return raycastHits.Count > 0;
        }

        void UpdateFrame(bool force)
        {
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            Rect safe = Screen.safeArea;
            if (!force && size == lastScreen && safe == lastSafe) return;
            lastScreen = size;
            lastSafe = safe;
            float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
            float aspect = sw / sh;
            const float refAspect = 1080f / 1920f;
            scaler.matchWidthOrHeight = aspect < refAspect - 0.002f ? 0f : (aspect > refAspect + 0.002f ? 1f : 0.5f);
            Rect pr = CameraFit.PortraitPixelRect();
            float xMin = Mathf.Max(pr.xMin, safe.xMin), yMin = Mathf.Max(pr.yMin, safe.yMin);
            float xMax = Mathf.Min(pr.xMax, safe.xMax), yMax = Mathf.Min(pr.yMax, safe.yMax);
            if (xMax <= xMin || yMax <= yMin) { xMin = pr.xMin; yMin = pr.yMin; xMax = pr.xMax; yMax = pr.yMax; }
            Frame.anchorMin = new Vector2(xMin / sw, yMin / sh);
            Frame.anchorMax = new Vector2(xMax / sw, yMax / sh);
            Frame.offsetMin = Vector2.zero;
            Frame.offsetMax = Vector2.zero;
        }

        void Update()
        {
            UpdateFrame(false);
            switch (screenKind)
            {
                case ScreenKind.Menu: UpdateMenu(); break;
                case ScreenKind.Hud: UpdateHud(); break;
            }
            if (GameInput.BackPressed) OnBack();
        }

        void OnBack()
        {
            if (popupRoot != null)
            {
                if (screenKind == ScreenKind.Hud && gm.Paused) ClosePopup(() => gm.SetPaused(false));
                else if (screenKind != ScreenKind.Hud) ClosePopup(null); // e.g. settings on the menu
                return;
            }
            switch (screenKind)
            {
                case ScreenKind.Hud: OpenPause(); break;
                case ScreenKind.LevelSelect:
                case ScreenKind.Shop: ShowMenu(); break;
            }
        }

        // ---------------- screens ----------------
        RectTransform BeginScreen(ScreenKind kind)
        {
            ClosePopupImmediate();
            if (currentScreen != null) Destroy(currentScreen.gameObject);
            coinLabels.Clear();
            coinPills.Clear();
            screenKind = kind;
            currentScreen = UIFactory.Stretch(UIFactory.Rect(kind + "Screen", screenLayer));
            CanvasGroup g = UIFactory.Group(currentScreen.gameObject);
            g.alpha = 0f;
            RectTransform s = currentScreen;
            Tween.Run(0.28f, t =>
            {
                g.alpha = t;
                float k = Mathf.Lerp(0.97f, 1f, Tween.OutCubic(t));
                s.localScale = new Vector3(k, k, 1f);
            }, null, 0f, s);
            return currentScreen;
        }

        // ---------------- popups ----------------
        RectTransform OpenPopup(string name, Vector2 size, Color color)
        {
            ClosePopupImmediate();
            popupRoot = UIFactory.Stretch(UIFactory.Rect(name, popupLayer));
            Image dim = UIFactory.Image(popupRoot, "Dim", null, new Color(0.08f, 0.05f, 0.16f, 0f), true);
            UIFactory.Stretch(dim.rectTransform, -3000f, -3000f, -3000f, -3000f);
            Image face = UIFactory.Card(popupRoot, "Panel", size, color);
            RectTransform panel = (RectTransform)face.transform.parent;
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), size);
            panel.localScale = Vector3.one * 0.6f;
            Tween.Run(0.25f, t => dim.color = new Color(0.08f, 0.05f, 0.16f, 0.55f * t), null, 0f, popupRoot);
            Tween.Run(0.4f, t =>
            {
                float k = Mathf.LerpUnclamped(0.6f, 1f, Tween.OutBack(t));
                panel.localScale = new Vector3(k, k, 1f);
            }, null, 0f, popupRoot);
            return face.rectTransform;
        }

        void ClosePopup(Action after)
        {
            if (popupRoot == null) { if (after != null) after(); return; }
            RectTransform root = popupRoot;
            popupRoot = null;
            CanvasGroup g = UIFactory.Group(root.gameObject);
            g.blocksRaycasts = false;
            Tween.Kill(root);
            Tween.Run(0.15f, t =>
            {
                g.alpha = 1f - t;
                float k = Mathf.Lerp(1f, 0.9f, t);
                root.localScale = new Vector3(k, k, 1f);
            }, () => Destroy(root.gameObject));
            if (after != null) after();
        }

        void ClosePopupImmediate()
        {
            if (popupRoot == null) return;
            Tween.Kill(popupRoot);
            Destroy(popupRoot.gameObject);
            popupRoot = null;
        }

        Text Title(RectTransform parent, string text, float y, int size, Color color)
        {
            Text t = UIFactory.Text(parent, text, size, color, TextAnchor.MiddleCenter, false);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, size * 1.4f));
            return t;
        }

        /// <summary>Colored ribbon header across the top of a popup.</summary>
        void Ribbon(RectTransform panel, string text, Color color, float y)
        {
            Image sh = UIFactory.Image(panel, "RibbonShadow", ProcTex.Rounded, UIStyle.Darker(color, 0.7f), false, 1.2f);
            UIFactory.Place(sh.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y - 10f), new Vector2(720f, 150f));
            Image r = UIFactory.Image(panel, "Ribbon", ProcTex.Rounded, color, false, 1.2f);
            UIFactory.Place(r.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(720f, 150f));
            Text t = UIFactory.Text(r.transform, text, 68, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Stretch(t.rectTransform);
        }

        // ---------------- coins ----------------
        RectTransform CoinPill(Transform parent, Vector2 anchor, Vector2 pos)
        {
            Image bg = UIFactory.Image(parent, "CoinPill", ProcTex.Rounded, UIStyle.Dark, false, 1.4f);
            UIFactory.Place(bg.rectTransform, anchor, pos, new Vector2(250f, 88f));
            Image icon = UIFactory.Image(bg.transform, "Coin", ProcTex.Coin, Color.white);
            UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(80f, 80f));
            Text txt = UIFactory.Text(bg.transform, shownCoins.ToString(), 48, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Stretch(txt.rectTransform, 84f, 0f, 16f, 0f);
            coinLabels.Add(txt);
            coinPills.Add(bg.rectTransform);
            return bg.rectTransform;
        }

        void RefreshCoins()
        {
            for (int i = 0; i < coinLabels.Count; i++)
                if (coinLabels[i] != null) coinLabels[i].text = shownCoins.ToString();
        }

        void PunchCoins()
        {
            foreach (RectTransform p in coinPills)
            {
                if (p == null) continue;
                RectTransform rt = p;
                Tween.Run(0.25f, t =>
                {
                    float k = 1f + Mathf.Sin(t * Mathf.PI) * 0.15f;
                    rt.localScale = new Vector3(k, k, 1f);
                });
            }
        }

        RectTransform FirstCoinPill()
        {
            foreach (RectTransform p in coinPills) if (p != null) return p;
            return null;
        }

        // ---------------- toast ----------------
        public void Toast(string message)
        {
            Image bg = UIFactory.Image(fxLayer, "Toast", ProcTex.Rounded, new Color(0.18f, 0.15f, 0.3f, 0.92f), false, 1.4f);
            UIFactory.Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 560f), new Vector2(820f, 120f));
            Text t = UIFactory.Text(bg.transform, message, 44, Color.white);
            UIFactory.Stretch(t.rectTransform, 20f, 0f, 20f, 0f);
            CanvasGroup g = UIFactory.Group(bg.gameObject);
            g.blocksRaycasts = false;
            RectTransform rt = bg.rectTransform;
            Tween.Run(1.9f, k =>
            {
                g.alpha = k < 0.1f ? k / 0.1f : (k > 0.8f ? (1f - k) / 0.2f : 1f);
                rt.anchoredPosition = new Vector2(0f, 560f + Tween.OutCubic(Mathf.Min(1f, k * 5f)) * 40f);
            }, () => Destroy(rt.gameObject));
        }
    }
}
