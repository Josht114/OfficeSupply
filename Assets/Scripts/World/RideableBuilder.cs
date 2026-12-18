using UnityEngine;
using static OfficeSupply.Shapes;
using P = OfficeSupply.TownPlan;

namespace OfficeSupply
{
    /// <summary>
    /// Builds the things the player can ride (see <see cref="Rideable"/>) and leaves them about the town. Noses point
    /// along local +Z. Everything hangs off a "Lean" group, so it can tip into corners with the rider on it.
    /// </summary>
    public static class RideableBuilder
    {
        static readonly Color[] Colours =
        {
            new Color(0.9f, 0.2f, 0.5f), new Color(0.1f, 0.7f, 0.6f), new Color(0.95f, 0.75f, 0.1f), new Color(0.2f, 0.25f, 0.8f),
        };

        static Material tyre, steel, black, rubber, lamp, tail;

        static void Load()
        {
            tyre = Palette.Get("Tyre", new Color(0.05f, 0.05f, 0.05f), 0.2f);
            steel = Palette.Get("Steel", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.9f);
            black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            rubber = Palette.Get("PY_Rubber", new Color(0.15f, 0.15f, 0.17f), 0.2f);
            lamp = Palette.Emissive("Headlight", new Color(1f, 0.95f, 0.8f), 1.2f);
            tail = Palette.Emissive("Taillight", new Color(0.8f, 0.05f, 0.05f), 1.2f);
        }

        /// <summary>Boards, scooters and bikes round the town, each clear of doors and street furniture.</summary>
        public static void Scatter(Transform parent)
        {
            var t = Group(parent, "Rideables");
            // In front of the office, beside the door
            Skateboard(t, new Vector3(-0.8f, 0f, -11.2f), 70f, 1);
            Scooter(t, new Vector3(0.6f, 0f, -11.2f), 180f);
            Bike(t, new Vector3(1.9f, 0f, -11.2f), 180f, 3);
            // Gym, town square, shops on Main Road, riverside walk, old town gate
            Scooter(t, new Vector3(-4f, 0f, -25.2f), 90f);
            Skateboard(t, new Vector3(-26f, 0f, -101f), 20f, 0);
            Skateboard(t, new Vector3(-20f, 0f, -109f), 110f, 2);
            Scooter(t, new Vector3(-13f, 0f, -96f), 180f);
            Bike(t, new Vector3(-38f, 0f, -94f), 180f, 1);
            Scooter(t, new Vector3(-67.3f, 0f, 30.5f), 0f);
            Bike(t, new Vector3(-20f, 0f, 49.5f), 90f, 2);
            Bike(t, new Vector3(-65.6f, 0f, -98.6f), 0f, 0);
            // Market Street, by the bakery, and the Pyramid's front doors
            Bike(t, new Vector3(18.5f, 0f, -90.5f), 0f, 3);
            Scooter(t, new Vector3(-14f, 0f, 144.4f), 90f);
            Bike(t, new Vector3(18f, 0f, 144.4f), 90f, 1);
        }

        // ------------------------------------------------------------------ boards
        public static Rideable Skateboard(Transform parent, Vector3 pos, float yaw, int colour)
        {
            Load();
            var root = Group(parent, "Skateboard", pos, yaw);
            var t = Group(root, "Lean");
            var deck = Palette.Get("PY_Board" + colour % 4, Colours[colour % 4], 0.5f);
            Box(t, "Deck", new Vector3(0f, 0.11f, 0f), new Vector3(0.21f, 0.018f, 0.6f), deck);
            Box(t, "GripTape", new Vector3(0f, 0.121f, 0f), new Vector3(0.2f, 0.004f, 0.6f), rubber, false);
            foreach (int e in new[] { -1, 1 })
                Box(t, "Kick", new Vector3(0f, 0.133f, e * 0.36f), new Vector3(0.2f, 0.018f, 0.15f), deck, false, Quaternion.Euler(e * -17f, 0f, 0f));
            var wheels = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float z = i < 2 ? 0.22f : -0.22f;
                if (i % 2 == 0) Box(t, "Truck", new Vector3(0f, 0.065f, z), new Vector3(0.16f, 0.025f, 0.04f), steel, false);
                wheels[i] = Wheel(t, new Vector3(i % 2 == 0 ? -0.085f : 0.085f, 0.03f, z), 0.06f, 0.035f, 0);
            }
            var r = Finish(root, t, RideKind.Skateboard, "skateboard", 3f, new Vector3(-0.2f, 0.12f, 0f), 90f);
            r.wheels = wheels;
            r.wheelRadius = 0.03f;
            return r;
        }

