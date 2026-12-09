using UnityEngine;

namespace MissionMars
{
    /// <summary>How NOVA feels while she talks: it changes her EYES and her HEAD after her animation has played
    /// (LateUpdate), so kids can see it. Happy = smiling squeezed eyes and a little bounce, Wow = big round eyes,
    /// Sad = sleepy eyes and the head down, Brave = a firm look and the head up.</summary>
    public class NovaMood : MonoBehaviour
    {
        public enum Kind { Talk, Happy, Wow, Sad, Brave }
        public Kind Mood;
        /// <summary>The camera's right side (the head nods around it).</summary>
        public Vector3 CamRight = Vector3.right;
        Transform[] eyes; Vector3[] eye0; Transform head;
        Vector3 eyeK = Vector3.one; float tilt, roll;

        void Start()
        {
            var list = new System.Collections.Generic.List<Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Eye" || t.name == "Eye.L" || t.name == "Eye.R") list.Add(t);
                else if (t.name == "Head") head = t;
            }
            eyes = list.ToArray(); eye0 = new Vector3[eyes.Length];
            for (int i = 0; i < eyes.Length; i++) eye0[i] = eyes[i].localScale;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            Vector3 k; float wantTilt, wantRoll;
            switch (Mood)
            {
                case Kind.Happy: k = new Vector3(1.12f, 0.5f, 1f); wantTilt = 6; wantRoll = Mathf.Sin(t * 3f) * 9f; break;
                case Kind.Wow: k = new Vector3(1.3f, 1.9f, 1.2f); wantTilt = 10; wantRoll = 0; break;
                case Kind.Sad: k = new Vector3(0.95f, 0.45f, 1f); wantTilt = -18; wantRoll = 7; break;
                case Kind.Brave: k = new Vector3(1.05f, 0.72f, 1f); wantTilt = 9; wantRoll = 0; break;
                default: k = Vector3.one; wantTilt = 0; wantRoll = 0; break;
            }
            if (Mathf.Repeat(t, 3.7f) < 0.12f) k.y *= 0.15f; // a blink now and then
            float a = 1 - Mathf.Exp(-dt * 8f);
            eyeK = Vector3.Lerp(eyeK, k, a); tilt = Mathf.Lerp(tilt, wantTilt, a); roll = Mathf.Lerp(roll, wantRoll, a);
            for (int i = 0; i < eyes.Length; i++) if (eyes[i]) eyes[i].localScale = Vector3.Scale(eye0[i], eyeK);
            if (head)
            {
                var fwd = Vector3.Cross(CamRight, Vector3.up);
                head.rotation = Quaternion.AngleAxis(roll, fwd) * Quaternion.AngleAxis(tilt, CamRight) * head.rotation;
            }
        }
    }
}
