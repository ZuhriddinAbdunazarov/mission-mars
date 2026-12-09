using System.Runtime.InteropServices;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Windows asks "Do you want to turn on Sticky Keys?" when SHIFT is pressed 5 times quickly, which jumps the
    /// player out of the game. While the game runs, that shortcut is switched off (the way Microsoft tells game makers to
    /// do it), and put back exactly as it was when the game closes. Only the Windows game: a browser cannot change it
    /// (there SHIFT is a one-tap run toggle, so it is pressed much less).</summary>
    public static class StickyKeys
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)]
        struct SKEYS { public uint cbSize; public uint dwFlags; }
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SystemParametersInfo(uint action, uint param, ref SKEYS v, uint winIni);
        const uint SPI_GETSTICKYKEYS = 0x003A, SPI_SETSTICKYKEYS = 0x003B;
        const uint SKF_STICKYKEYSON = 0x1, SKF_HOTKEYACTIVE = 0x4, SKF_CONFIRMHOTKEY = 0x8;
        static SKEYS saved; static bool changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            try
            {
                saved = new SKEYS { cbSize = (uint)Marshal.SizeOf(typeof(SKEYS)) };
                if (!SystemParametersInfo(SPI_GETSTICKYKEYS, saved.cbSize, ref saved, 0)) return;
                if ((saved.dwFlags & SKF_STICKYKEYSON) != 0) return; // the player uses Sticky Keys on purpose: leave it alone
                var off = saved; off.dwFlags &= ~(SKF_HOTKEYACTIVE | SKF_CONFIRMHOTKEY);
                if (SystemParametersInfo(SPI_SETSTICKYKEYS, off.cbSize, ref off, 0)) { changed = true; Application.quitting += Restore; }
            }
            catch (System.Exception e) { Debug.LogWarning("[StickyKeys] " + e.Message); }
        }
        static void Restore()
        {
            if (!changed) return;
            try { var s = saved; SystemParametersInfo(SPI_SETSTICKYKEYS, s.cbSize, ref s, 0); changed = false; } catch { }
        }
#endif
    }
}