        public static Rideable Snowboard(Transform parent, Vector3 pos, float yaw, int colour)
        {
            Load();
            var root = Group(parent, "Snowboard", pos, yaw);
            var t = Group(root, "Lean");
            var deck = Palette.Get("PY_Board" + colour % 4, Colours[colour % 4], 0.5f);
            Box(t, "Deck", new Vector3(0f, 0.02f, 0f), new Vector3(0.28f, 0.02f, 1.2f), deck);
            foreach (int e in new[] { -1, 1 })
            {
                Box(t, "Tip", new Vector3(0f, 0.045f, e * 0.67f), new Vector3(0.27f, 0.02f, 0.18f), deck, false, Quaternion.Euler(e * -18f, 0f, 0f));
                Box(t, "Binding", new Vector3(0f, 0.045f, e * 0.25f), new Vector3(0.24f, 0.04f, 0.13f), black, false);
            }
            var r = Finish(root, t, RideKind.Snowboard, "snowboard", 4f, new Vector3(-0.2f, 0.05f, 0f), 90f);
            r.maxSpeed = 2.5f; r.acceleration = 2.5f; r.topSpeed = 16f; r.airDrag = 0.06f; r.drag = 0.2f; r.steerRate = 85f;
            return r;
        }

        // ------------------------------------------------------------------ scooter
        public static Rideable Scooter(Transform parent, Vector3 pos, float yaw)
        {
            Load();
            var root = Group(parent, "Electric Scooter", pos, yaw);
            var t = Group(root, "Lean");
            var green = Palette.Get("RideGreen", new Color(0.35f, 0.8f, 0.25f), 0.5f);
            Box(t, "Deck", new Vector3(0f, 0.14f, -0.04f), new Vector3(0.17f, 0.06f, 0.62f), black);
            Box(t, "GripTape", new Vector3(0f, 0.172f, -0.04f), new Vector3(0.15f, 0.004f, 0.58f), rubber, false);
            Box(t, "Neck", new Vector3(0f, 0.2f, 0.32f), new Vector3(0.05f, 0.06f, 0.2f), green, false, Quaternion.Euler(-35f, 0f, 0f));
            Box(t, "RearGuard", new Vector3(0f, 0.23f, -0.42f), new Vector3(0.07f, 0.015f, 0.18f), green, false, Quaternion.Euler(-12f, 0f, 0f));
            Box(t, "TailLight", new Vector3(0f, 0.2f, -0.515f), new Vector3(0.05f, 0.03f, 0.01f), tail, false);

            // The stem turns with the bars and the front wheel
            var s = Group(t, "Steer", new Vector3(0f, 0f, 0.42f));
            Box(s, "Stem", new Vector3(0f, 0.65f, -0.015f), new Vector3(0.045f, 1.04f, 0.045f), green, true, Quaternion.Euler(-2f, 0f, 0f));
            Cyl(s, "Bars", new Vector3(0f, 1.17f, -0.035f), 0.028f, 0.52f, black, false, Quaternion.Euler(0f, 0f, 90f));
            foreach (int e in new[] { -1, 1 })
                Cyl(s, "Grip", new Vector3(e * 0.21f, 1.17f, -0.035f), 0.038f, 0.11f, rubber, false, Quaternion.Euler(0f, 0f, 90f));
            Box(s, "Display", new Vector3(0f, 1.19f, -0.05f), new Vector3(0.07f, 0.03f, 0.05f), black, false);
            Box(s, "Headlight", new Vector3(0f, 1.08f, 0.015f), new Vector3(0.05f, 0.04f, 0.02f), lamp, false);
            Box(s, "FrontGuard", new Vector3(0f, 0.225f, 0f), new Vector3(0.07f, 0.015f, 0.16f), green, false);
            var front = Wheel(s, new Vector3(0f, 0.1f, 0f), 0.2f, 0.045f, 3);
            var rear = Wheel(t, new Vector3(0f, 0.1f, -0.42f), 0.2f, 0.045f, 3);

            var r = Finish(root, t, RideKind.Scooter, "electric scooter", 15f, new Vector3(0f, 0.175f, -0.08f), 0f);
            r.maxSpeed = 8f; r.maxReverse = 1.2f; r.acceleration = 3.5f; r.drag = 1.8f; r.slope = 0.3f; r.topSpeed = 10f; r.steerRate = 95f;
            r.bodyLength = 1.1f;
            r.steerPart = s;
            r.wheels = new[] { front, rear };
            r.wheelRadius = 0.1f;
            return r;
        }

