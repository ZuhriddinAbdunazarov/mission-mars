using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MissionMars
{
    /// <summary>Plays the animations of NOVA's 3D model (orbit_guide: Idle, Wave, Explain, Listen, React_Surprised,
    /// Mars_Briefing) with soft blends. Loop() sets what she does all the time, Once() plays one clip and goes back.
    /// Unscaled: for the copy in NovaTalk, which keeps moving while the game is stopped.</summary>
    public class NovaRig : MonoBehaviour
    {
        public bool Unscaled;
        static AnimationClip[] clips;
        PlayableGraph graph; AnimationMixerPlayable mix; float[] w;
        int cur = -1; string loopName = "Idle", want = "Idle"; float hold;

        public static AnimationClip[] Clips() => clips ??= Resources.LoadAll<AnimationClip>("Paid/Models/orbit_guide");

        int Find(string n)
        {
            var cs = Clips();
            for (int i = 0; i < cs.Length; i++) if (cs[i].name == n || cs[i].name.EndsWith(n, System.StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        void Start()
        {
            var cs = Clips();
            if (cs.Length == 0) { Debug.LogWarning("[NovaRig] no animation clips"); enabled = false; return; }
            var an = GetComponent<Animator>(); if (!an) an = gameObject.AddComponent<Animator>();
            an.runtimeAnimatorController = null; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("NOVA");
            graph.SetTimeUpdateMode(Unscaled ? DirectorUpdateMode.UnscaledGameTime : DirectorUpdateMode.GameTime);
            mix = AnimationMixerPlayable.Create(graph, cs.Length); w = new float[cs.Length];
            for (int i = 0; i < cs.Length; i++) graph.Connect(AnimationClipPlayable.Create(graph, cs[i]), 0, mix, i);
            AnimationPlayableOutput.Create(graph, "NOVA", an).SetSourcePlayable(mix);
            Switch(want, true);
            graph.Play();
        }

        void Switch(string n, bool snap = false)
        {
            want = n; if (!mix.IsValid()) return;
            int i = Find(n); if (i < 0 || i == cur) return;
            cur = i; mix.GetInput(i).SetTime(0);
            if (snap) for (int k = 0; k < w.Length; k++) w[k] = k == i ? 1 : 0;
        }

        /// <summary>What she does all the time (Idle, Explain while talking...).</summary>
        public void Loop(string n) { loopName = n; if (hold <= 0) Switch(n); }
        /// <summary>One clip (Wave, React_Surprised), then back to the loop.</summary>
        public void Once(string n)
        {
            int i = Find(n); if (i < 0) return;
            hold = Clips()[i].length; cur = -1; Switch(n);
        }

        void Update()
        {
            if (!mix.IsValid()) return;
            float dt = Unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            if (hold > 0 && (hold -= dt) <= 0) Switch(loopName);
            var cs = Clips();
            for (int i = 0; i < w.Length; i++)
            {
                w[i] = Mathf.MoveTowards(w[i], i == cur ? 1 : 0, dt / 0.25f);
                mix.SetInputWeight(i, w[i]);
                var p = mix.GetInput(i); float len = cs[i].length;
                if (len > 0 && p.GetTime() > len) p.SetTime(p.GetTime() % len); // the loops go round
            }
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
