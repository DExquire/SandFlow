using UnityEngine;

namespace SandFlow.Core
{
    /// <summary>Keeps the 9x16 world fully visible (fit by width and height); areas outside are covered by letterbox bars.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFit : MonoBehaviour
    {
        public const float WorldW = 9f;
        public const float WorldH = 16f;
        Camera cam;

        void Awake()
        {
            cam = GetComponent<Camera>();
            Apply();
        }

        void LateUpdate() { Apply(); }

        public static Rect PortraitPixelRect()
        {
            float sw = Mathf.Max(1, Screen.width);
            float sh = Mathf.Max(1, Screen.height);
            float w = Mathf.Min(sw, sh * WorldW / WorldH);
            float h = w * WorldH / WorldW;
            return new Rect((sw - w) * 0.5f, (sh - h) * 0.5f, w, h);
        }

        void Apply()
        {
            if (cam == null) return;
            float aspect = Mathf.Max(1, Screen.width) / (float)Mathf.Max(1, Screen.height);
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(WorldH * 0.5f, WorldW * 0.5f / aspect);
            transform.position = new Vector3(WorldW * 0.5f, WorldH * 0.5f, -10f);
        }
    }
}
