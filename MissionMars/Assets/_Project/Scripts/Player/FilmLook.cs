using UnityEngine;

namespace MissionMars
{
    /// <summary>Look around in a FILM with the mouse (Dec 2026: "I should freely turn around whenever I like").
    /// The film still moves its camera; the mouse adds a turn on top of it (all the way round, and up and down).
    /// When you stop moving the mouse for a moment, the view slowly swings back to where the film is looking,
    /// so you never miss the story.</summary>
    [DefaultExecutionOrder(1000)] // after the film has placed the camera this frame
    public class FilmLook : MonoBehaviour
    {
        float yaw, pitch, idle = 99f;
        Quaternion baseRot, applied; bool has;

        /// <summary>Puts the look-around on this camera (once).</summary>
        /// (Dec 14 2026, the user: "during films and intro films I shouldn't turn 360") switched OFF: films stay as filmed.
        public static bool Enabled = false;
        public static void On(Camera c) { if (Enabled && c && !c.GetComponent<FilmLook>()) c.gameObject.AddComponent<FilmLook>(); }

        void LateUpdate()
        {
            var t = transform;
            // the film moved the camera itself this frame: that is the new "straight ahead"
            if (!has || Quaternion.Angle(t.rotation, applied) > 0.01f) { baseRot = t.rotation; has = true; }
            bool active = UIState.Cinematic && !Game.InMenu && !Game.Paused && Application.isFocused && !D_Intro.Playing; // (not in the opening film: it stays as filmed)
            if (active)
            {
                float mx = Mathf.Clamp(Input.GetAxisRaw("Mouse X") * PlayerController.Sensitivity, -25, 25);
                float my = Mathf.Clamp(Input.GetAxisRaw("Mouse Y") * PlayerController.Sensitivity, -25, 25);
                if (Mathf.Abs(mx) + Mathf.Abs(my) > 0.02f) idle = 0; else idle += Time.unscaledDeltaTime;
                yaw = Mathf.Repeat(yaw + mx + 180f, 360f) - 180f;
                pitch = Mathf.Clamp(pitch - my, -70f, 70f);
            }
            else idle = 99f;
            if (idle > 1.5f)
            {   // let go of the mouse: swing gently back to the film's view
                float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 1.8f);
                yaw = Mathf.LerpAngle(yaw, 0, k); pitch = Mathf.Lerp(pitch, 0, k);
            }
            applied = Mathf.Abs(yaw) + Mathf.Abs(pitch) < 0.01f ? baseRot : baseRot * Quaternion.Euler(pitch, yaw, 0);
            t.rotation = applied;
        }
    }
}
