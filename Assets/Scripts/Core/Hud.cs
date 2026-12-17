using UnityEngine;

namespace OfficeSupply
{
    /// <summary>Minimal on-screen controls panel. Press H to hide/show.</summary>
    public class Hud : MonoBehaviour
    {
        bool show = true;
        GUIStyle style;

        void Update()
        {
            if (GameInput.ToggleHelpPressed) show = !show;
        }

        void OnGUI()
        {
            if (!show) return;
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
            const string text =
                "<b>OFFICE SUPPLY CO.</b>\n" +
                "WASD  move\n" +
                "Shift  run\n" +
                "Space  jump\n" +
                "Mouse  look   ·   Scroll  zoom\n" +
                "E  get in / out of the car\n" +
                "Esc  free cursor   ·   Click  recapture\n" +
                "H  hide this panel";
            GUI.Box(new Rect(12, 12, 290, 170), text, style);
        }
    }
}
