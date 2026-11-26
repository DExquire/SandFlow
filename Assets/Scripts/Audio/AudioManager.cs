using UnityEngine;
using SandFlow.Core;

namespace SandFlow.Audio
{
    public enum Sfx { Click, Ding, Coin, Pop, Win, Lose, Error, Release, Buy }

    /// <summary>One-shot effects plus two loops (scrape, water flow) whose volume follows gameplay.</summary>
    public class AudioManager : MonoBehaviour
    {
        static AudioManager instance;
        AudioSource sfx, scrape, flow;
        AudioClip[] clips;
        float scrapeTarget, flowTarget;

        public void Init()
        {
            instance = this;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            scrape = MakeLoop(SynthClips.ScrapeLoop());
            flow = MakeLoop(SynthClips.FlowLoop());
            clips = new AudioClip[9];
            clips[(int)Sfx.Click] = SynthClips.Click();
            clips[(int)Sfx.Ding] = SynthClips.Ding();
            clips[(int)Sfx.Coin] = SynthClips.Coin();
            clips[(int)Sfx.Pop] = SynthClips.Pop();
            clips[(int)Sfx.Win] = SynthClips.Win();
            clips[(int)Sfx.Lose] = SynthClips.Lose();
            clips[(int)Sfx.Error] = SynthClips.Error();
            clips[(int)Sfx.Release] = SynthClips.Whoosh();
            clips[(int)Sfx.Buy] = SynthClips.Coin();
        }

        AudioSource MakeLoop(AudioClip clip)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.volume = 0f;
            s.Play();
            return s;
        }

        static bool Enabled { get { return SaveSystem.Data.sound; } }

        public static void Play(Sfx id, float pitch = 1f, float volume = 1f)
        {
            if (instance == null || !Enabled) return;
            AudioClip c = instance.clips[(int)id];
            if (c == null) return;
            instance.sfx.pitch = pitch;
            instance.sfx.PlayOneShot(c, volume);
        }

        public static void Click() { Play(Sfx.Click, UnityEngine.Random.Range(0.95f, 1.05f), 0.8f); }
        public static void SetScrape(float v) { if (instance != null) instance.scrapeTarget = v; }
        public static void SetFlow(float v) { if (instance != null) instance.flowTarget = v; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool paused = Time.timeScale <= 0f;
            float on = Enabled && !paused ? 1f : 0f;
            scrape.volume = Mathf.MoveTowards(scrape.volume, scrapeTarget * 0.45f * on, dt * 4f);
            scrape.pitch = 0.9f + scrapeTarget * 0.25f;
            flow.volume = Mathf.MoveTowards(flow.volume, flowTarget * 0.55f * on, dt * 1.5f);
            flow.pitch = 0.85f + flowTarget * 0.3f;
        }
    }
}
