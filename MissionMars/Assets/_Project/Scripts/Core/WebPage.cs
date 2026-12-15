using System.Runtime.InteropServices;

namespace MissionMars
{
    /// <summary>(Dec 15) Tells the web page (Site/game.html) how far the game's start-up has got: 0..1, 1 = the title screen
    /// is ready. The page keeps its loading picture and bar on screen until then. Does nothing in the Windows build.</summary>
    public static class WebPage
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void MM_LoadStep(float p);
#endif
        public static void Step(float p)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { MM_LoadStep(p); } catch { }
#endif
        }
    }
}
