using System.Runtime.InteropServices;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Small text values kept on this device: the saved game, the language.
    /// In the browser they go straight into localStorage (Plugins/WebGL/WebStore.jslib), so closing the tab
    /// never loses them; PlayerPrefs keeps a second copy (and is the only store in the Windows build).</summary>
    public static class WebStore
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int MM_StoreSet(string k, string v);
        [DllImport("__Internal")] static extern string MM_StoreGet(string k);
        [DllImport("__Internal")] static extern void MM_StoreDel(string k);
#endif

        public static void Set(string k, string v)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { if (MM_StoreSet(k, v) == 0) Debug.LogWarning("[Store] localStorage refused " + k); } catch (System.Exception e) { Debug.LogWarning("[Store] " + e.Message); }
#endif
            try { PlayerPrefs.SetString(k, v); PlayerPrefs.Save(); } catch { }
        }

        public static string Get(string k)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { var s = MM_StoreGet(k); if (!string.IsNullOrEmpty(s)) return s; } catch { }
#endif
            try { return PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null; } catch { return null; }
        }

        public static void Delete(string k)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { MM_StoreDel(k); } catch { }
#endif
            try { PlayerPrefs.DeleteKey(k); PlayerPrefs.Save(); } catch { }
        }
    }
}
