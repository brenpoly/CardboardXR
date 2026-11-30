using System;

namespace CardboardXR.Stereo
{
    // Screen-space status shown while DemoManager fades and changes additive scenes. It remains
    // readable over the black fade so an intentional transition is not mistaken for a dead display.
    public static class TransitionNotice
    {
        public static event Action<string> Changed;
        public static string Current { get; private set; }

        public static void Show(string title)
        {
            Current = $"Loading {title}…";
            Changed?.Invoke(Current);
        }

        public static void Hide()
        {
            Current = null;
            Changed?.Invoke(null);
        }
    }
}
