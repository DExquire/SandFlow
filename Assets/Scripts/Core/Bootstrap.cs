using UnityEngine;

namespace SandFlow.Core
{
    /// <summary>Scene entry point: builds camera, systems and UI at runtime.</summary>
    public class Bootstrap : MonoBehaviour
    {
        void Awake()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null)
            {
                Destroy(gameObject);
                return;
            }
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.timeScale = 1f;

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.depth = 0;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.10f, 0.18f);
            cam.orthographic = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            if (cam.GetComponent<CameraFit>() == null) cam.gameObject.AddComponent<CameraFit>();

            GameObject gmGo = new GameObject("SandFlow");
            GameManager gm = gmGo.AddComponent<GameManager>();
            gm.Init(cam);
        }
    }
}
