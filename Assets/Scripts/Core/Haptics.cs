using UnityEngine;

namespace SandFlow.Core
{
    public static class Haptics
    {
        static float lastTime = -10f;

        public static void Light()
        {
            Pulse(0.35f);
        }

        public static void Pulse(float minInterval)
        {
            if (!SaveSystem.Data.vibration) return;
            if (Time.unscaledTime - lastTime < minInterval) return;
            lastTime = Time.unscaledTime;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
