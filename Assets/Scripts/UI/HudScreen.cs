using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SandFlow.Audio;
using SandFlow.Core;
using SandFlow.Levels;
using SandFlow.Rendering;

namespace SandFlow.UI
{
    public partial class UIManager
    {
        class CupWidget
        {
            public CupRuntime cup;
            public RectTransform root, fill;
            public Image fillImg, check;
            public Text label;
            public bool done;
        }

        readonly List<CupWidget> cupWidgets = new List<CupWidget>();
        UIButton releaseBtn;
        bool releaseHidden;
        RectTransform hand;
        Text tutorialText, releaseHint;
        float hudTime;

        // ---------------- HUD ----------------
        public void ShowHud()
        {
            RectTransform s = BeginScreen(ScreenKind.Hud);
            cupWidgets.Clear();
            releaseHidden = false;
            hudTime = 0f;
            LevelController lvl = gm.Level;

            UIButton pause = UIFactory.Button(s, "Pause", new Vector2(120f, 120f), UIStyle.Purple, "", 0, ProcTex.Icon("pause"), OpenPause, true);
            UIFactory.Place(pause.root, new Vector2(0f, 1f), new Vector2(90f, -80f), new Vector2(120f, 120f));
            UIButton restart = UIFactory.Button(s, "Restart", new Vector2(120f, 120f), UIStyle.Orange, "", 0, ProcTex.Icon("restart"), () => gm.Restart(), true);
            UIFactory.Place(restart.root, new Vector2(0f, 1f), new Vector2(230f, -80f), new Vector2(120f, 120f));
            CoinPill(s, new Vector2(1f, 1f), new Vector2(-150f, -80f));

            Text lvlText = UIFactory.Text(s, "Level " + (lvl.Index + 1), 54, Color.white, TextAnchor.MiddleCenter, true);
            Outline lo = lvlText.gameObject.AddComponent<Outline>();
            lo.effectColor = new Color(0.2f, 0.15f, 0.35f, 0.7f);
            lo.effectDistance = new Vector2(3f, -3f);
            UIFactory.Place(lvlText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(360f, 80f));

            releaseBtn = UIFactory.Button(s, "Release", new Vector2(250f, 250f), UIStyle.Blue, "", 0, ProcTex.Icon("drop"), () => gm.Level.Release(), true);
            UIFactory.Place(releaseBtn.root, new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(250f, 250f));
            UIFactory.Place(releaseBtn.icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(118f, 118f));
            Text rl = UIFactory.Text(releaseBtn.face.transform, "RELEASE", 40, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Place(rl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -66f), new Vector2(240f, 60f));

            foreach (CupRuntime cup in lvl.Cups)
            {
                CupWidget w = new CupWidget { cup = cup };
                Image bg = UIFactory.Image(s, "CupWidget", ProcTex.Rounded, UIStyle.Dark, false, 2.2f);
                w.root = bg.rectTransform;
                UIFactory.Place(w.root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250f, 74f));
                Image barBg = UIFactory.Image(w.root, "BarBg", ProcTex.RoundedSmall, new Color(1f, 1f, 1f, 0.25f), false, 2f);
                UIFactory.Place(barBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(210f, 16f));
                w.fillImg = UIFactory.Image(barBg.transform, "Fill", ProcTex.RoundedSmall, gm.FluidView.ColorOf(cup.def.liquid == 1 ? 1 : 0), false, 2f);
                w.fill = w.fillImg.rectTransform;
                w.fill.anchorMin = Vector2.zero;
                w.fill.anchorMax = new Vector2(0f, 1f);
                w.fill.offsetMin = Vector2.zero;
                w.fill.offsetMax = Vector2.zero;
                Image tick = UIFactory.Image(barBg.transform, "Target", null, Color.white);
                float tx = Mathf.Clamp01(cup.def.target / 100f);
                tick.rectTransform.anchorMin = new Vector2(tx, -0.3f);
                tick.rectTransform.anchorMax = new Vector2(tx, 1.3f);
                tick.rectTransform.sizeDelta = new Vector2(5f, 0f);
                w.label = UIFactory.Text(w.root, "0%", 36, Color.white, TextAnchor.MiddleCenter, true);
                UIFactory.Place(w.label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(250f, 46f));
                w.check = UIFactory.Image(w.root, "Check", ProcTex.Icon("check"), UIStyle.Green);
                UIFactory.Place(w.check.rectTransform, new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(56f, 56f));
                w.check.gameObject.SetActive(false);
                cupWidgets.Add(w);
            }

