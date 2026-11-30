using System.Runtime.InteropServices;
using UnityEngine;

namespace CardboardXR.Demos.LivingRoom
{
    public static class YouTubeOverlay
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void CardboardXR_OpenYouTube(string url);

        [DllImport("__Internal")]
        static extern void CardboardXR_CloseYouTube();

        [DllImport("__Internal")]
        static extern void CardboardXR_SetYouTubeRect(float x, float y, float width, float height, bool visible);
#endif

        public static bool IsOpen { get; private set; }

        public static void Open(string embedUrl)
        {
#if UNITY_IOS && !UNITY_EDITOR
            CardboardXR_OpenYouTube(embedUrl);
#else
            Application.OpenURL(embedUrl);
#endif
            IsOpen = true;
        }

        public static void SetRect(Rect normalized, bool visible)
        {
#if UNITY_IOS && !UNITY_EDITOR
            CardboardXR_SetYouTubeRect(normalized.x, normalized.y, normalized.width, normalized.height, visible);
#endif
        }

        public static void Close()
        {
#if UNITY_IOS && !UNITY_EDITOR
            CardboardXR_CloseYouTube();
#endif
            IsOpen = false;
        }
    }
}
