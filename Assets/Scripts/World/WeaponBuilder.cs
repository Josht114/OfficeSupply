using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// The player's guns, modelled in the right hand. Each is authored with the hand on the origin, the barrel along
    /// +Z and up along +Y; the whole model is then turned so the barrel runs down the arm (the wrist's -Y).
    /// </summary>
    public static class WeaponBuilder
    {
        static Material metal, grip, wood, olive, steel, glass, warhead;

        public static List<Weapon> Build(Transform wrist)
        {
            metal = Palette.Get("Gunmetal", new Color(0.12f, 0.12f, 0.13f), 0.55f, 0.7f);
            grip = Palette.Get("GunGrip", new Color(0.06f, 0.06f, 0.06f), 0.25f);
            wood = Palette.Get("GunWood", new Color(0.36f, 0.2f, 0.1f), 0.45f);
            olive = Palette.Get("GunOlive", new Color(0.27f, 0.31f, 0.17f), 0.3f);
            steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);
            glass = Palette.Get("TowerGlass", new Color(0.1f, 0.16f, 0.22f), 0.95f, 0.6f);
            warhead = Palette.Get("GunWarhead", new Color(0.75f, 0.2f, 0.1f), 0.4f);

            var list = new List<Weapon>
            {
                Pistol(wrist), Revolver(wrist), Smg(wrist), Rifle(wrist), Shotgun(wrist), Sniper(wrist), Minigun(wrist), RocketLauncher(wrist),
                Flamethrower(wrist),
                LaserSword(wrist), Katana(wrist), Bat(wrist), Crowbar(wrist), Sledgehammer(wrist),
            };
            foreach (var w in list) w.model.SetActive(false);
            return list;
        }

        static Transform Root(Transform wrist, string name)
        {
            var g = Group(wrist, name, new Vector3(0f, -0.085f, 0.015f));
            g.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            return g;
        }

        static void B(Transform g, string name, float x, float y, float z, float sx, float sy, float sz, Material m, float tilt = 0f)
            => Box(g, name, new Vector3(x, y, z), new Vector3(sx, sy, sz), m, false, Quaternion.Euler(tilt, 0f, 0f));

        /// <summary>A round part running along the barrel.</summary>
        static void Tube(Transform g, string name, float x, float y, float z, float dia, float len, Material m)
            => Cyl(g, name, new Vector3(x, y, z), dia, len, m, false, Quaternion.Euler(90f, 0f, 0f));

        static void PistolGrip(Transform g, Material m) => B(g, "Grip", 0f, -0.04f, -0.005f, 0.03f, 0.1f, 0.045f, m, 14f);

        /// <summary>The ready-made model, if there is one. It's placed like everything here, with the grip in the hand.</summary>
        static bool Model(Transform g)
        {
            if (!ModelShapes.Has(g.name)) return false;
            ModelShapes.Place(g, g.name, "Gun");
            return true;
        }

        static Weapon Make(Transform g, string name, HoldPose pose, Vector3 muzzle, Vector3? foregrip = null)
            => new Weapon
            {
                name = name, model = g.gameObject, pose = pose, muzzle = Group(g, "Muzzle", muzzle),
                foregrip = foregrip.HasValue ? Group(g, "Foregrip", foregrip.Value) : null,
            };

        static Weapon Pistol(Transform wrist)
        {
            var g = Root(wrist, "Pistol");
            bool made = Model(g);
            if (!made)
            {
                B(g, "Slide", 0f, 0.035f, 0.07f, 0.028f, 0.04f, 0.19f, metal);
                B(g, "Frame", 0f, 0.008f, 0.06f, 0.026f, 0.02f, 0.15f, metal);
                PistolGrip(g, grip);
                B(g, "TriggerGuard", 0f, -0.012f, 0.035f, 0.006f, 0.022f, 0.04f, metal);
                B(g, "Sight", 0f, 0.058f, 0.15f, 0.006f, 0.008f, 0.01f, metal);
            }
            return Make(g, "Pistol", HoldPose.OneHand, made ? new Vector3(0f, 0.03f, 0.18f) : new Vector3(0f, 0.035f, 0.17f));
        }

        static Weapon Revolver(Transform wrist)
        {
            var g = Root(wrist, "Revolver");
            bool made = Model(g);
            if (!made)
            {
                B(g, "Frame", 0f, 0.025f, 0.045f, 0.026f, 0.06f, 0.11f, steel);
                Tube(g, "Cylinder", 0f, 0.03f, 0.06f, 0.05f, 0.055f, metal);
                Tube(g, "Barrel", 0f, 0.042f, 0.18f, 0.024f, 0.19f, steel);
                B(g, "Underlug", 0f, 0.022f, 0.16f, 0.014f, 0.02f, 0.14f, steel);
                B(g, "Hammer", 0f, 0.06f, -0.015f, 0.008f, 0.025f, 0.015f, metal, -25f);
                B(g, "Sight", 0f, 0.06f, 0.26f, 0.005f, 0.014f, 0.012f, metal);
                PistolGrip(g, wood);
            }
            var w = Make(g, "Revolver", HoldPose.OneHand, made ? new Vector3(0f, 0.036f, 0.246f) : new Vector3(0f, 0.042f, 0.28f));
            w.magazine = 6; w.interval = 0.45f; w.reload = 2f; w.impulse = 90f; w.maxKnockMass = 130f; w.recoil = 3.2f;
            w.soundSeconds = 0.5f; w.soundDecay = 14f; w.soundBody = 0.14f;
            return w;
        }

        static Weapon Smg(Transform wrist)
        {
            var g = Root(wrist, "SMG");
            bool made = Model(g);
            if (!made)
            {
                B(g, "Body", 0f, 0.035f, 0.07f, 0.045f, 0.07f, 0.32f, metal);
                Tube(g, "Barrel", 0f, 0.04f, 0.27f, 0.022f, 0.1f, metal);
                B(g, "Magazine", 0f, -0.08f, 0.1f, 0.022f, 0.17f, 0.04f, grip, -6f);
                PistolGrip(g, grip);
                B(g, "FrontGrip", 0f, -0.035f, 0.2f, 0.026f, 0.08f, 0.03f, grip);
                B(g, "StockArm", 0f, 0.045f, -0.17f, 0.014f, 0.014f, 0.18f, metal);
                B(g, "StockEnd", 0f, 0.015f, -0.26f, 0.026f, 0.1f, 0.016f, grip);
                B(g, "Sight", 0f, 0.085f, 0.04f, 0.02f, 0.03f, 0.04f, metal);
            }
            var w = Make(g, "Submachine gun", HoldPose.Shoulder, made ? new Vector3(0f, 0.059f, 0.351f) : new Vector3(0f, 0.04f, 0.33f), made ? new Vector3(0f, 0.01f, 0.243f) : new Vector3(0f, -0.01f, 0.2f));
            w.magazine = 30; w.interval = 0.07f; w.reload = 1.6f; w.automatic = true; w.spread = 1.6f; w.impulse = 22f; w.recoil = 0.5f; w.range = 150f;
            w.soundSeconds = 0.18f; w.soundDecay = 34f; w.soundVolume = 0.6f;
            return w;
        }

        static Weapon Rifle(Transform wrist)
        {
            var g = Root(wrist, "AssaultRifle");
            bool made = Model(g);
            if (!made)
            {
                B(g, "Receiver", 0f, 0.035f, 0.05f, 0.045f, 0.075f, 0.26f, metal);
                B(g, "Handguard", 0f, 0.042f, 0.28f, 0.05f, 0.055f, 0.22f, olive);
                Tube(g, "Barrel", 0f, 0.045f, 0.48f, 0.02f, 0.2f, metal);
                Tube(g, "FlashHider", 0f, 0.045f, 0.59f, 0.03f, 0.05f, metal);
                B(g, "Magazine", 0f, -0.06f, 0.1f, 0.026f, 0.15f, 0.06f, grip, -14f);
                PistolGrip(g, grip);
                B(g, "StockTube", 0f, 0.04f, -0.15f, 0.025f, 0.03f, 0.16f, metal);
                B(g, "Stock", 0f, 0.015f, -0.27f, 0.035f, 0.11f, 0.12f, olive);
                B(g, "Rail", 0f, 0.078f, 0.12f, 0.018f, 0.012f, 0.34f, metal);
                B(g, "Optic", 0f, 0.105f, 0.04f, 0.03f, 0.04f, 0.07f, grip);
                B(g, "OpticLens", 0f, 0.107f, 0.076f, 0.022f, 0.028f, 0.004f, glass);
            }
            var w = Make(g, "Assault rifle", HoldPose.Shoulder, made ? new Vector3(0f, 0.054f, 0.622f) : new Vector3(0f, 0.045f, 0.62f), made ? new Vector3(0f, 0.015f, 0.32f) : new Vector3(0f, 0.01f, 0.26f));
            w.magazine = 30; w.interval = 0.1f; w.reload = 1.9f; w.automatic = true; w.spread = 0.7f; w.impulse = 38f; w.recoil = 0.8f; w.zoom = 28f;
            w.soundSeconds = 0.3f; w.soundDecay = 24f; w.soundVolume = 0.75f;
            return w;
        }

        static Weapon Shotgun(Transform wrist)
        {
            var g = Root(wrist, "Shotgun");
            bool made = Model(g);
            if (!made)
            {
                B(g, "Receiver", 0f, 0.03f, 0.06f, 0.045f, 0.065f, 0.2f, metal);
                Tube(g, "Barrel", 0f, 0.048f, 0.41f, 0.028f, 0.5f, metal);
                Tube(g, "MagTube", 0f, 0.018f, 0.36f, 0.026f, 0.4f, metal);
                Tube(g, "Pump", 0f, 0.016f, 0.3f, 0.05f, 0.14f, wood);
                B(g, "GripWood", 0f, -0.012f, -0.05f, 0.032f, 0.055f, 0.12f, wood, -20f);
                B(g, "Stock", 0f, -0.02f, -0.22f, 0.038f, 0.1f, 0.24f, wood, -6f);
                B(g, "Bead", 0f, 0.066f, 0.65f, 0.006f, 0.008f, 0.006f, steel);
            }
            var w = Make(g, "Shotgun", HoldPose.Shoulder, made ? new Vector3(0f, 0.026f, 0.695f) : new Vector3(0f, 0.048f, 0.67f), made ? new Vector3(0f, -0.035f, 0.33f) : new Vector3(0f, -0.01f, 0.28f));
            w.magazine = 8; w.interval = 0.75f; w.reload = 2.4f; w.pellets = 9; w.spread = 4.5f; w.impulse = 26f; w.maxKnockMass = 130f; w.recoil = 4f; w.range = 70f;
            w.soundSeconds = 0.6f; w.soundDecay = 11f; w.soundBody = 0.12f; w.soundVolume = 1f;
            return w;
        }

        static Weapon Sniper(Transform wrist)
        {
            var g = Root(wrist, "SniperRifle");
            bool made = Model(g);
            if (!made)
            {
                B(g, "Receiver", 0f, 0.035f, 0.07f, 0.04f, 0.055f, 0.28f, metal);
                B(g, "ForeStock", 0f, 0.02f, 0.27f, 0.045f, 0.045f, 0.26f, olive);
                Tube(g, "Barrel", 0f, 0.048f, 0.6f, 0.024f, 0.6f, metal);
                Tube(g, "MuzzleBrake", 0f, 0.048f, 0.93f, 0.04f, 0.07f, metal);
                B(g, "Magazine", 0f, -0.025f, 0.1f, 0.028f, 0.07f, 0.08f, grip);
                PistolGrip(g, olive);
                B(g, "Stock", 0f, 0.01f, -0.22f, 0.038f, 0.1f, 0.26f, olive);
                B(g, "CheekRest", 0f, 0.07f, -0.2f, 0.034f, 0.025f, 0.14f, grip);
                Tube(g, "Scope", 0f, 0.115f, 0.08f, 0.034f, 0.24f, metal);
                Tube(g, "ScopeBell", 0f, 0.115f, 0.21f, 0.052f, 0.06f, metal);
                Tube(g, "ScopeLens", 0f, 0.115f, 0.242f, 0.044f, 0.004f, glass);
                foreach (float z in new[] { 0.02f, 0.14f }) B(g, "ScopeMount", 0f, 0.085f, z, 0.016f, 0.04f, 0.02f, metal);
                foreach (int s in new[] { -1, 1 }) B(g, "Bipod", s * 0.022f, 0f, 0.46f, 0.01f, 0.012f, 0.2f, metal);
            }
            var w = Make(g, "Sniper rifle", HoldPose.Shoulder, made ? new Vector3(0f, 0.05f, 0.819f) : new Vector3(0f, 0.048f, 0.97f), made ? new Vector3(0f, -0.005f, 0.269f) : new Vector3(0f, -0.005f, 0.26f));
            w.magazine = 5; w.interval = 1.2f; w.reload = 2.6f; w.impulse = 220f; w.maxKnockMass = 130f; w.recoil = 5f; w.range = 400f; w.zoom = 50f;
            w.soundSeconds = 0.8f; w.soundDecay = 8f; w.soundBody = 0.1f; w.soundVolume = 1f;
            return w;
        }

        static Weapon Minigun(Transform wrist)
        {
            var g = Root(wrist, "Minigun");
            B(g, "Housing", 0f, 0.02f, 0.1f, 0.13f, 0.13f, 0.24f, metal);
            Tube(g, "Motor", 0f, 0.02f, -0.05f, 0.1f, 0.08f, steel);
            B(g, "AmmoBox", -0.13f, -0.03f, 0.08f, 0.12f, 0.17f, 0.2f, olive);
            B(g, "Feed", -0.07f, 0.04f, 0.08f, 0.04f, 0.03f, 0.06f, steel);
            B(g, "TopHandle", 0f, 0.15f, 0.12f, 0.025f, 0.025f, 0.16f, grip);
            foreach (float z in new[] { 0.05f, 0.19f }) B(g, "HandlePost", 0f, 0.115f, z, 0.02f, 0.07f, 0.02f, metal);
            var barrels = Group(g, "Barrels", new Vector3(0f, 0.02f, 0.22f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Tube(barrels, "Barrel", Mathf.Cos(a) * 0.036f, Mathf.Sin(a) * 0.036f, 0.24f, 0.02f, 0.5f, steel);
            }
            foreach (float z in new[] { 0.16f, 0.44f }) Tube(barrels, "Clamp", 0f, 0f, z, 0.105f, 0.02f, metal);
            var w = Make(g, "Minigun", HoldPose.Hip, new Vector3(0f, 0.02f, 0.74f), new Vector3(0f, 0.15f, 0.12f));
            w.barrels = barrels;
            w.magazine = 200; w.interval = 0.04f; w.reload = 4f; w.automatic = true; w.spinUp = 0.6f; w.spread = 2.2f; w.impulse = 24f; w.recoil = 0.35f; w.zoom = 10f;
            w.soundSeconds = 0.14f; w.soundDecay = 38f; w.soundVolume = 0.55f;
            return w;
        }

        // ------------------------------------------------------------------ melee: the handle is on the origin and +Z runs up the blade
        static Transform MeleeRoot(Transform wrist, string name)
        {
            var g = Root(wrist, name);
            g.localRotation *= Quaternion.LookRotation(new Vector3(0f, 1f, 0.3f), Vector3.back);
            return g;
        }

        static Weapon Melee(Transform g, string name, float length, float reach, float swing, float smash, float impulse, float heaviest, float? secondHand = null)
        {
            var w = Make(g, name, HoldPose.Melee, new Vector3(0f, 0f, length), secondHand.HasValue ? new Vector3(0f, 0f, secondHand.Value) : (Vector3?)null);
            w.melee = true;
            w.reach = reach; w.interval = swing; w.smash = smash; w.impulse = impulse; w.maxKnockMass = heaviest;
            w.soundSeconds = 0.22f; w.soundDecay = 14f; w.soundBody = 0.07f; w.soundVolume = 0.3f;
            return w;
        }

        static Weapon LaserSword(Transform wrist)
        {
            var g = MeleeRoot(wrist, "LaserSword");
            Tube(g, "Hilt", 0f, 0f, 0.02f, 0.036f, 0.24f, steel);
            for (int i = 0; i < 4; i++) Tube(g, "HiltGrip", 0f, 0f, -0.07f + i * 0.03f, 0.041f, 0.014f, grip);
            Tube(g, "Pommel", 0f, 0f, -0.105f, 0.042f, 0.025f, metal);
            Tube(g, "Emitter", 0f, 0f, 0.14f, 0.046f, 0.035f, metal);
            B(g, "Switch", 0f, 0.02f, 0.07f, 0.012f, 0.012f, 0.03f, warhead);
            var blade = new Color(0.25f, 0.95f, 0.5f);
            Tube(g, "Blade", 0f, 0f, 0.62f, 0.026f, 0.93f, Palette.Emissive("LaserBlade", new Color(0.8f, 1f, 0.88f), 2f));
            Tube(g, "BladeGlow", 0f, 0f, 0.62f, 0.07f, 0.97f, Palette.Transparent("LaserGlow", new Color(blade.r, blade.g, blade.b, 0.35f), 0f));
            foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("Blade")) NoShadows(r.gameObject);
            var glow = Group(g, "Glow", new Vector3(0f, 0f, 0.6f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = blade;
            glow.range = 4f;
            glow.intensity = 1.6f;
            var w = Melee(g, "Laser sword", 1.08f, 2.4f, 0.42f, 0.6f, 60f, 130f);
            w.energy = true;
            return w;
        }

        static Weapon Katana(Transform wrist)
        {
            var g = MeleeRoot(wrist, "Katana");
            Tube(g, "Hilt", 0f, 0f, 0.01f, 0.03f, 0.27f, grip);
            for (int i = 0; i < 5; i++) Tube(g, "Wrap", 0f, 0f, -0.09f + i * 0.05f, 0.034f, 0.012f, warhead);
            Tube(g, "Guard", 0f, 0f, 0.15f, 0.08f, 0.01f, metal);
            B(g, "Blade", 0f, 0f, 0.5f, 0.007f, 0.03f, 0.7f, steel);
            B(g, "BladeTip", 0f, 0.004f, 0.88f, 0.006f, 0.022f, 0.1f, steel, -5f);
            return Melee(g, "Katana", 0.93f, 2.3f, 0.4f, 0.35f, 45f, 80f);
        }

        static Weapon Bat(Transform wrist)
        {
            var g = MeleeRoot(wrist, "BaseballBat");
            Ball(g, "Knob", new Vector3(0f, 0f, -0.08f), new Vector3(0.05f, 0.05f, 0.03f), wood, false);
            Tube(g, "Handle", 0f, 0f, 0.08f, 0.03f, 0.32f, wood);
            for (int i = 0; i < 4; i++) Tube(g, "Taper", 0f, 0f, 0.27f + i * 0.07f, 0.036f + i * 0.009f, 0.075f, wood);
            Tube(g, "Barrel", 0f, 0f, 0.64f, 0.07f, 0.28f, wood);
            Ball(g, "End", new Vector3(0f, 0f, 0.78f), new Vector3(0.07f, 0.07f, 0.03f), wood, false);
            return Melee(g, "Baseball bat", 0.79f, 2.2f, 0.5f, 0.4f, 160f, 130f, 0.12f);
        }

        static Weapon Crowbar(Transform wrist)
        {
            var g = MeleeRoot(wrist, "Crowbar");
            Tube(g, "Bar", 0f, 0f, 0.22f, 0.024f, 0.62f, warhead);
            B(g, "Bend", 0f, -0.014f, 0.545f, 0.024f, 0.024f, 0.06f, warhead, 40f);
            B(g, "Hook", 0f, -0.055f, 0.555f, 0.026f, 0.07f, 0.02f, warhead, 15f);
            B(g, "Claw", 0f, -0.1f, 0.54f, 0.034f, 0.045f, 0.01f, metal, 25f);
            B(g, "Chisel", 0f, 0.004f, -0.11f, 0.034f, 0.012f, 0.06f, metal, 12f);
            return Melee(g, "Crowbar", 0.57f, 2f, 0.42f, 0.4f, 90f, 100f);
        }

        static Weapon Sledgehammer(Transform wrist)
        {
            var g = MeleeRoot(wrist, "Sledgehammer");
            Tube(g, "Handle", 0f, 0f, 0.27f, 0.034f, 0.85f, wood);
            Tube(g, "HandleGrip", 0f, 0f, 0.0f, 0.04f, 0.26f, grip);
            B(g, "Head", 0f, 0f, 0.71f, 0.095f, 0.23f, 0.095f, metal);
            foreach (float y in new[] { -0.12f, 0.12f }) B(g, "Face", 0f, y, 0.71f, 0.085f, 0.015f, 0.085f, steel);
            var w = Melee(g, "Sledgehammer", 0.76f, 2.3f, 0.85f, 1.6f, 420f, 1600f, 0.17f);
            w.recoil = 2.5f;
            return w;
        }

        static Weapon Flamethrower(Transform wrist)
        {
            var g = Root(wrist, "Flamethrower");
            B(g, "Body", 0f, 0.02f, 0.08f, 0.06f, 0.08f, 0.3f, metal);
            Tube(g, "FuelTank", -0.055f, -0.085f, 0.1f, 0.1f, 0.3f, warhead);
            Tube(g, "GasBottle", 0.05f, -0.08f, 0.1f, 0.075f, 0.24f, olive);
            B(g, "TankStrap", 0f, -0.06f, 0.16f, 0.13f, 0.07f, 0.03f, metal);
            PistolGrip(g, grip);
            Tube(g, "Barrel", 0f, 0.03f, 0.42f, 0.04f, 0.42f, steel);
            Tube(g, "HeatShield", 0f, 0.03f, 0.36f, 0.062f, 0.2f, metal);
            Tube(g, "Nozzle", 0f, 0.03f, 0.65f, 0.075f, 0.07f, metal);
            Tube(g, "PilotPipe", 0f, -0.015f, 0.5f, 0.014f, 0.3f, steel);
            B(g, "TopHandle", 0f, 0.15f, 0.12f, 0.025f, 0.025f, 0.16f, grip);
            foreach (float z in new[] { 0.05f, 0.19f }) B(g, "HandlePost", 0f, 0.1f, z, 0.02f, 0.09f, 0.02f, metal);
            var w = Make(g, "Flamethrower", HoldPose.Hip, new Vector3(0f, 0.03f, 0.7f), new Vector3(0f, 0.15f, 0.12f));
            w.flame = true;
            w.magazine = 150; w.interval = 0.06f; w.reload = 3f; w.automatic = true; w.spread = 6f; w.impulse = 4f; w.recoil = 0f; w.range = 9f; w.zoom = 8f;
            w.soundSeconds = 0.3f; w.soundDecay = 9f; w.soundBody = 0.05f; w.soundVolume = 0.35f;
            return w;
        }

        static Weapon RocketLauncher(Transform wrist)
        {
            var g = Root(wrist, "RocketLauncher");
            Tube(g, "Tube", 0f, 0.19f, 0.05f, 0.13f, 1.1f, olive);
            Tube(g, "FrontRing", 0f, 0.19f, 0.6f, 0.155f, 0.05f, metal);
            Tube(g, "BackRing", 0f, 0.19f, -0.5f, 0.17f, 0.06f, metal);
            Ball(g, "Warhead", new Vector3(0f, 0.19f, 0.62f), new Vector3(0.1f, 0.1f, 0.26f), warhead, false);
            PistolGrip(g, grip);
            B(g, "GripMount", 0f, 0.07f, 0.01f, 0.025f, 0.13f, 0.05f, metal);
            B(g, "FrontGrip", 0f, 0.06f, 0.22f, 0.028f, 0.15f, 0.035f, grip);
            B(g, "Sight", -0.09f, 0.25f, 0.12f, 0.03f, 0.08f, 0.08f, metal);
            var w = Make(g, "Rocket launcher", HoldPose.Shoulder, new Vector3(0f, 0.19f, 0.78f), new Vector3(0f, 0.03f, 0.22f));
            w.rocket = true;
            w.magazine = 1; w.interval = 0.6f; w.reload = 2.2f; w.recoil = 3.5f; w.range = 300f;
            w.soundSeconds = 0.9f; w.soundDecay = 5f; w.soundBody = 0.06f; w.soundVolume = 0.8f;
            return w;
        }
    }
}