            hand = null; tutorialText = null; releaseHint = null;
            if (lvl.Def.tutorial)
            {
                Image h = UIFactory.Image(s, "Hand", ProcTex.Hand, Color.white);
                hand = h.rectTransform;
                hand.sizeDelta = new Vector2(150f, 187f);
                hand.pivot = new Vector2(0.45f, 0.92f);
                tutorialText = UIFactory.Text(s, "Drag your finger to dig a path!", 50, Color.white, TextAnchor.MiddleCenter, true);
                UIFactory.Place(tutorialText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(900f, 80f));
                Outline o = tutorialText.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.2f, 0.15f, 0.35f, 0.8f);
                o.effectDistance = new Vector2(3f, -3f);
                releaseHint = UIFactory.Text(s, "Now tap RELEASE!", 50, Color.white, TextAnchor.MiddleCenter, true);
                Outline o2 = releaseHint.gameObject.AddComponent<Outline>();
                o2.effectColor = new Color(0.2f, 0.15f, 0.35f, 0.8f);
                o2.effectDistance = new Vector2(3f, -3f);
                UIFactory.Place(releaseHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 345f), new Vector2(700f, 80f));
                releaseHint.gameObject.SetActive(false);
            }

            // level name banner
            Image banner = UIFactory.Image(s, "Banner", ProcTex.Rounded, new Color(0.2f, 0.16f, 0.34f, 0.8f), false, 1.2f);
            UIFactory.Place(banner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(760f, 150f));
            Text bt = UIFactory.Text(banner.transform, lvl.Def.name, 64, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Stretch(bt.rectTransform);
            CanvasGroup bg2 = UIFactory.Group(banner.gameObject);
            bg2.blocksRaycasts = false;
            RectTransform brt = banner.rectTransform;
            Tween.Run(2.2f, t =>
            {
                bg2.alpha = t < 0.12f ? t / 0.12f : (t > 0.75f ? (1f - t) / 0.25f : 1f);
                float k = t < 0.15f ? Mathf.LerpUnclamped(0.7f, 1f, Tween.OutBack(t / 0.15f)) : 1f;
                brt.localScale = new Vector3(k, k, 1f);
            }, () => { if (brt != null) Destroy(brt.gameObject); }, 0.1f, brt);
        }

        Vector2 WorldToFrame(Vector3 world)
        {
            Vector3 sp = gm.Cam.WorldToScreenPoint(world);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Frame, new Vector2(sp.x, sp.y), null, out local);
            return local;
        }

        void UpdateHud()
        {
            LevelController lvl = gm.Level;
            float dt = Time.unscaledDeltaTime;
            hudTime += dt;

            if (releaseBtn != null && !releaseHidden)
            {
                if (lvl.State != LevelController.Phase.Digging)
                {
                    releaseHidden = true;
                    RectTransform r = releaseBtn.root;
                    Tween.Run(0.3f, t =>
                    {
                        float k = 1f - Tween.InCubic(t);
                        r.localScale = new Vector3(k, k, 1f);
                    }, () => r.gameObject.SetActive(false), 0f, r);
                }
                else
                {
                    float amp = lvl.Digger.HasDug ? 0.07f : 0.025f;
                    float k = 1f + Mathf.Sin(hudTime * (lvl.Digger.HasDug ? 6f : 3f)) * amp;
                    releaseBtn.root.localScale = new Vector3(k, k, 1f);
                }
            }

            foreach (CupWidget w in cupWidgets)
            {
                if (w.cup == null) continue;
                w.root.anchoredPosition = WorldToFrame(w.cup.TopWorld) + new Vector2(0f, 30f);
                float f = w.cup.fill;
                w.fill.anchorMax = new Vector2(Mathf.Clamp01(f / 100f), 1f);
                w.label.text = Mathf.FloorToInt(f) + "% / " + Mathf.RoundToInt(w.cup.def.target) + "%";
                bool reached = w.cup.Reached;
                if (reached && !w.done)
                {
                    w.done = true;
                    w.check.gameObject.SetActive(true);
                    UIFx.Pop(w.root, 0.25f);
                    UIFx.StarBurst(fxLayer, w.root.position, UIStyle.Gold, 6);
                    AudioManager.Play(Sfx.Pop, 1.2f);
                }
                else if (!reached && w.done)
                {
                    w.done = false;
                    w.check.gameObject.SetActive(false);
                }
                w.label.color = reached ? new Color(0.7f, 1f, 0.7f) : Color.white;
            }

            if (hand != null)
            {
                bool showHand = !lvl.Digger.HasDug && lvl.State == LevelController.Phase.Digging;
                hand.gameObject.SetActive(showHand);
                tutorialText.gameObject.SetActive(showHand);
                if (showHand && lvl.Pipes.Count > 0 && lvl.Cups.Count > 0)
                {
                    Vector2 a = WorldToFrame(new Vector3(lvl.Pipes[0].def.x, 13.0f, 0f));
                    Vector2 b = WorldToFrame(lvl.Cups[0].TopWorld - new Vector3(0f, 0.2f, 0f));
                    float ph = Mathf.Repeat(hudTime / 2.4f, 1f);
                    float m = Mathf.Clamp01((ph - 0.12f) / 0.7f);
                    Vector2 pos = Vector2.Lerp(a, b, Tween.InOut(m));
                    pos.x += Mathf.Sin(m * Mathf.PI * 2f) * 40f;
                    hand.anchoredPosition = pos;
                    Image hi = hand.GetComponent<Image>();
                    float alpha = ph < 0.1f ? ph / 0.1f : (ph > 0.88f ? (1f - ph) / 0.12f : 1f);
                    hi.color = new Color(1f, 1f, 1f, alpha);
                    float press = ph < 0.12f ? 1f - ph / 0.12f * 0.1f : 0.9f;
                    hand.localScale = new Vector3(press, press, 1f);
                }
                bool showRelease = lvl.Digger.HasDug && lvl.State == LevelController.Phase.Digging;
                releaseHint.gameObject.SetActive(showRelease);
                if (showRelease)
                    releaseHint.rectTransform.anchoredPosition = new Vector2(0f, 345f + Mathf.Sin(hudTime * 5f) * 10f);
            }
        }

        // ---------------- results ----------------
        public void ShowWin(LevelResult r)
        {
            RectTransform p = OpenPopup("Win", new Vector2(880f, 1100f), UIStyle.Panel);
            Ribbon(p, "Level Complete!", UIStyle.Pink, 500f);

            float[] xs = { -235f, 0f, 235f };
            float[] ys = { 285f, 320f, 285f };
            float[] sizes = { 190f, 240f, 190f };
            for (int i = 0; i < 3; i++)
            {
                Image slot = UIFactory.Image(p, "StarSlot", ProcTex.Star, new Color(0.86f, 0.86f, 0.92f));
                UIFactory.Place(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(xs[i], ys[i]), new Vector2(sizes[i], sizes[i]));
                slot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (1 - i) * 10f);
                if (i >= r.stars) continue;
                Image gold = UIFactory.Image(slot.transform, "Gold", ProcTex.Star, UIStyle.Gold);
                UIFactory.Stretch(gold.rectTransform);
                RectTransform g = gold.rectTransform;
                g.localScale = Vector3.zero;
                int idx = i;
                Tween.Run(0.6f, t =>
                {
                    float k = Tween.OutElastic(t);
                    g.localScale = new Vector3(k, k, 1f);
                    g.localRotation = Quaternion.Euler(0f, 0f, (1f - t) * -40f);
                }, null, 0.45f + i * 0.32f, g);
                Tween.Delay(0.47f + i * 0.32f, () =>
                {
                    if (g == null) return;
                    AudioManager.Play(Sfx.Pop, 1f + idx * 0.15f);
                    UIFx.StarBurst(fxLayer, g.position, UIStyle.Gold, 8);
                    Haptics.Pulse(0.1f);
                });
            }

            string stats = "Fill " + Mathf.RoundToInt(r.fill) + "%   ·   Dig efficiency " + Mathf.RoundToInt(r.efficiency * 100f) + "%";
            Title(p, stats, 120f, 38, UIStyle.Ink);
            if (r.newBest)
            {
                Text nb = Title(p, "New best!", 62f, 40, UIStyle.Pink);
                UIFx.Pop(nb.rectTransform, 0.2f);
            }

            Image coinIcon = UIFactory.Image(p, "Coin", ProcTex.Coin, Color.white);
            UIFactory.Place(coinIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-90f, -40f), new Vector2(110f, 110f));
            Text coinText = UIFactory.Text(p, "+0", 84, new Color(0.95f, 0.6f, 0.1f), TextAnchor.MiddleLeft, false);
            UIFactory.Place(coinText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(90f, -40f), new Vector2(260f, 110f));
            int coins = r.coins;
            Tween.Run(0.8f, t => coinText.text = "+" + Mathf.RoundToInt(coins * t), null, 1.1f, coinText);

            bool last = r.level >= LevelLibrary.Count - 1;
            UIButton next = UIFactory.Button(p, "Next", new Vector2(560f, 160f), UIStyle.Green, last ? "LEVELS" : "NEXT", 66, ProcTex.Icon("play"),
                () => ClosePopup(() => gm.NextLevel()));
            UIFactory.Place(next.root, new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(560f, 160f));
            UIButton retry = UIFactory.Button(p, "Retry", new Vector2(150f, 150f), UIStyle.Orange, "", 0, ProcTex.Icon("restart"), () => ClosePopup(() => gm.Restart()), true);
            UIFactory.Place(retry.root, new Vector2(0.5f, 0.5f), new Vector2(-140f, -420f), new Vector2(150f, 150f));
            UIButton home = UIFactory.Button(p, "Home", new Vector2(150f, 150f), UIStyle.Blue, "", 0, ProcTex.Icon("home"), () => ClosePopup(() => gm.GoMenu()), true);
            UIFactory.Place(home.root, new Vector2(0.5f, 0.5f), new Vector2(140f, -420f), new Vector2(150f, 150f));

            Confetti.Spawn(fxLayer, 90);

            int target = SaveSystem.Data.coins;
            int start = shownCoins;
            RectTransform from = coinIcon.rectTransform;
            Tween.Delay(1.3f, () =>
            {
                RectTransform pill = FirstCoinPill();
                if (from == null || pill == null) { shownCoins = target; RefreshCoins(); return; }
                int n = 10;
                UIFx.CoinFly(fxLayer, from.position, pill.position + new Vector3(-80f * pill.lossyScale.x, 0f, 0f), n, i =>
                {
                    shownCoins = i == n - 1 ? target : Mathf.Min(target, start + Mathf.RoundToInt((target - start) * (i + 1) / (float)n));
                    RefreshCoins();
                    PunchCoins();
                    AudioManager.Play(Sfx.Coin, 1f + i * 0.03f, 0.6f);
                });
            });
        }

        public void ShowLose(string reason, string hint)
        {
            RectTransform p = OpenPopup("Lose", new Vector2(860f, 980f), UIStyle.Panel);
            Ribbon(p, "Oops!", new Color(0.55f, 0.6f, 0.95f), 440f);

            Image drop = UIFactory.Image(p, "SadDrop", ProcTex.Icon("drop"), gm.FluidView.ColorOf(0));
            UIFactory.Place(drop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(180f, 180f));
            RectTransform drt = drop.rectTransform;
            Tween.Run(1.2f, t =>
            {
                float k = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 0.12f;
                drt.localScale = new Vector3(1f + k, 1f - k, 1f);
            }, null, 0.2f, drt);

            Text rt = Title(p, reason, 70f, 52, UIStyle.Ink);
            rt.rectTransform.sizeDelta = new Vector2(780f, 140f);

            Image box = UIFactory.Image(p, "HintBox", ProcTex.Rounded, new Color(0.93f, 0.95f, 1f), false, 1.4f);
            UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(760f, 180f));
            Text ht = UIFactory.Text(box.transform, "Hint: " + hint, 38, new Color(0.38f, 0.38f, 0.55f));
            UIFactory.Stretch(ht.rectTransform, 30f, 10f, 30f, 10f);

            UIButton retry = UIFactory.Button(p, "Retry", new Vector2(480f, 160f), UIStyle.Green, "RETRY", 64, ProcTex.Icon("restart"), () => ClosePopup(() => gm.Restart()));
            UIFactory.Place(retry.root, new Vector2(0.5f, 0.5f), new Vector2(-90f, -330f), new Vector2(480f, 160f));
            UIButton home = UIFactory.Button(p, "Home", new Vector2(150f, 150f), UIStyle.Blue, "", 0, ProcTex.Icon("home"), () => ClosePopup(() => gm.GoMenu()), true);
            UIFactory.Place(home.root, new Vector2(0.5f, 0.5f), new Vector2(255f, -330f), new Vector2(150f, 150f));
        }
    }
}