        // ------------------------------------------------------------------ electric bike
        public static readonly Vector3 Crank = new Vector3(0f, 0.3f, 0.02f);
        public const float CrankLength = 0.16f;
        /// <summary>The rider's origin on the bike; the hips sit <see cref="SeatHeight"/> above it.</summary>
        public static readonly Vector3 BikeMount = new Vector3(0f, 0f, -0.2f);
        public const float SeatHeight = 1.01f;

        public static Rideable Bike(Transform parent, Vector3 pos, float yaw, int colour)
        {
            Load();
            var root = Group(parent, "Electric Bike", pos, yaw);
            var t = Group(root, "Lean");
            var paint = Palette.Get("BikePaint" + colour % 4, Colours[colour % 4] * 0.85f, 0.7f, 0.2f);
            const float wheelZ = 0.54f, wheelR = 0.33f;

            Vector3 bb = Crank, seat = new Vector3(0f, 0.8f, -0.17f), head = new Vector3(0f, 0.78f, 0.36f), rearHub = new Vector3(0f, wheelR, -wheelZ);
            Bar(t, "DownTube", bb, head, 0.07f, paint, true);          // fat: the battery is inside
            Bar(t, "TopTube", seat, head, 0.04f, paint, false);
            Bar(t, "SeatTube", bb, seat + new Vector3(0f, 0.08f, -0.02f), 0.04f, paint, false);
            foreach (int e in new[] { -1, 1 })
            {
                var side = new Vector3(e * 0.06f, 0f, 0f);
                Bar(t, "ChainStay", bb + side, rearHub + side, 0.022f, paint, false);
                Bar(t, "SeatStay", seat + side * 0.5f, rearHub + side, 0.02f, paint, false);
            }
            Box(t, "Saddle", new Vector3(0f, 0.9f, -0.2f), new Vector3(0.16f, 0.06f, 0.27f), black);
            Box(t, "SaddleNose", new Vector3(0f, 0.9f, -0.04f), new Vector3(0.06f, 0.05f, 0.1f), black, false);
            Cyl(t, "Motor", rearHub, 0.16f, 0.1f, black, false, Quaternion.Euler(0f, 0f, 90f));
            Box(t, "RearGuard", new Vector3(0f, 0.69f, -0.62f), new Vector3(0.07f, 0.012f, 0.3f), black, false, Quaternion.Euler(-14f, 0f, 0f));
            Box(t, "TailLight", new Vector3(0f, 0.64f, -0.78f), new Vector3(0.06f, 0.04f, 0.015f), tail, false);

            var crank = Group(t, "Crank", bb);
            foreach (int e in new[] { -1, 1 })
            {
                // The right pedal is down at 0 degrees, the left up
                Box(crank, "Arm", new Vector3(e * 0.085f, -e * CrankLength / 2f, 0f), new Vector3(0.015f, CrankLength, 0.025f), steel, false);
                Box(crank, "Pedal", new Vector3(e * 0.13f, -e * CrankLength, 0f), new Vector3(0.09f, 0.02f, 0.08f), black, false);
            }
            Cyl(crank, "Chainring", new Vector3(0.065f, 0f, 0f), 0.17f, 0.008f, steel, false, Quaternion.Euler(0f, 0f, 90f));

            var s = Group(t, "Steer", new Vector3(0f, 0f, 0.4f));
            Vector3 frontHub = new Vector3(0f, wheelR, wheelZ - 0.4f), crown = new Vector3(0f, 0.72f, -0.02f);
            foreach (int e in new[] { -1, 1 })
                Bar(s, "Fork", frontHub + new Vector3(e * 0.055f, 0f, 0f), crown + new Vector3(e * 0.045f, 0f, 0f), 0.028f, paint, false);
            Bar(s, "HeadTube", crown, new Vector3(0f, 1.05f, 0f), 0.045f, paint, false);
            Cyl(s, "Bars", new Vector3(0f, 1.07f, 0.01f), 0.028f, 0.56f, black, true, Quaternion.Euler(0f, 0f, 90f));
            foreach (int e in new[] { -1, 1 })
                Cyl(s, "Grip", new Vector3(e * 0.23f, 1.07f, 0.01f), 0.038f, 0.12f, rubber, false, Quaternion.Euler(0f, 0f, 90f));
            Box(s, "Headlight", new Vector3(0f, 0.95f, 0.06f), new Vector3(0.07f, 0.06f, 0.05f), lamp, false);
            var front = Wheel(s, frontHub, wheelR * 2f, 0.05f, 6);
            var rear = Wheel(t, rearHub, wheelR * 2f, 0.05f, 6);
            // Something to bump into at each wheel while it's parked
            foreach (float z in new[] { wheelZ, -wheelZ })
            {
                var c = root.gameObject.AddComponent<BoxCollider>();
                c.center = new Vector3(0f, wheelR, z);
                c.size = new Vector3(0.06f, wheelR * 2f, wheelR * 1.4f);
            }

            var r = Finish(root, t, RideKind.Bike, "electric bike", 25f, BikeMount, 0f);
            r.maxSpeed = 12f; r.maxReverse = 1f; r.acceleration = 4f; r.drag = 1.4f; r.slope = 0.25f; r.topSpeed = 15f; r.steerRate = 80f;
            r.bodyLength = 1.6f;
            r.steerPart = s;
            r.crank = crank;
            r.wheels = new[] { front, rear };
            r.wheelRadius = wheelR;
            return r;
        }

