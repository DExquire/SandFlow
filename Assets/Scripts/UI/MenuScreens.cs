using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SandFlow.Audio;
using SandFlow.Core;
using SandFlow.Levels;
using SandFlow.Rendering;
using SandFlow.Shop;

namespace SandFlow.UI
{
    public partial class UIManager
    {
        readonly List<RectTransform> titleLetters = new List<RectTransform>();
        RectTransform playButton;

        // ---------------- main menu ----------------
        public void ShowMenu()
        {
            RectTransform s = BeginScreen(ScreenKind.Menu);
            titleLetters.Clear();

            Image glow = UIFactory.Image(s, "TitleGlow", ProcTex.SoftCircle, new Color(1f, 1f, 1f, 0.55f));
            glow.preserveAspect = false;
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 500f), new Vector2(1150f, 520f));

            RectTransform title = UIFactory.Place(UIFactory.Rect("Title", s), new Vector2(0.5f, 0.5f), new Vector2(0f, 520f), new Vector2(1000f, 260f));
            string word = "SandFlow";
            float spacing = 116f;
            for (int i = 0; i < word.Length; i++)
            {
                bool sand = i < 4;
                float k = sand ? i / 3f : (i - 4) / 3f;
                Color c = sand ? Color.Lerp(new Color(1f, 0.82f, 0.45f), new Color(1f, 0.6f, 0.32f), k)
                               : Color.Lerp(new Color(0.45f, 0.82f, 1f), new Color(0.32f, 0.55f, 1f), k);
                Text t = UIFactory.Text(title, word[i].ToString(), 176, c, TextAnchor.MiddleCenter, false);
                Outline o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.22f, 0.16f, 0.36f, 0.95f);
                o.effectDistance = new Vector2(6f, -6f);
                Shadow sh = t.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.1f, 0.05f, 0.2f, 0.35f);
                sh.effectDistance = new Vector2(0f, -16f);
                UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - (word.Length - 1) * 0.5f) * spacing, 0f), new Vector2(160f, 240f));
                titleLetters.Add(t.rectTransform);
            }
            Text sub = UIFactory.Text(s, "Dig a path. Let it flow.", 50, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 340f), new Vector2(900f, 80f));

            UIButton play = UIFactory.Button(s, "Play", new Vector2(580f, 190f), UIStyle.Green, "PLAY", 84, ProcTex.Icon("play"), ShowLevelSelect);
            UIFactory.Place(play.root, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(580f, 190f));
            playButton = play.root;
            UIButton shop = UIFactory.Button(s, "Shop", new Vector2(390f, 150f), UIStyle.Orange, "SHOP", 62, ProcTex.Icon("cart"), ShowShop);
            UIFactory.Place(shop.root, new Vector2(0.5f, 0.5f), new Vector2(-95f, -390f), new Vector2(390f, 150f));
            UIButton settings = UIFactory.Button(s, "Settings", new Vector2(150f, 150f), UIStyle.Blue, "", 0, ProcTex.Icon("gear"), OpenSettings, true);
            UIFactory.Place(settings.root, new Vector2(0.5f, 0.5f), new Vector2(215f, -390f), new Vector2(150f, 150f));

            CoinPill(s, new Vector2(1f, 1f), new Vector2(-150f, -85f));
            StarsPill(s, new Vector2(0f, 1f), new Vector2(150f, -85f));

            Text ver = UIFactory.Text(s, "v1.0  ·  made with procedural magic", 30, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, true);
            UIFactory.Place(ver.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(900f, 50f));

            for (int i = 0; i < 3; i++)
            {
                RectTransform b = i == 0 ? play.root : (i == 1 ? shop.root : settings.root);
                b.localScale = Vector3.zero;
                RectTransform bb = b;
                Tween.Run(0.45f, t => { float k = Tween.OutBack(t); bb.localScale = new Vector3(k, k, 1f); }, null, 0.15f + i * 0.08f, bb);
            }
        }

        void StarsPill(Transform parent, Vector2 anchor, Vector2 pos)
        {
            Image bg = UIFactory.Image(parent, "StarsPill", ProcTex.Rounded, UIStyle.Dark, false, 1.4f);
            UIFactory.Place(bg.rectTransform, anchor, pos, new Vector2(250f, 88f));
            Image icon = UIFactory.Image(bg.transform, "Star", ProcTex.Star, UIStyle.Gold);
            UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(44f, 2f), new Vector2(80f, 80f));
            Text txt = UIFactory.Text(bg.transform, SaveSystem.TotalStars() + "/" + (LevelLibrary.Count * 3), 44, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Stretch(txt.rectTransform, 84f, 0f, 14f, 0f);
        }

        void UpdateMenu()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < titleLetters.Count; i++)
            {
                RectTransform r = titleLetters[i];
                float ph = t * 2.6f + i * 0.55f;
                Vector2 p = r.anchoredPosition;
                p.y = Mathf.Sin(ph) * 16f;
                r.anchoredPosition = p;
                float sq = Mathf.Sin(ph + 1.2f) * 0.06f;
                r.localScale = new Vector3(1f + sq, 1f - sq, 1f);
                r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(ph * 0.7f) * 4f);
            }
            if (playButton != null && playButton.localScale.x > 0.99f)
            {
                float k = 1f + Mathf.Sin(t * 3.2f) * 0.03f;
                playButton.localScale = new Vector3(k, k, 1f);
            }
        }

        // ---------------- level select ----------------
        public void ShowLevelSelect()
        {
            RectTransform s = BeginScreen(ScreenKind.LevelSelect);
            Image panel = UIFactory.Card(s, "Panel", new Vector2(1000f, 1500f), new Color(1f, 0.99f, 0.97f, 0.96f));
            UIFactory.Place((RectTransform)panel.transform.parent, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1000f, 1500f));
            Text head = UIFactory.Text(panel.transform, "Select Level", 84, UIStyle.Ink);
            UIFactory.Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(900f, 120f));

            UIButton back = UIFactory.Button(s, "Back", new Vector2(130f, 130f), UIStyle.Blue, "", 0, ProcTex.Icon("back"), ShowMenu, true);
            UIFactory.Place(back.root, new Vector2(0f, 1f), new Vector2(100f, -90f), new Vector2(130f, 130f));
            CoinPill(s, new Vector2(1f, 1f), new Vector2(-150f, -85f));

            SaveData d = SaveSystem.Data;
            for (int i = 0; i < LevelLibrary.Count; i++)
            {
                int idx = i;
                bool unlocked = i < d.unlocked;
                int stars = d.stars[i];
                Color col = !unlocked ? UIStyle.Gray : (stars > 0 ? UIStyle.Green : UIStyle.Blue);
                Action click;
                if (unlocked) click = () => gm.PlayLevel(idx);
                else click = () => { AudioManager.Play(Sfx.Error); Toast("Finish the previous level first!"); };
                UIButton tile = UIFactory.Button(panel.transform, "Level" + (i + 1), new Vector2(240f, 250f), col, unlocked ? (i + 1).ToString() : "", 100, unlocked ? null : ProcTex.Icon("lock"), click);
                int row = i / 3, column = i % 3;
                if (i == 9) column = 1;
                UIFactory.Place(tile.root, new Vector2(0.5f, 0.5f), new Vector2((column - 1) * 300f, 370f - row * 305f), new Vector2(240f, 250f));
                if (tile.label != null)
                {
                    tile.label.rectTransform.offsetMin = new Vector2(10f, 50f);
                }
                for (int k = 0; k < 3; k++)
                {
                    bool on = k < stars;
                    Image st = UIFactory.Image(tile.face.transform, "Star", ProcTex.Star, on ? UIStyle.Gold : new Color(1f, 1f, 1f, 0.35f));
                    UIFactory.Place(st.rectTransform, new Vector2(0.5f, 0f), new Vector2((k - 1) * 62f, k == 1 ? 52f : 44f), new Vector2(58f, 58f));
                }
                RectTransform tr = tile.root;
                tr.localScale = Vector3.zero;
                Tween.Run(0.4f, t => { float k = Tween.OutBack(t); tr.localScale = new Vector3(k, k, 1f); }, null, 0.05f + i * 0.04f, tr);
            }
        }

        // ---------------- shop ----------------
        public void ShowShop()
        {
            RectTransform s = BeginScreen(ScreenKind.Shop);
            UIButton back = UIFactory.Button(s, "Back", new Vector2(130f, 130f), UIStyle.Blue, "", 0, ProcTex.Icon("back"), ShowMenu, true);
            UIFactory.Place(back.root, new Vector2(0f, 1f), new Vector2(100f, -90f), new Vector2(130f, 130f));
            CoinPill(s, new Vector2(1f, 1f), new Vector2(-150f, -85f));
            Text head = UIFactory.Text(s, "Shop", 90, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(500f, 130f));
            ShopScreen shop = new ShopScreen();
            shop.Build(s, this, gm);
        }

        // ---------------- settings & pause ----------------
        public void OpenSettings()
        {
            RectTransform p = OpenPopup("Settings", new Vector2(820f, 960f), UIStyle.Panel);
            Ribbon(p, "Settings", UIStyle.Blue, 460f);
            SaveData d = SaveSystem.Data;
            SettingRow(p, "Sound", 250f, () => d.sound, v => d.sound = v);
            SettingRow(p, "Vibration", 90f, () => d.vibration, v => d.vibration = v);
            StyleRow(p, -90f);
            UIButton ok = UIFactory.Button(p, "OK", new Vector2(420f, 140f), UIStyle.Green, "OK", 64, ProcTex.Icon("check"), () => ClosePopup(null));
            UIFactory.Place(ok.root, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(420f, 140f));
        }

        public void OpenPause()
        {
            if (PopupOpen) return;
            gm.SetPaused(true);
            RectTransform p = OpenPopup("Pause", new Vector2(820f, 1060f), UIStyle.Panel);
            Ribbon(p, "Paused", UIStyle.Purple, 450f);
            UIButton resume = UIFactory.Button(p, "Resume", new Vector2(560f, 150f), UIStyle.Green, "RESUME", 62, ProcTex.Icon("play"), () => ClosePopup(() => gm.SetPaused(false)));
            UIFactory.Place(resume.root, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(560f, 150f));
            UIButton restart = UIFactory.Button(p, "Restart", new Vector2(560f, 150f), UIStyle.Orange, "RESTART", 62, ProcTex.Icon("restart"), () => ClosePopup(() => gm.Restart()));
            UIFactory.Place(restart.root, new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(560f, 150f));
            UIButton home = UIFactory.Button(p, "Home", new Vector2(560f, 150f), UIStyle.Blue, "HOME", 62, ProcTex.Icon("home"), () => ClosePopup(() => gm.GoMenu()));
            UIFactory.Place(home.root, new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(560f, 150f));
            SaveData d = SaveSystem.Data;
            SettingRow(p, "Sound", -270f, () => d.sound, v => d.sound = v);
            SettingRow(p, "Vibration", -390f, () => d.vibration, v => d.vibration = v);
        }

        // "Liquid" style picker: Glossy / Cartoon segmented buttons, saved and applied live.
        void StyleRow(RectTransform parent, float y)
        {
            Text t = UIFactory.Text(parent, "Liquid", 54, UIStyle.Ink, TextAnchor.MiddleCenter);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y + 20f), new Vector2(600f, 80f));
            Image[] bgs = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                RectTransform r = UIFactory.Place(UIFactory.Rect("Style" + i, parent), new Vector2(0.5f, 0.5f), new Vector2(i == 0 ? -160f : 160f, y - 85f), new Vector2(300f, 100f));
                Image bg = UIFactory.Image(r, "Bg", ProcTex.Rounded, SaveSystem.Data.liquidStyle == i ? UIStyle.Green : UIStyle.Gray, true, 1.2f);
                UIFactory.Stretch(bg.rectTransform);
                bgs[i] = bg;
                Text lt = UIFactory.Text(bg.transform, SandFlow.Fluid.FluidRenderer.StyleNames[i], 46, Color.white, TextAnchor.MiddleCenter);
                UIFactory.Stretch(lt.rectTransform);
                Button b = bg.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                Navigation nav = new Navigation();
                nav.mode = Navigation.Mode.None;
                b.navigation = nav;
                b.onClick.AddListener(() =>
                {
                    SaveSystem.Data.liquidStyle = idx;
                    SaveSystem.Save();
                    AudioManager.Click();
                    if (gm != null && gm.FluidView != null) gm.FluidView.SetStyle(idx);
                    for (int k = 0; k < 2; k++) bgs[k].color = k == idx ? UIStyle.Green : UIStyle.Gray;
                    Tween.Run(0.15f, e => { float sc = 1f + 0.08f * Mathf.Sin(e * Mathf.PI); r.localScale = new Vector3(sc, sc, 1f); });
                });
            }
        }

        void SettingRow(RectTransform parent, string label, float y, Func<bool> get, Action<bool> set)
        {
            Text t = UIFactory.Text(parent, label, 54, UIStyle.Ink, TextAnchor.MiddleLeft);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-120f, y), new Vector2(420f, 90f));

            RectTransform root = UIFactory.Place(UIFactory.Rect("Switch", parent), new Vector2(0.5f, 0.5f), new Vector2(210f, y), new Vector2(190f, 92f));
            Image track = UIFactory.Image(root, "Track", ProcTex.Rounded, get() ? UIStyle.Green : UIStyle.Gray, true, 1.2f);
            UIFactory.Stretch(track.rectTransform);
            Image knob = UIFactory.Image(track.transform, "Knob", ProcTex.CircleSprite, Color.white);
            UIFactory.Place(knob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(get() ? 48f : -48f, 0f), new Vector2(76f, 76f));
            Shadow ks = knob.gameObject.AddComponent<Shadow>();
            ks.effectColor = new Color(0f, 0f, 0f, 0.25f);
            ks.effectDistance = new Vector2(0f, -4f);
            Button b = track.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            b.onClick.AddListener(() =>
            {
                bool v = !get();
                set(v);
                SaveSystem.Save();
                AudioManager.Click();
                if (v && label == "Vibration") Haptics.Pulse(0f);
                float from = knob.rectTransform.anchoredPosition.x, to = v ? 48f : -48f;
                Color c0 = track.color, c1 = v ? UIStyle.Green : UIStyle.Gray;
                Tween.Run(0.18f, k =>
                {
                    float e = Tween.OutCubic(k);
                    knob.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(from, to, e), 0f);
                    track.color = Color.Lerp(c0, c1, e);
                });
            });
        }
    }
}
