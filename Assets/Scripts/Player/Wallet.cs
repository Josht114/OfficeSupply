using UnityEngine;

namespace OfficeSupply
{
    /// <summary>The player's money, shown at the top right, and short messages about what they've just got.</summary>
    public class Wallet : MonoBehaviour
    {
        const int ToStartWith = 200;

        public static Wallet Instance { get; private set; }

        public int Money { get; private set; } = ToStartWith;

        float shown = ToStartWith, sayUntil;
        string words = "";
        Color colour;
        AudioSource voice;
        AudioClip chime, till, refuse;
        GUIStyle digits, saying;

        public static void Begin()
        {
            var w = new GameObject("Wallet").AddComponent<Wallet>();
            Instance = w;
            w.voice = w.gameObject.AddComponent<AudioSource>();
            w.voice.spatialBlend = 0f;
            w.chime = Notes("Pickup", 0.09f, 660f, 880f, 1320f);
            w.till = Notes("Till", 0.07f, 1180f, 1570f, 1570f);
            w.refuse = Notes("Refused", 0.12f, 220f, 165f);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static AudioClip Notes(string name, float each, params float[] pitches)
        {
            const int rate = 44100;
            int step = (int)(each * rate), n = step * pitches.Length + rate / 5;
            var data = new float[n];
            for (int k = 0; k < pitches.Length; k++)
                for (int i = k * step; i < n; i++)
                {
                    float t = (i - k * step) / (float)rate;
                    float envelope = Mathf.Exp(-t * 14f) * Mathf.Clamp01(t * 400f);
                    data[i] += (Mathf.Sin(t * pitches[k] * 2f * Mathf.PI) + 0.3f * Mathf.Sin(t * pitches[k] * 4f * Mathf.PI)) * envelope * 0.22f;
                }
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Say(string text, Color inColour)
        {
            words = text;
            colour = inColour;
            sayUntil = Time.time + 2.6f;
        }

        /// <summary>Something has been picked up off the street.</summary>
        public void Found(string what, Color inColour)
        {
            Say(what, inColour);
            voice.PlayOneShot(chime, 0.8f);
        }

        public void Add(int amount) => Money = Mathf.Min(99999999, Money + amount);

        /// <summary>Pays for something. False if there isn't enough.</summary>
        public bool Spend(int amount)
        {
            if (amount > Money) { Refuse(); return false; }
            Money -= amount;
            voice.PlayOneShot(till, 0.8f);
            return true;
        }

        public void Refuse() => voice.PlayOneShot(refuse, 0.7f);

        void Update() => shown = Mathf.MoveTowards(shown, Money, Mathf.Max(150f, Mathf.Abs(Money - shown) * 5f) * Time.deltaTime);

        void OnGUI()
        {
            if (CharacterPicker.IsOpen) return;
            if (digits == null)
            {
                digits = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
                digits.normal.textColor = new Color(0.3f, 0.9f, 0.45f);
                saying = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.BoldAndItalic, alignment = TextAnchor.MiddleCenter };
                saying.normal.textColor = Color.white;
            }
            CharacterPicker.Say(new Rect(Screen.width - 260f, 34f, 248f, 38f), "$" + Mathf.RoundToInt(shown).ToString("00000000"), digits);
            float left = sayUntil - Time.time;
            if (left <= 0f) return;
            var old = GUI.color;
            GUI.color = new Color(colour.r, colour.g, colour.b, Mathf.Clamp01(left * 2f));
            CharacterPicker.Say(new Rect(Screen.width / 2f - 350f, Screen.height * 0.2f, 700f, 44f), words, saying);
            GUI.color = old;
        }
    }
}
