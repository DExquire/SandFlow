using UnityEngine;
using UnityEngine.UI;
using SandFlow.Audio;
using SandFlow.Core;
using SandFlow.Fluid;
using SandFlow.Rendering;
using SandFlow.UI;

namespace SandFlow.Shop
{
    /// <summary>Shop UI: three tabs of cards with Buy / Equip / Equipped states.</summary>
    public class ShopScreen
    {
        static ShopCategory tab = ShopCategory.Liquids;

        RectTransform root;
        RectTransform grid;
        UIManager ui;
        GameManager gm;
        readonly UIButton[] tabButtons = new UIButton[3];

        static readonly string[] TabNames = { "Liquids", "Tools", "Backgrounds" };

        public void Build(RectTransform screen, UIManager uiManager, GameManager game)
        {
            ui = uiManager;
            gm = game;
            Image panel = UIFactory.Card(screen, "ShopPanel", new Vector2(1000f, 1560f), new Color(1f, 0.99f, 0.97f, 0.96f));
            root = (RectTransform)panel.transform.parent;
            UIFactory.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(1000f, 1560f));

            for (int i = 0; i < 3; i++)
            {
                ShopCategory cat = (ShopCategory)i;
                tabButtons[i] = UIFactory.Button(panel.transform, "Tab" + i, new Vector2(300f, 100f), UIStyle.Gray, TabNames[i], 42, null, () => SelectTab(cat));
                UIFactory.Place(tabButtons[i].root, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 318f, 690f), new Vector2(300f, 100f));
            }
            grid = UIFactory.Stretch(UIFactory.Rect("Grid", panel.transform));
            SelectTab(tab);
        }

        void SelectTab(ShopCategory c)
        {
            tab = c;
            for (int i = 0; i < 3; i++) tabButtons[i].SetColor(i == (int)c ? UIStyle.Pink : UIStyle.Gray);
            Rebuild(null);
        }

        void Rebuild(string popId)
        {
            for (int i = grid.childCount - 1; i >= 0; i--) Object.Destroy(grid.GetChild(i).gameObject);
            int n = 0;
            foreach (ShopItem item in ShopCatalog.Items)
            {
                if (item.category != tab) continue;
                int row = n / 2, col = n % 2;
                Vector2 pos = new Vector2(col == 0 ? -235f : 235f, 465f - row * 345f);
                RectTransform card = BuildCard(item, pos);
                if (item.id == popId) UIFx.Pop(card, 0.12f);
                else if (popId == null)
                {
                    card.localScale = Vector3.zero;
                    RectTransform cr = card;
                    Tween.Run(0.35f, t => { float k = Tween.OutBack(t); cr.localScale = new Vector3(k, k, 1f); }, null, n * 0.04f, cr);
                }
                n++;
            }
        }

        RectTransform BuildCard(ShopItem item, Vector2 pos)
        {
            bool owned = SaveSystem.Owns(item.id);
            bool equipped = owned && ShopCatalog.IsEquipped(item);
            Image face = UIFactory.Card(grid, "Card_" + item.id, new Vector2(450f, 320f), equipped ? new Color(0.92f, 1f, 0.92f) : Color.white);
            RectTransform card = (RectTransform)face.transform.parent;
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), pos, new Vector2(450f, 320f));

            RectTransform preview = UIFactory.Place(UIFactory.Rect("Preview", face.transform), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(300f, 130f));
            BuildPreview(item, preview);

            Text name = UIFactory.Text(face.transform, item.name, 42, UIStyle.Ink);
            UIFactory.Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), new Vector2(430f, 56f));
            Text desc = UIFactory.Text(face.transform, item.desc, 28, new Color(0.45f, 0.45f, 0.6f));
            UIFactory.Place(desc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(430f, 40f));

            string label;
            Color col;
            Sprite icon = null;
            bool isToggle = item.id == "precision";
            if (!owned) { label = item.price.ToString(); col = UIStyle.Orange; icon = ProcTex.Coin; }
            else if (equipped) { label = isToggle ? "ON" : "EQUIPPED"; col = UIStyle.Green; icon = ProcTex.Icon("check"); }
            else { label = isToggle ? "OFF" : "EQUIP"; col = UIStyle.Blue; }

            UIButton btn = null;
            btn = UIFactory.Button(face.transform, "Action", new Vector2(300f, 92f), col, label, 40, icon, () => OnAction(item, card, btn));
            UIFactory.Place(btn.root, new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(300f, 88f));
            if (!owned && SaveSystem.Data.coins < item.price && btn.label != null) btn.label.color = new Color(1f, 0.9f, 0.85f);
            return card;
        }

        void OnAction(ShopItem item, RectTransform card, UIButton btn)
        {
            if (!SaveSystem.Owns(item.id))
            {
                if (SaveSystem.TrySpend(item.price))
                {
                    SaveSystem.GrantItem(item.id);
                    if (!ShopCatalog.IsEquipped(item)) ShopCatalog.Equip(item);
                    AudioManager.Play(Sfx.Buy);
                    UIFx.StarBurst(ui.FxLayer, card.position, UIStyle.Gold, 10);
                    gm.ApplyCosmetics();
                    Rebuild(item.id);
                }
                else
                {
                    AudioManager.Play(Sfx.Error);
                    UIFx.Shake(card);
                    btn.SetColor(UIStyle.Red);
                    UIButton b = btn;
                    Tween.Delay(0.4f, () => { if (b.face != null) b.SetColor(UIStyle.Orange); });
                    ui.Toast("Not enough coins! Win levels to earn more.");
                }
                return;
            }
            if (ShopCatalog.IsEquipped(item) && item.id != "precision") { UIFx.Pop(card, 0.06f); return; }
            ShopCatalog.Equip(item);
            AudioManager.Play(Sfx.Pop, 1.1f);
            gm.ApplyCosmetics();
            Rebuild(item.id);
        }

        void BuildPreview(ShopItem item, RectTransform area)
        {
            switch (item.category)
            {
                case ShopCategory.Liquids:
                {
                    LiquidSkin skin = LiquidSkins.Get(item.id);
                    Image glow = UIFactory.Image(area, "Glow", ProcTex.SoftCircle, new Color(skin.main.r, skin.main.g, skin.main.b, 0.35f + skin.emission * 0.5f));
                    UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210f, 210f));
                    Image blob = UIFactory.Image(area, "Blob", skin.rainbow ? ProcTex.RainbowBlob : ProcTex.Blob, skin.rainbow ? Color.white : skin.main);
                    UIFactory.Place(blob.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 140f));
                    Image shine = UIFactory.Image(blob.transform, "Shine", ProcTex.BlobShine, Color.white);
                    UIFactory.Stretch(shine.rectTransform);
                    break;
                }
                case ShopCategory.Tools:
                {
                    if (item.id == "precision")
                    {
                        Image f = UIFactory.Image(area, "Finger", ProcTex.Icon("finger"), UIStyle.Purple);
                        UIFactory.Place(f.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 130f));
                    }
                    else
                    {
                        float r = ShopCatalog.BrushRadius(item.id) / 0.44f * 120f;
                        Image sand = UIFactory.Image(area, "Sand", ProcTex.Rounded, new Color(0.95f, 0.78f, 0.52f), false, 3f);
                        UIFactory.Place(sand.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 125f));
                        Image hole = UIFactory.Image(area, "Hole", ProcTex.CircleSprite, new Color(0.5f, 0.34f, 0.26f));
                        UIFactory.Place(hole.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(r, r));
                        Image ring = UIFactory.Image(area, "Ring", ProcTex.Ring, Color.white);
                        UIFactory.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(r * 1.15f, r * 1.15f));
                    }
                    break;
                }
                default:
                {
                    BgTheme th = Background.Get(item.id);
                    Image frame = UIFactory.Image(area, "Frame", ProcTex.RoundedSmall, UIStyle.Ink, false, 1f);
                    UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(270f, 130f));
                    Image grad = UIFactory.Image(frame.transform, "Gradient", ProcTex.Gradient(th.bottom, th.top), Color.white);
                    grad.preserveAspect = false;
                    UIFactory.Stretch(grad.rectTransform, 6f, 6f, 6f, 6f);
                    for (int i = 0; i < 4; i++)
                    {
                        Image c = UIFactory.Image(grad.transform, "Cloud", th.stars ? ProcTex.Star : ProcTex.SoftCircle, th.stars ? new Color(1f, 1f, 0.9f, 0.9f) : new Color(th.accentA.r, th.accentA.g, th.accentA.b, 0.8f));
                        float s = th.stars ? 22f : 70f;
                        UIFactory.Place(c.rectTransform, new Vector2(0.15f + i * 0.23f, 0.35f + (i % 2) * 0.35f), Vector2.zero, new Vector2(s, s * (th.stars ? 1f : 0.6f)));
                    }
                    break;
                }
            }
        }
    }
}
