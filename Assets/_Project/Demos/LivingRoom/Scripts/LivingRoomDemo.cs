using System;
using System.Collections.Generic;
using CardboardXR.Demos.Video;
using CardboardXR.Hands;
using CardboardXR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Video;

namespace CardboardXR.Demos.LivingRoom
{
    [RequireComponent(typeof(VideoPlayer))]
    public class LivingRoomDemo : Demo
    {
        const float k_PanelDistance = 1.4f;
        const float k_HandPanelDistance = 0.55f;
        const float k_HandPanelSmoothTime = 0.08f;
        const int k_Entries = 4;

        [SerializeField] MediaScreen m_Screen;

        CoreServices m_Core;
        VideoPlayer m_Player;
        RenderTexture m_Texture;
        List<VideoEntry> m_Library = new();
        int m_Current = -1;
        RectTransform m_Panel;
        TMP_Text m_Title;
        TMP_Text m_Status;
        M3Button m_Play;
        readonly List<M3Button> m_Items = new();
        bool m_Shown;
        Vector3 m_PanelVelocity;

        public override void OnDemoEnter(CoreServices core)
        {
            m_Core = core;
            m_Player = GetComponent<VideoPlayer>();
            m_Player.playOnAwake = false;
            m_Player.source = VideoSource.Url;
            m_Player.renderMode = VideoRenderMode.RenderTexture;
            m_Player.audioOutputMode = VideoAudioOutputMode.Direct;
            m_Player.isLooping = true;
            m_Player.skipOnDrop = true;
            m_Player.prepareCompleted += OnPrepared;
            m_Player.errorReceived += OnError;
            m_Screen.Clicked += TogglePanel;
            BuildPanel();
            Refresh();
            ShowPanel();
        }

        public override void OnDemoExit(CoreServices core)
        {
            YouTubeOverlay.Close();
            m_Player.prepareCompleted -= OnPrepared;
            m_Player.errorReceived -= OnError;
            m_Screen.Clicked -= TogglePanel;
            m_Player.Stop();
            m_Screen.Show(null);
            ReleaseTexture();
        }

        void OnDestroy() => ReleaseTexture();

        void Update()
        {
            if (m_Play != null)
                m_Play.Icon = m_Player != null && m_Player.isPlaying ? "pause" : "play_arrow";
            if (m_Player != null && m_Player.isPrepared && m_Status != null)
                m_Status.text = $"{Clock(m_Player.time)} / {Clock(m_Player.length)}";
            if (m_Shown)
                PlaceOnHand(false);
        }

        void LateUpdate()
        {
            if (!YouTubeOverlay.IsOpen || m_Core == null)
                return;
            var camera = m_Core.Rig.PresentationCamera;
            if (m_Core.Rig.IsMono && m_Screen.TryGetNormalizedScreenRect(camera, out var rect))
                YouTubeOverlay.SetRect(rect, true);
            else
                YouTubeOverlay.SetRect(default, false);
        }

        void Refresh()
        {
            m_Library = VideoLibrary.Find(Array.Empty<string>(), out _);
            for (var i = 0; i < m_Items.Count; i++)
            {
                var visible = i < m_Library.Count;
                m_Items[i].gameObject.SetActive(visible);
                if (visible)
                    m_Items[i].Text = m_Library[i].Title;
            }
            m_Status.text = m_Library.Count == 0
                ? "Add videos to Files > CardboardXR > Videos, or copy a video/YouTube link."
                : $"{m_Library.Count} video{(m_Library.Count == 1 ? "" : "s")} available";
        }

        void Play(int index)
        {
            if (index < 0 || index >= m_Library.Count || string.IsNullOrEmpty(m_Library[index].Url))
                return;
            PlayUrl(m_Library[index].Url, m_Library[index].Title);
            m_Current = index;
        }

        void PasteLink()
        {
            var value = GUIUtility.systemCopyBuffer?.Trim();
            if (YouTubeLink.TryEmbedUrl(value, out var youtube))
            {
                m_Status.text = "Opening the official YouTube player…";
                YouTubeOverlay.Open(youtube);
                return;
            }
            if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http")
            {
                PlayUrl(uri.AbsoluteUri, uri.Host);
                return;
            }
            m_Status.text = "Clipboard is not a supported video or YouTube link.";
        }

        void PlayUrl(string url, string title)
        {
            m_Player.Stop();
            m_Player.url = url;
            m_Title.text = title;
            m_Status.text = "Loading…";
            m_Player.Prepare();
            Debug.Log($"[LivingRoom] Opening {title}");
        }

