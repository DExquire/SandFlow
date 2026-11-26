using System.Collections.Generic;
using SandFlow.Core;

namespace SandFlow.Shop
{
    public enum ShopCategory { Liquids, Tools, Backgrounds }

    public class ShopItem
    {
        public string id, name, desc;
        public ShopCategory category;
        public int price;
    }

    public static class ShopCatalog
    {
        public static readonly List<ShopItem> Items = new List<ShopItem>
        {
            new ShopItem { id = "water", name = "Water", desc = "Crystal clear", category = ShopCategory.Liquids, price = 0 },
            new ShopItem { id = "juice", name = "Juice", desc = "Fresh & fruity", category = ShopCategory.Liquids, price = 100 },
            new ShopItem { id = "lava", name = "Lava", desc = "Hot glowing magma", category = ShopCategory.Liquids, price = 150 },
            new ShopItem { id = "slime", name = "Slime", desc = "Gooey and thick", category = ShopCategory.Liquids, price = 200 },
            new ShopItem { id = "honey", name = "Honey", desc = "Slow golden drip", category = ShopCategory.Liquids, price = 250 },
            new ShopItem { id = "chocolate", name = "Chocolate", desc = "Rich and creamy", category = ShopCategory.Liquids, price = 300 },
            new ShopItem { id = "rainbow", name = "Rainbow", desc = "Every color at once", category = ShopCategory.Liquids, price = 400 },

            new ShopItem { id = "brush_s", name = "Small Brush", desc = "Neat tunnels", category = ShopCategory.Tools, price = 0 },
            new ShopItem { id = "brush_m", name = "Medium Brush", desc = "Dig faster", category = ShopCategory.Tools, price = 120 },
            new ShopItem { id = "brush_l", name = "Large Brush", desc = "Huge scoops", category = ShopCategory.Tools, price = 300 },
            new ShopItem { id = "precision", name = "Precision Finger", desc = "Digs above your finger", category = ShopCategory.Tools, price = 200 },

            new ShopItem { id = "bg_sky", name = "Sky", desc = "Calm morning", category = ShopCategory.Backgrounds, price = 0 },
            new ShopItem { id = "bg_sunset", name = "Sunset", desc = "Warm evening", category = ShopCategory.Backgrounds, price = 150 },
            new ShopItem { id = "bg_mint", name = "Mint", desc = "Fresh breeze", category = ShopCategory.Backgrounds, price = 150 },
            new ShopItem { id = "bg_night", name = "Night", desc = "Starry sky", category = ShopCategory.Backgrounds, price = 250 },
        };

        public static float BrushRadius(string id)
        {
            switch (id)
            {
                case "brush_m": return 0.34f;
                case "brush_l": return 0.44f;
                default: return 0.26f;
            }
        }

        public static bool IsBrush(string id) { return id.StartsWith("brush_"); }

        public static bool IsEquipped(ShopItem item)
        {
            SaveData d = SaveSystem.Data;
            switch (item.category)
            {
                case ShopCategory.Liquids: return d.liquid == item.id;
                case ShopCategory.Backgrounds: return d.background == item.id;
                default: return item.id == "precision" ? d.precision : d.brush == item.id;
            }
        }

        /// <summary>Equips (or for the precision finger toggles) an owned item.</summary>
        public static void Equip(ShopItem item)
        {
            SaveData d = SaveSystem.Data;
            switch (item.category)
            {
                case ShopCategory.Liquids: d.liquid = item.id; break;
                case ShopCategory.Backgrounds: d.background = item.id; break;
                default:
                    if (item.id == "precision") d.precision = !d.precision;
                    else d.brush = item.id;
                    break;
            }
            SaveSystem.Save();
            SaveSystem.Notify();
        }
    }
}
