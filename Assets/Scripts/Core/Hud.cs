using UnityEngine;

namespace OfficeSupply
{
    /// <summary>Minimal on-screen controls panel. Press H (or Menu on a gamepad) to hide/show.</summary>
    public class Hud : MonoBehaviour
    {
        const string KeyText =
            "<b>OFFICE SUPPLY CO.</b>\n" +
            "WASD  move\n" +
            "Shift  run\n" +
            "Space  jump   ·   J  jetpack, then hold Space to fly\n" +
            "Mouse  look   ·   Scroll  zoom   ·   C  first / third person\n" +
            "E  ride or drive the nearest vehicle / get off   ·   buy from a vendor\n" +
            "G  draw / holster gun   ·   1–9 or Q  choose gun\n" +
            "V  melee weapon, again for the next   ·   Click  swing\n" +
            "Click  fire   ·   Right-click  aim   ·   R  reload\n" +
            "Esc  free cursor   ·   Click  recapture\n" +
            "M  play with friends   ·   H  hide this panel   ·   F3  frame rate";

        static string PadText()
        {
            string B(string xbox, string playStation) => GameInput.Button("", xbox, playStation);
            return "<b>OFFICE SUPPLY CO.</b>\n" +
                "Left stick  move   ·   click it to run\n" +
                "Right stick  look   ·   D-pad up/down  zoom   ·   D-pad left  first / third person\n" +
                $"{B("A", "Cross")}  jump   ·   click right stick  jetpack, then hold {B("A", "Cross")}\n" +
                $"{B("Y", "Triangle")}  ride, drive or get off   ·   buy from a vendor\n" +
                $"{B("B", "Circle")}  draw / holster gun\n" +
                $"{B("LB / RB", "L1 / R1")}  choose gun   ·   D-pad right  melee weapon\n" +
                $"{B("RT", "R2")}  fire   ·   {B("LT", "L2")}  aim   ·   {B("X", "Square")}  reload\n" +
                $"{B("RT / LT", "R2 / L2")}  accelerate / brake in vehicles\n" +
                $"{B("View", "Create")}  play with friends   ·   {B("Menu", "Options")}  hide this panel";
        }

        bool show = true;
        GUIStyle style;

        void Update()
        {
            if (GameInput.ToggleHelpPressed) show = !show;
        }

        void OnGUI()
        {
            if (!show || CharacterPicker.IsOpen) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontSize = 14,
                    padding = new RectOffset(12, 12, 10, 10),
                    richText = true,
                };
            }
            string text = GameInput.UsingPad ? PadText() : KeyText;
            GUI.Box(new Rect(12, 12, 510, 228), text, style);
        }
    }
}