        void OnPrepared(VideoPlayer player)
        {
            var width = Mathf.Max(16, (int)player.width);
            var height = Mathf.Max(9, (int)player.height);
            if (m_Texture == null || m_Texture.width != width || m_Texture.height != height)
            {
                ReleaseTexture();
                m_Texture = new RenderTexture(width, height, 0) { name = "Living Room Video" };
            }
            player.targetTexture = m_Texture;
            m_Screen.Show(m_Texture);
            player.Play();
            m_Status.text = $"{width}×{height}";
            HidePanel();
            Debug.Log($"[LivingRoom] Playing {m_Title.text}: {width}x{height}, {Clock(player.length)}");
        }

        void OnError(VideoPlayer player, string message)
        {
            m_Status.text = $"Couldn't play: {message}";
            m_Screen.Show(null);
            ShowPanel();
            Debug.LogWarning($"[LivingRoom] Couldn't play {player.url}: {message}");
        }

        void TogglePlay()
        {
            if (!m_Player.isPrepared)
                return;
            if (m_Player.isPlaying) m_Player.Pause(); else m_Player.Play();
        }

        void Skip(double seconds)
        {
            if (m_Player.isPrepared && m_Player.canSetTime)
                m_Player.time = Math.Clamp(m_Player.time + seconds, 0, Math.Max(0, m_Player.length - 0.5));
        }

        void TogglePanel()
        {
            if (m_Shown) HidePanel(); else ShowPanel();
        }

        void ShowPanel()
        {
            m_Shown = true;
            if (!PlaceOnHand(true))
                WorldUi.PlaceInFront(m_Panel, m_Core.Head, k_PanelDistance, -12f);
            M3Fade.Show(m_Panel.gameObject);
        }

        void HidePanel()
        {
            m_Shown = false;
            M3Fade.Hide(m_Panel.gameObject);
        }

        void BuildPanel()
        {
            m_Panel = WorldUi.Panel("Living Room Media", transform, new Vector2(620f, 500f), k_HandPanelDistance);
            m_Title = M3.Text("Title", m_Panel, "Living Room TV", M3Theme.Type.TitleLarge,
                new Vector2(-40f, 210f), new Vector2(460f, 32f), alignment: TextAlignmentOptions.Left);
            M3.IconButton("Refresh", m_Panel, "refresh", M3Button.Variant.Text, new Vector2(264f, 210f), Refresh);
            for (var i = 0; i < k_Entries; i++)
            {
                var index = i;
                var item = M3.Button($"Video {i}", m_Panel, "Video", M3Button.Variant.Text,
                    new Vector2(0f, 142f - i * 58f), () => Play(index), "movie", 560f);
                m_Items.Add(item);
            }
            m_Status = M3.Text("Status", m_Panel, "", M3Theme.Type.BodyMedium, new Vector2(0f, -110f),
                new Vector2(560f, 52f), M3Theme.OnSurfaceVariant);
            M3.Button("Paste", m_Panel, "Paste video / YouTube link", M3Button.Variant.Filled,
                new Vector2(0f, -168f), PasteLink, "content_paste", 300f);
            M3.IconButton("Back", m_Panel, "replay_10", M3Button.Variant.Tonal, new Vector2(-100f, -218f), () => Skip(-10));
            m_Play = M3.IconButton("Play", m_Panel, "play_arrow", M3Button.Variant.Filled, new Vector2(0f, -218f), TogglePlay, 72f);
            M3.IconButton("Forward", m_Panel, "forward_10", M3Button.Variant.Tonal, new Vector2(100f, -218f), () => Skip(10));
        }

        bool PlaceOnHand(bool immediate)
        {
            var tracker = m_Core?.HandTracker;
            if (tracker == null || !tracker.isActiveAndEnabled || !tracker.IsTracking)
                return false;
            var palm = Vector3.zero;
            foreach (var id in HandGeometry.Palm)
                palm += tracker.Joints[id];
            palm /= HandGeometry.Palm.Length;
            var eyes = m_Core.Head.position;
            var toEyes = (eyes - palm).normalized;
            var target = palm + Vector3.up * 0.18f + toEyes * 0.08f;
            var position = immediate ? target : Vector3.SmoothDamp(m_Panel.position, target, ref m_PanelVelocity,
                k_HandPanelSmoothTime, 4f, Time.unscaledDeltaTime);
            var rotation = Quaternion.LookRotation(position - eyes, Vector3.up);
            m_Panel.SetPositionAndRotation(position, immediate
                ? rotation
                : Quaternion.Slerp(m_Panel.rotation, rotation, 1f - Mathf.Exp(-Time.unscaledDeltaTime / k_HandPanelSmoothTime)));
            return true;
        }

        void ReleaseTexture()
        {
            if (m_Texture == null)
                return;
            if (m_Player != null && m_Player.targetTexture == m_Texture)
                m_Player.targetTexture = null;
            m_Texture.Release();
            Destroy(m_Texture);
            m_Texture = null;
        }

        static string Clock(double seconds)
        {
            var total = (int)Math.Max(0, seconds);
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
