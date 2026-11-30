using System;
using CardboardXR.Demos.Video;
using UnityEngine;

namespace CardboardXR.Demos.LivingRoom
{
    // The flat television surface. Its material is copied at runtime so changing the video texture
    // never changes the scene asset. A gaze click on the screen opens or closes the controls.
    public class MediaScreen : MonoBehaviour
    {
        [SerializeField] MeshRenderer m_Renderer;
        Material m_Material;

        public event Action Clicked;

        void Awake()
        {
            m_Material = new Material(m_Renderer.sharedMaterial) { name = "Living Room Video" };
            m_Renderer.sharedMaterial = m_Material;
            var relay = GetComponent<ClickRelay>() ?? gameObject.AddComponent<ClickRelay>();
            relay.Clicked += OnClicked;
        }

        void OnClicked() => Clicked?.Invoke();

        public bool TryGetNormalizedScreenRect(Camera camera, out Rect rect)
        {
            rect = default;
            if (camera == null || m_Renderer == null || !m_Renderer.isVisible)
                return false;

            var bounds = m_Renderer.bounds;
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (var x = -1; x <= 1; x += 2)
            for (var y = -1; y <= 1; y += 2)
            for (var z = -1; z <= 1; z += 2)
            {
                var point = bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                var screen = camera.WorldToScreenPoint(point);
                if (screen.z <= camera.nearClipPlane)
                    return false;
                min = Vector2.Min(min, screen);
                max = Vector2.Max(max, screen);
            }

            min.x = Mathf.Clamp(min.x, 0f, Screen.width);
            min.y = Mathf.Clamp(min.y, 0f, Screen.height);
            max.x = Mathf.Clamp(max.x, 0f, Screen.width);
            max.y = Mathf.Clamp(max.y, 0f, Screen.height);
            if (max.x - min.x < 80f || max.y - min.y < 45f)
                return false;

            // YouTube requires an embedded player viewport of at least 200x200 CSS pixels. Keep a
            // 16:9 player centered on the television when the projected TV is smaller than that.
            var center = (min + max) * 0.5f;
            var size = Vector2.Max(max - min, new Vector2(356f, 200f));
            size = Vector2.Min(size, new Vector2(Screen.width, Screen.height));
            min = center - size * 0.5f;
            max = center + size * 0.5f;
            if (min.x < 0f) { max.x -= min.x; min.x = 0f; }
            if (min.y < 0f) { max.y -= min.y; min.y = 0f; }
            if (max.x > Screen.width) { min.x -= max.x - Screen.width; max.x = Screen.width; }
            if (max.y > Screen.height) { min.y -= max.y - Screen.height; max.y = Screen.height; }

            rect = Rect.MinMaxRect(min.x / Screen.width, min.y / Screen.height,
                max.x / Screen.width, max.y / Screen.height);
            return true;
        }

        public void Show(Texture texture)
        {
            m_Material.mainTexture = texture;
            // The television quad faces the viewer by rotating 180 degrees around Y, which reverses
            // its local horizontal UV direction. Mirror the source once so text and video read
            // normally on the physical left and right sides of the television.
            m_Material.mainTextureScale = texture == null ? Vector2.one : new Vector2(-1f, 1f);
            m_Material.mainTextureOffset = texture == null ? Vector2.zero : new Vector2(1f, 0f);
            m_Material.color = texture == null ? new Color(0.015f, 0.02f, 0.03f) : Color.white;
        }

        void OnDestroy()
        {
            if (m_Material != null)
                Destroy(m_Material);
        }
    }
}
