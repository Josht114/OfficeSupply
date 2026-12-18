using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// A jetpack on the player's back. J (right stick click) puts it on or takes it off; with it on, holding jump in the
    /// air flies. The fuel lasts about eight seconds and fills up again on the ground. <see cref="PlayerController"/>
    /// does the moving. For other players it only shows what they reported.
    /// </summary>
    public class Jetpack : MonoBehaviour
    {
        public const string ModelName = "Jetpack";
        const float Seconds = 8f, RefillSeconds = 2.5f;

        public bool Worn { get; private set; }
        public bool Thrusting { get; private set; }
        public bool Remote { get; set; }
        public float Fuel { get; private set; } = 1f;

        GameObject model;
        readonly ParticleSystem[] jets = new ParticleSystem[2];
        AudioSource roar;
        bool spent;
        GUIStyle style;

        public void Show(bool worn, bool thrusting)
        {
            if (worn && model == null) Build();
            Worn = worn;
            Thrusting = worn && thrusting;
            if (model != null && model.activeSelf != worn) model.SetActive(worn);
            foreach (var j in jets) Flames.Run(j, Thrusting);
            if (roar != null && roar.isPlaying != Thrusting) { if (Thrusting) roar.Play(); else roar.Stop(); }
        }

        /// <summary>Called every frame by the controller. Returns true while it's pushing.</summary>
        public bool Tick(bool grounded, bool wantsToFly, float dt)
        {
            if (GameInput.JetpackPressed) Show(!Worn, false);
            if (grounded) Fuel = Mathf.Min(1f, Fuel + dt / RefillSeconds);
            if (!wantsToFly) spent = false;
            bool fly = Worn && wantsToFly && !spent && Fuel > 0f;
            if (fly)
            {
                Fuel -= dt / Seconds;
                if (Fuel <= 0f) { Fuel = 0f; spent = true; }        // press again once there's some more
            }
            if (fly != Thrusting) Show(Worn, fly);
            return fly;
        }

        void OnDisable() { if (!Remote) Stop(); }

        /// <summary>Cuts the engine (getting into a vehicle).</summary>
        public void Stop() { if (Thrusting) Show(Worn, false); }

        void Build()
        {
            // Made through Create rather than the shared palette, so playing never writes material assets
            Material Mat(string name, Color c, float smooth, float metal)
                => Palette.Create(name, new Palette.Spec { color = c, smoothness = smooth, metallic = metal, emission = Color.black });
            var tank = Mat("JetTank", new Color(0.85f, 0.33f, 0.08f), 0.6f, 0.2f);
            var metal = Mat("JetMetal", new Color(0.55f, 0.57f, 0.6f), 0.7f, 0.8f);
            var dark = Mat("JetDark", new Color(0.08f, 0.08f, 0.09f), 0.4f, 0.1f);

            var torso = GetComponent<WalkAnimator>().torso;
            var g = Shapes.Group(torso, ModelName, new Vector3(0f, 0.28f, -0.25f));
            model = g.gameObject;
            Shapes.Box(g, "Frame", new Vector3(0f, 0.02f, 0.05f), new Vector3(0.24f, 0.36f, 0.06f), dark, false);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.095f : 0.095f;
                Shapes.Cyl(g, "Tank", new Vector3(x, 0.02f, -0.04f), 0.15f, 0.36f, tank, false);
                Shapes.Ball(g, "Cap", new Vector3(x, 0.2f, -0.04f), new Vector3(0.15f, 0.12f, 0.15f), metal, false);
                Shapes.Cyl(g, "Nozzle", new Vector3(x, -0.21f, -0.04f), 0.1f, 0.1f, metal, false);
                Shapes.Cyl(g, "NozzleRim", new Vector3(x, -0.265f, -0.04f), 0.125f, 0.025f, dark, false);
                Shapes.Box(g, "Strap", new Vector3(x, 0.17f, 0.2f), new Vector3(0.035f, 0.02f, 0.3f), dark, false);
                var outlet = Shapes.Group(g, "Outlet", new Vector3(x, -0.28f, -0.04f));
                outlet.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                jets[i] = Flames.Jet(outlet);
            }
            Shapes.SetLayerRecursive(model, 2);

            roar = gameObject.AddComponent<AudioSource>();
            roar.clip = Gun.MakeShot("JetRoar", 1f, 0.5f, 0f, 0.06f);
            roar.loop = true;
            roar.playOnAwake = false;
            roar.spatialBlend = Remote ? 1f : 0f;
            roar.volume = 0.6f;
        }

        void OnGUI()
        {
            if (Remote || !Worn || CharacterPicker.IsOpen) return;
            if (style == null) style = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.UpperCenter, padding = new RectOffset(8, 8, 6, 6) };
            string hold = GameInput.Button("hold Space in the air", "hold A in the air", "hold Cross in the air");
            var r = new Rect(Screen.width - 240f, Screen.height - 126f, 220f, 46f);
            GUI.Box(r, "Jetpack · " + hold, style);
            var bar = new Rect(r.x + 10f, r.yMax - 14f, r.width - 20f, 7f);
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.Lerp(new Color(1f, 0.25f, 0.15f), new Color(1f, 0.7f, 0.2f), Fuel * 2f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Fuel, bar.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
