using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>What is saved after every finished mission.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int cp;              // the mission to start from (2 = MAKE AIR AND WATER ... 6 = ROCKET, 7 = FLY HOME)
        public int sol;
        public string startDate;    // the real date the game started (keeps the calendar the same)
        public int stars;
        public string[] done;       // Astronaut Pass awards already given
        public float o2, health, dose;
        public int windowsMissed;
        public int cardsGold, cardsSilver; // NASA fact cards (one bit per card)
        public int parts;           // mission 6: rocket parts already built into the new rocket (one bit per part)
    }

    /// <summary>Auto-save in the browser's own storage on this device (localStorage on the web, see WebStore).
    /// Free, no account, no server, and instant. Another computer or cleared browser data = a new game.</summary>
    public static class SaveGame
    {
        // v3: the new mission order (storm, power, air+water, ice, food+night, rocket).
        // Automatic tests (-exptest, -paneltest, -stormtest, -resumetest) use their OWN slot, so they never touch the player's real save.
        static readonly string Key = IsTestRun ? "missionmars_save_test" : "missionmars_save_v3";
        static bool IsTestRun { get { foreach (var a in Environment.GetCommandLineArgs()) if (a.StartsWith("-") && (a.EndsWith("test") || a.EndsWith("shot"))) return true; return false; } }

        public static SaveData Load()
        {
            try
            {
                var json = WebStore.Get(Key); if (string.IsNullOrEmpty(json)) return null;
                var d = JsonUtility.FromJson<SaveData>(json);
                return d != null && d.cp >= 2 && d.cp <= 7 ? d : null;
            }
            catch (Exception e) { Debug.LogWarning("[Save] could not read: " + e.Message); return null; }
        }

        public static void Write(SaveData d)
        {
            try { WebStore.Set(Key, JsonUtility.ToJson(d)); ShowSaved(); }
            catch (Exception e) { Debug.LogWarning("[Save] could not write: " + e.Message); }
        }

        public static void Clear()
        {
            WebStore.Delete(Key);
        }

        // a small "GAME SAVED" note in the corner for 2 seconds
        static void ShowSaved()
        {
            if (!Game.Runner) return;
            var g = new GameObject("SavedNote", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var cv = g.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 70;
            var sc = g.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1600, 900); sc.matchWidthOrHeight = 0.5f;
            var t = UIX.Text(g.transform, "<color=#7CF29A>●</color>  GAME SAVED", 22, HC.Text, R.Bold, TextAlignmentOptions.Right);
            t.rectTransform.Set(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 150), new Vector2(320, 34));
            Game.Runner.StartCoroutine(Fade(g));
        }
        static IEnumerator Fade(GameObject g)
        {
            var cg = g.GetComponent<CanvasGroup>(); cg.blocksRaycasts = false;
            for (float t = 0; t < 2.4f; t += Time.unscaledDeltaTime) { cg.alpha = t < 0.3f ? t / 0.3f : t > 1.9f ? (2.4f - t) / 0.5f : 1; yield return null; }
            UnityEngine.Object.Destroy(g);
        }
    }
}
