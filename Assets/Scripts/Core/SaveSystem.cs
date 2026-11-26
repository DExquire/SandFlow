using System;
using System.Collections.Generic;
using UnityEngine;

namespace SandFlow.Core
{
    [Serializable]
    public class SaveData
    {
        public int coins = 100;
        public int[] stars = new int[0];
        public int unlocked = 1;
        public List<string> owned = new List<string>();
        public string liquid = "water";
        public string brush = "brush_s";
        public string background = "bg_sky";
        public bool precision;
        public bool sound = true;
        public bool vibration = true;
        public int liquidStyle = 0; // 0 = Glossy, 1 = Cartoon
    }

    public static class SaveSystem
    {
        const string Key = "SandFlow.Save.v1";
        static SaveData data;

        public static event Action Changed;

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            data = null;
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { data = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception) { data = null; }
            }
            if (data == null) data = new SaveData();
            Sanitize();
        }

        static void Sanitize()
        {
            int n = SandFlow.Levels.LevelLibrary.Count;
            if (data.stars == null) data.stars = new int[0];
            if (data.stars.Length < n)
            {
                int[] s = new int[n];
                Array.Copy(data.stars, s, data.stars.Length);
                data.stars = s;
            }
            if (data.owned == null) data.owned = new List<string>();
            string[] defaults = { "water", "brush_s", "bg_sky" };
            foreach (string d in defaults)
                if (!data.owned.Contains(d)) data.owned.Add(d);
            if (string.IsNullOrEmpty(data.liquid) || !data.owned.Contains(data.liquid)) data.liquid = "water";
            if (string.IsNullOrEmpty(data.brush) || !data.owned.Contains(data.brush)) data.brush = "brush_s";
            if (string.IsNullOrEmpty(data.background) || !data.owned.Contains(data.background)) data.background = "bg_sky";
            if (data.precision && !data.owned.Contains("precision")) data.precision = false;
            data.unlocked = Mathf.Clamp(data.unlocked, 1, n);
            data.coins = Mathf.Max(0, data.coins);
            data.liquidStyle = Mathf.Clamp(data.liquidStyle, 0, 1);
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static void Notify()
        {
            if (Changed != null) Changed();
        }

        public static bool Owns(string id) { return Data.owned.Contains(id); }

        public static void AddCoins(int amount)
        {
            Data.coins = Mathf.Max(0, Data.coins + amount);
            Save();
            Notify();
        }

        public static bool TrySpend(int amount)
        {
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            Save();
            Notify();
            return true;
        }

        public static void GrantItem(string id)
        {
            if (!Data.owned.Contains(id)) Data.owned.Add(id);
            Save();
            Notify();
        }

        public static int TotalStars()
        {
            int t = 0;
            foreach (int s in Data.stars) t += s;
            return t;
        }
    }
}
