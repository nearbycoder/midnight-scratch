#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace MidnightScratch
{
    /// <summary>Browser-only calls (no-ops everywhere else).</summary>
    public static class WebBridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void MidnightToggleFullscreen();
        [DllImport("__Internal")] private static extern int MidnightIsFullscreen();
        [DllImport("__Internal")] private static extern int MidnightCanFullscreen();

        public const bool IsWeb = true;
        public static bool CanFullscreen => MidnightCanFullscreen() != 0;
        public static bool IsFullscreen => MidnightIsFullscreen() != 0;
        public static void ToggleFullscreen() => MidnightToggleFullscreen();
#else
        public const bool IsWeb = false;
        public static bool CanFullscreen => false;
        public static bool IsFullscreen => false;
        public static void ToggleFullscreen() { }
#endif
    }
}