        // ------------------------------------------------------------------ parts
        static Rideable Finish(Transform root, Transform lean, RideKind kind, string label, float mass, Vector3 mount, float mountYaw)
        {
            Knockable.Attach(root.gameObject, mass, 3f);            // needs more than a walk into it to go over
            var r = root.gameObject.AddComponent<Rideable>();
            r.kind = kind;
            r.label = label;
            r.leanPart = lean;
            r.mount = Group(lean, "Mount", mount, mountYaw);
            r.wheels = new Transform[0];
            return r;
        }

        /// <summary>A wheel in a group that turns about its own X axis; spokes make the turning visible.</summary>
        static Transform Wheel(Transform parent, Vector3 pos, float dia, float width, int spokes)
        {
            var w = Group(parent, "Wheel", pos);
            var flat = Quaternion.Euler(0f, 0f, 90f);
            Cyl(w, "Tyre", Vector3.zero, dia, width, tyre, false, flat);
            if (spokes == 0) return w;
            Cyl(w, "Rim", Vector3.zero, dia * 0.84f, width * 1.06f, black, false, flat);
            for (int i = 0; i < spokes; i++)
                Box(w, "Spoke", Vector3.zero, new Vector3(width * 1.12f, dia * 0.82f, dia * 0.03f), steel, false, Quaternion.Euler(i * 180f / spokes, 0f, 0f));
            return w;
        }

        static void Bar(Transform t, string name, Vector3 a, Vector3 b, float size, Material m, bool collider)
            => Box(t, name, (a + b) / 2f, new Vector3(size, size, (b - a).magnitude), m, collider, Quaternion.LookRotation(b - a));
    }
}
