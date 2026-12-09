using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace MissionMars
{
    /// <summary>LANGUAGE: English or Russian. The game is written in English; every text is swapped for its Russian
    /// translation (Resources/Loc/ru.json) right when it is shown on screen. Texts with numbers in them
    /// ("{0} of 3") are matched as templates. The choice is saved on this device.</summary>
    public static class Loc
    {
        public static bool RU { get; private set; }
        public static event System.Action Changed;

        [System.Serializable] class Pair { public string en, ru; }
        [System.Serializable] class LocFile { public Pair[] items; }
        static Dictionary<string, string> exact, upper;
        static List<(Regex re, string ru, int holes)> patterns;
        static readonly Dictionary<string, string> cache = new Dictionary<string, string>();
        static bool started;
        static string missFile; static readonly HashSet<string> missed = new HashSet<string>(); // test: -locmiss <file> lists texts with no translation

        public static void Init()
        {
            if (started) return; started = true;
            string lang = null; var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-lang") lang = a[i + 1];
            if (lang == null) lang = WebStore.Get("lang") ?? "en";
            RU = lang == "ru";
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-locmiss") missFile = a[i + 1];
            if (RU) { Load(); AddFonts(); }
            var g = new GameObject("Loc"); Object.DontDestroyOnLoad(g); g.AddComponent<LocScanner>();
        }

        /// <summary>Switch the language (the settings button). Every text on screen changes at once.</summary>
        public static void Set(bool ru)
        {
            RU = ru;
            WebStore.Set("lang", ru ? "ru" : "en");
            if (ru) { Load(); AddFonts(); }
            cache.Clear();
            Changed?.Invoke();
        }

        static void Load()
        {
            if (exact != null) return;
            exact = new Dictionary<string, string>(); upper = new Dictionary<string, string>(); patterns = new List<(Regex, string, int)>();
            var ta = Resources.Load<TextAsset>("Loc/ru"); if (!ta) { Debug.LogWarning("[Loc] Loc/ru.json missing"); return; }
            var f = JsonUtility.FromJson<LocFile>(ta.text);
            var hole = new Regex(@"\\\{(\d+)\}");
            var tmp = new List<(Regex re, string ru, int holes, int lit)>();
            foreach (var p in f.items)
            {
                if (string.IsNullOrEmpty(p.en) || p.ru == null) continue;
                if (Regex.IsMatch(p.en, @"\{\d+\}"))
                {
                    int n = Regex.Matches(p.en, @"\{\d+\}").Count;
                    string pat = hole.Replace(Regex.Escape(p.en.Trim()), m => "(?<g" + m.Groups[1].Value + ">[\\s\\S]*?)");
                    tmp.Add((new Regex("^" + pat + "$"), p.ru.Trim(), n, Regex.Replace(p.en, @"\{\d+\}", "").Length));
                }
                else
                {
                    exact[p.en] = p.ru;
                    var t = p.en.Trim(); exact[t] = p.ru.Trim();
                    var u = t.ToUpperInvariant(); if (!upper.ContainsKey(u)) upper[u] = p.ru.Trim();
                }
            }
            tmp.Sort((x, y) => y.lit.CompareTo(x.lit)); // the most specific templates first
            foreach (var x in tmp) patterns.Add((x.re, x.ru, x.holes));
        }

        /// <summary>A verb + label prompt with its own Russian translation ("Plug the cable into|the SHELTER POWER SOCKET"),
        /// because in Russian the label changes its ending after the verb.</summary>
        public static bool Prompt(string verb, string label, out string v, out string l)
        {
            v = verb; l = label;
            if (!RU || exact == null || !exact.TryGetValue(verb + "|" + label, out var r)) return false;
            int bar = r.IndexOf('|'); if (bar < 0) return false;
            v = r.Substring(0, bar); l = r.Substring(bar + 1); return true;
        }

        /// <summary>The text in the chosen language.</summary>
        public static string T(string s)
        {
            if (!RU || string.IsNullOrEmpty(s) || exact == null) return s;
            if (cache.TryGetValue(s, out var c)) return c;
            string r;
            try { r = Translate(s, 0); } catch { r = s; }
            if (missFile != null && r == s && HasLatin(s) && !HasCyrillic(s) && s.Trim().Length > 2 && missed.Add(s)) System.IO.File.AppendAllText(missFile, s.Replace("\n", "\\n") + "\n");
            if (cache.Count > 6000) cache.Clear();
            cache[s] = r; return r;
        }

        static bool HasLatin(string s) { foreach (var ch in s) if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z')) return true; return false; }
        static bool HasCyrillic(string s) { foreach (var ch in s) if (ch >= 'Ѐ' && ch <= 'ӿ') return true; return false; }
        static bool IsUpper(string s) { foreach (var ch in s) if (char.IsLetter(ch) && char.IsLower(ch)) return false; return true; }

        static string Translate(string s, int depth)
        {
            if (exact.TryGetValue(s, out var r)) return r;
            if (!HasLatin(s) || depth > 4) return s;
            string t = s.Trim();
            if (t.Length != s.Length && t.Length > 0)
            {   // keep the spaces around it
                int a = s.IndexOf(t, System.StringComparison.Ordinal);
                var tt = Translate(t, depth);
                return tt == t ? s : s.Substring(0, a) + tt + s.Substring(a + t.Length);
            }
            if (exact.TryGetValue(t, out r)) return r;
            if (!HasCyrillic(t) && upper.TryGetValue(t.ToUpperInvariant(), out r)) return IsUpper(t) ? UpperKeepTags(r) : r;
            foreach (var p in patterns)
            {
                var m = p.re.Match(t); if (!m.Success) continue;
                var outp = p.ru;
                for (int i = 0; i < p.holes; i++)
                {
                    var g = m.Groups["g" + i]; if (!g.Success) continue;
                    outp = outp.Replace("{" + i + "}", Value(g.Value, depth));
                }
                return outp;
            }
            if (t.IndexOf('\n') >= 0)
            {   // several lines: each line on its own
                var lines = t.Split('\n'); bool any = false;
                for (int i = 0; i < lines.Length; i++) { var x = Translate(lines[i], depth + 1); if (x != lines[i]) { any = true; lines[i] = x; } }
                if (any) return string.Join("\n", lines);
            }
            return s;
        }

        /// <summary>A value put into a template: names are translated too, numbers stay, months become Russian.</summary>
        static string Value(string v, int depth)
        {
            if (v.Length == 0 || !HasLatin(v)) return v;
            var x = Translate(v, depth + 1);
            return Months(x);
        }
        static readonly string[,] months = {
            { "January", "января" }, { "February", "февраля" }, { "March", "марта" }, { "April", "апреля" }, { "May", "мая" }, { "June", "июня" },
            { "July", "июля" }, { "August", "августа" }, { "September", "сентября" }, { "October", "октября" }, { "November", "ноября" }, { "December", "декабря" },
            { "JAN", "ЯНВ" }, { "FEB", "ФЕВ" }, { "MAR", "МАР" }, { "APR", "АПР" }, { "MAY", "МАЯ" }, { "JUN", "ИЮН" },
            { "JUL", "ИЮЛ" }, { "AUG", "АВГ" }, { "SEP", "СЕН" }, { "OCT", "ОКТ" }, { "NOV", "НОЯ" }, { "DEC", "ДЕК" },
            { "Jan", "янв" }, { "Feb", "фев" }, { "Mar", "мар" }, { "Apr", "апр" }, { "Jun", "июн" },
            { "Jul", "июл" }, { "Aug", "авг" }, { "Sep", "сен" }, { "Oct", "окт" }, { "Nov", "ноя" }, { "Dec", "дек" } };
        static string Months(string s)
        {
            if (!HasLatin(s)) return s;
            for (int i = 0; i < months.GetLength(0); i++) s = Regex.Replace(s, @"\b" + months[i, 0] + @"\b", months[i, 1]);
            return s;
        }
        static string UpperKeepTags(string s)
        {
            var sb = new StringBuilder(s.Length); bool tag = false;
            foreach (var ch in s) { if (ch == '<') tag = true; sb.Append(tag ? ch : char.ToUpperInvariant(ch)); if (ch == '>') tag = false; }
            return sb.ToString();
        }

        // ---- fonts with Russian letters: our fonts have none, so these fill in the missing letters
        static bool fontsDone;
        static void AddFonts()
        {
            if (fontsDone) return; fontsDone = true;
            TMP_FontAsset Dyn(string n)
            {
                var f = Resources.Load<Font>("Fonts/Cyr/" + n); if (!f) { Debug.LogWarning("[Loc] font missing " + n); return null; }
                return TMP_FontAsset.CreateFontAsset(f, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            }
            var title = Dyn("RussoOne-Regular"); var bold = Dyn("PT_Sans-Web-Bold"); var reg = Dyn("PT_Sans-Web-Regular"); var mono = Dyn("PTM55FT");
            void Add(TMP_FontAsset main, TMP_FontAsset fb)
            {
                if (!main || !fb) return;
                if (main.fallbackFontAssetTable == null) main.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!main.fallbackFontAssetTable.Contains(fb)) main.fallbackFontAssetTable.Insert(0, fb);
            }
            Add(R.Title, title); Add(R.Bold, bold); Add(R.Kid, bold); Add(R.Body, reg); Add(R.KidBody, reg); Add(R.Book, reg); Add(R.Mono, mono);
            var lib = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"); Add(lib, reg);
        }
    }

    /// <summary>On every text: when the game writes a new English text, show its translation instead.</summary>
    public class LocText : MonoBehaviour
    {
        TMP_Text t; string src, shown;
        void Awake() { t = GetComponent<TMP_Text>(); Loc.Changed += Refresh; }
        void OnDestroy() { Loc.Changed -= Refresh; }
        void Refresh() { if (!t || src == null) return; shown = Loc.T(src); t.text = shown; }
        void LateUpdate()
        {
            if (!t) return;
            var cur = t.text;
            if (ReferenceEquals(cur, shown) || cur == shown) return;
            src = cur; shown = cur;
            if (!Loc.RU) return;
            var tr = Loc.T(cur);
            if (!ReferenceEquals(tr, cur) && tr != cur) { shown = tr; FitBig(cur, tr); t.text = tr; }
        }
        /// <summary>Russian words are longer: a BIG title that would now wrap onto 2 lines shrinks to fit on one line instead.</summary>
        void FitBig(string en, string ru)
        {
            if (t.enableAutoSizing || t.fontSize < 40 || ru.Length <= en.Length || ru.IndexOf('\n') >= 0) return;
            float size = t.fontSize; t.enableWordWrapping = false; t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.45f;
        }
    }

    /// <summary>Gives every text in the game (screens, signs in the world) a LocText, also the ones made later.</summary>
    public class LocScanner : MonoBehaviour
    {
        float next;
        void Update()
        {
            if (!Loc.RU || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;
            foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!t.GetComponent<LocText>()) t.gameObject.AddComponent<LocText>();
        }
    }
}
