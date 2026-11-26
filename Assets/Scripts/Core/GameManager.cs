using UnityEngine;
using SandFlow.Audio;
using SandFlow.Fluid;
using SandFlow.Levels;
using SandFlow.Rendering;
using SandFlow.Sand;
using SandFlow.UI;

namespace SandFlow.Core
{
    /// <summary>Owns all systems and the high-level game flow (menu, level, results).</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public Camera Cam { get; private set; }
        public FluidSim Sim { get; private set; }
        public FluidRenderer FluidView { get; private set; }
        public SandGrid SandGrid { get; private set; }
        public LevelController Level { get; private set; }
        public Background Bg { get; private set; }
        public FxSystem Fx { get; private set; }
        public UIManager UI { get; private set; }
        public AudioManager AudioMgr { get; private set; }
        public bool Paused { get; private set; }
        public int CurrentLevel { get; private set; }

        public void Init(Camera cam)
        {
            I = this;
            Cam = cam;
            SaveSystem.Load();

            AudioMgr = Child<AudioManager>("Audio");
            AudioMgr.Init();
            Bg = Child<Background>("Background");
            Bg.Init();
            SandGrid = Child<SandGrid>("SandGrid");
            SandGrid.Init();
            Sim = new FluidSim();
            Sim.sand = SandGrid;
            FluidView = Child<FluidRenderer>("Liquid");
            FluidView.Init(Sim);
            Fx = Child<FxSystem>("Fx");
            Fx.Init();
            Level = Child<LevelController>("Level");
            Level.Init(this);
            UI = Child<UIManager>("UI");
            UI.Init(this);

            ApplyCosmetics();
            GoMenu();
        }

        T Child<T>(string name) where T : Component
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        public void ApplyCosmetics()
        {
            SaveData d = SaveSystem.Data;
            FluidView.ApplySkin(LiquidSkins.Get(d.liquid));
            Bg.ApplyTheme(d.background);
            Level.RefreshColors();
        }

        public void SetPaused(bool p)
        {
            Paused = p;
            Time.timeScale = p ? 0f : 1f;
        }

        public void GoMenu()
        {
            SetPaused(false);
            Level.LoadDemo();
            UI.ShowMenu();
        }

        public void PlayLevel(int index)
        {
            SetPaused(false);
            CurrentLevel = Mathf.Clamp(index, 0, LevelLibrary.Count - 1);
            Level.Load(LevelLibrary.Get(CurrentLevel), CurrentLevel);
            UI.ShowHud();
        }

        public void Restart() { PlayLevel(CurrentLevel); }

        public void NextLevel()
        {
            if (CurrentLevel + 1 < LevelLibrary.Count) PlayLevel(CurrentLevel + 1);
            else { GoMenu(); UI.ShowLevelSelect(); }
        }

        public void OnLevelComplete(LevelResult r)
        {
            SaveData d = SaveSystem.Data;
            if (r.level >= 0 && r.level < d.stars.Length)
            {
                r.newBest = r.stars > d.stars[r.level];
                if (r.newBest) d.stars[r.level] = r.stars;
                d.unlocked = Mathf.Clamp(Mathf.Max(d.unlocked, r.level + 2), 1, LevelLibrary.Count);
            }
            d.coins += r.coins;
            SaveSystem.Save();
            AudioManager.Play(Sfx.Win);
            Haptics.Pulse(0f);
            UI.ShowWin(r);
        }

        public void OnLevelFailed(string reason, string hint)
        {
            AudioManager.Play(Sfx.Lose);
            UI.ShowLose(reason, hint);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveSystem.Save();
        }
    }
}
