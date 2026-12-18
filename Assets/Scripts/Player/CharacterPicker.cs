using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// The screen at the start of the game for choosing who to play as, from the models in Resources/Characters.
    /// The camera turns to face the player, who changes as you flick through. Also opened from the multiplayer panel.
    /// </summary>
    public class CharacterPicker : MonoBehaviour
    {
        const string Key = "Character";

        static readonly (string file, string name)[] Everyone =
        {
            ("Suit", "The Suit"), ("Casual", "Hoodie"), ("Casual2", "T-shirt"), ("Worker", "Builder"), ("Punk", "Punk"),
            ("Farmer", "Farmer"), ("Beach", "Beachgoer"), ("King", "King"), ("Swat", "Riot Officer"), ("Adventurer", "Explorer"),
            ("Spacesuit", "Astronaut"),
        };

        static CharacterPicker instance;

        public static bool IsOpen => instance != null && instance.open;
        /// <summary>The model this player is wearing.</summary>
        public static string Chosen { get; private set; } = "Suit";

        readonly List<(string file, string name)> choices = new List<(string, string)>();
        VehicleControl control;
        bool open;
        int at, closeFrame;
        float lastStep;
        GUIStyle title, hint, button;

        public static void Begin(VehicleControl vehicles)
        {
            var picker = new GameObject("Character picker").AddComponent<CharacterPicker>();
            picker.control = vehicles;
            picker.choices.AddRange(Everyone.Where(e => Resources.Load<GameObject>("Characters/" + e.file) != null));
            instance = picker;
            Chosen = "Suit";
            if (picker.choices.Count == 0) return;                      // no models: stay as the built-in man
            string saved = PlayerPrefs.GetString(Key, "Suit");
            picker.at = Mathf.Max(0, picker.choices.FindIndex(c => c.file == saved));
            if (saved != "Suit" || vehicles.player.GetComponent<ReadyMadeBody>() == null) picker.Wear();
            Open();
        }

        public static bool CanOpen => instance != null && !instance.open && instance.choices.Count > 1 && VehicleControl.Current == null && !Health.Dead;

        public static void Open()
        {
            if (!CanOpen) return;
            instance.open = true;
            instance.closeFrame = 0;
            GameInput.Blocked = true;
            instance.control.followCamera.enabled = false;
            instance.FaceOpenSpace();
        }

        public static bool Exists(string file) => Everyone.Any(e => e.file == file);

        /// <summary>Dresses a player in a model. Nothing changes if it can't be used.</summary>
        public static bool Wear(GameObject player, string file)
        {
            var animator = player.GetComponent<WalkAnimator>();
            if (!Exists(file) || !ReadyMadeBody.Fit(player, animator, file)) return false;
            Shapes.SetLayerRecursive(player, 2);
            return true;
        }

        void Wear()
        {
            if (Wear(control.player, choices[at].file)) Chosen = choices[at].file;
        }

        /// <summary>Turns the player towards whichever way has the most room for the camera.</summary>
        void FaceOpenSpace()
        {
            var t = control.player.transform;
            float best = -1f, yaw = t.eulerAngles.y;
            for (int i = 0; i < 8; i++)
            {
                float turn = t.eulerAngles.y + i * 45f;
                float room = Room(Quaternion.Euler(0f, turn, 0f) * Vector3.forward);
                if (room > best + 0.1f) { best = room; yaw = turn; }
            }
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        float Room(Vector3 way)
            => Physics.SphereCast(control.player.transform.position + Vector3.up, 0.2f, way, out var hit, 3.4f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore)
                ? hit.distance : 3.4f;

        void Update()
        {
            if (!open) return;
            // The game only hears the keys again a frame after Space or a click chose someone, so they don't also jump or fire
            if (closeFrame > 0) { if (Time.frameCount > closeFrame) Close(); return; }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            float step = GameInput.MenuStep;
            if (Mathf.Abs(step) > 0.6f && Mathf.Abs(lastStep) <= 0.6f) Flick(step > 0f ? 1 : -1);
            lastStep = step;
            if (GameInput.MenuConfirmPressed) closeFrame = Time.frameCount;
        }

        void Flick(int by)
        {
            at = (at + by + choices.Count) % choices.Count;
            Wear();
        }

        void Close()
        {
            open = false;
            PlayerPrefs.SetString(Key, Chosen);
            GameInput.Blocked = false;
            control.followCamera.enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (Multiplayer.Instance != null) Multiplayer.Instance.TellLook();
        }

        void LateUpdate()
        {
            if (!open) return;
            var t = control.player.transform;
            Vector3 middle = t.position + Vector3.up * 0.8f;
            float distance = Mathf.Max(1.2f, Room(t.forward) - 0.1f);
            Vector3 from = middle + t.forward * distance + Vector3.up * 0.25f;
            control.followCamera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(middle - from));
        }

        void OnGUI()
        {
            if (!open) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                title.normal.textColor = Color.white;
                hint = new GUIStyle(title) { fontSize = 15, fontStyle = FontStyle.Normal };
                button = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
            }
            float cx = Screen.width / 2f, bottom = Screen.height;
            Say(new Rect(cx - 300f, 24f, 600f, 46f), "Choose your character", title);
            Say(new Rect(cx - 200f, bottom - 170f, 400f, 46f), choices[at].name, title);
            GUI.enabled = closeFrame == 0;
            if (GUI.Button(new Rect(cx - 270f, bottom - 170f, 60f, 46f), "<", button)) Flick(-1);
            if (GUI.Button(new Rect(cx + 210f, bottom - 170f, 60f, 46f), ">", button)) Flick(1);
            if (GUI.Button(new Rect(cx - 90f, bottom - 112f, 180f, 46f), "Play", button)) closeFrame = Time.frameCount;
            GUI.enabled = true;
            string keys = GameInput.Button("A / D  choose   ·   Space  play", "Left stick  choose   ·   A  play", "Left stick  choose   ·   Cross  play");
            Say(new Rect(cx - 300f, bottom - 58f, 600f, 26f), $"{at + 1} of {choices.Count}   ·   {keys}", hint);
        }

        /// <summary>A label with a shadow, readable over anything.</summary>
        public static void Say(Rect where, string text, GUIStyle style)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, old.a * 0.8f);
            GUI.Label(new Rect(where.x + 2f, where.y + 2f, where.width, where.height), text, style);
            GUI.color = old;
            GUI.Label(where, text, style);
        }
    }
}
