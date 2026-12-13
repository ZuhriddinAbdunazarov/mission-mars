using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>The rover's BATTERY meter (bottom right), shown while you drive or the rover charges.
    /// Everything else on the screen stays the same as on foot.</summary>
    public class RoverDash : MonoBehaviour
    {
        static readonly Color Glass = new Color(.075f, .065f, .06f, .82f);
        RectTransform safeArea;
        Image meter, bolt, fill;
        TextMeshProUGUI percent, meterTitle;
        float labelT;

        public static RoverDash Create(Transform root)
        {
            var area = UIX.Go("RoverDash", root).RT();
            area.Fill();
            var dash = area.gameObject.AddComponent<RoverDash>();
            dash.safeArea = area;
            dash.Build();
            return dash;
        }

        void Build()
        {
            var right = new Vector2(1, 0);
            meter = UIX.Img(safeArea, "RoverBattery", Glass, UISprites.Round);
            meter.rectTransform.At(right, new Vector2(-52, 64), new Vector2(430, 128));
            meter.color = SK.Navy; meter.pixelsPerUnitMultiplier = 1.3f; SK.Edge(meter.transform).pixelsPerUnitMultiplier = 1.3f; // (design sheet)
            bolt = UIX.Img(meter.transform, "Bolt", HC.Green, Icons.Get("power"));
            bolt.rectTransform.At(Vector2.zero, new Vector2(23, 63), new Vector2(38, 44));
            var title = meterTitle = UIX.Text(meter.transform, "BATTERY", 26, SK.Cyan, R.Bold, TextAlignmentOptions.MidlineLeft); title.characterSpacing = 4;
            title.rectTransform.At(Vector2.zero, new Vector2(76, 64), new Vector2(200, 44));
            title.enableWordWrapping = false; title.enableAutoSizing = true; title.fontSizeMin = 15; title.fontSizeMax = 26;
            percent = UIX.Text(meter.transform, "", 46, Color.white, R.Bold, TextAlignmentOptions.MidlineRight);
            percent.rectTransform.At(right, new Vector2(-24, 56), new Vector2(140, 56));
            var track = UIX.Img(meter.transform, "Track", SK.SwitchOff, UISprites.Round); track.pixelsPerUnitMultiplier = 22f / 12f;
            track.rectTransform.At(Vector2.zero, new Vector2(24, 22), new Vector2(382, 24));
            fill = UIX.Img(track.transform, "Charge", HC.Green, UISprites.Round); fill.pixelsPerUnitMultiplier = 22f / 12f;
            fill.rectTransform.Set(Vector2.zero, Vector2.one, new Vector2(0, .5f), Vector2.zero, Vector2.zero);
            meter.gameObject.SetActive(false);
        }

        /// <summary>The driving keys: W A S D or the arrow keys (SHIFT = turbo).</summary>
        public static bool Held(KeyCode key)
        {
            KeyCode alternate;
            switch (key)
            {
                case KeyCode.W: alternate = KeyCode.UpArrow; break;
                case KeyCode.S: alternate = KeyCode.DownArrow; break;
                case KeyCode.A: alternate = KeyCode.LeftArrow; break;
                case KeyCode.D: alternate = KeyCode.RightArrow; break;
                case KeyCode.LeftShift: alternate = KeyCode.RightShift; break;
                default: return false;
            }
            return Input.GetKey(key) || Input.GetKey(alternate);
        }

        void Update()
        {
            var rv = MarsWorld.TheRover;
            bool visible = rv && Game.Hud && Game.Hud.Visible && !Game.InMenu &&
                           !Game.Paused && !UIState.Modal && !UIState.Cinematic;
            bool driving = visible && rv.Driving;
            bool batteryVisible = visible && (driving || (ChargePad.I && ChargePad.I.Charging));
            if (meter.gameObject.activeSelf != batteryVisible) meter.gameObject.SetActive(batteryVisible);
            if (!batteryVisible) return;

            Rect safe = Screen.safeArea;
            safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            float charge = Mathf.Clamp(rv.Battery, 0, 100);
            fill.rectTransform.anchorMax = new Vector2(charge / 100, 1);
            fill.color = bolt.color = charge > 50 ? HC.Green : charge > 25 ? HC.Amber : HC.Red;
            percent.SetText("{0}%", Mathf.Round(charge));
            if (Time.unscaledTime > labelT)
            {   // charging: how long until full. Empty: crawl to the charger.
                labelT = Time.unscaledTime + 0.25f;
                var pad = ChargePad.I;
                meterTitle.text = pad && pad.Charging ? "FULL IN " + ChargePad.Clock(pad.SecondsToFull(rv.Battery)) : charge <= 0f ? "EMPTY: CRAWL" : "BATTERY";
            }
        }
    }
}
