using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>Reusable outdoor props built from primitives.</summary>
    public static class Props
    {
        static readonly Color[] CarColors =
        {
            new Color(0.75f, 0.08f, 0.08f), new Color(0.1f, 0.2f, 0.5f), new Color(0.85f, 0.85f, 0.87f),
            new Color(0.08f, 0.08f, 0.09f), new Color(0.45f, 0.47f, 0.5f), new Color(0.12f, 0.35f, 0.2f),
            new Color(0.9f, 0.6f, 0.1f), new Color(0.3f, 0.55f, 0.75f), new Color(0.95f, 0.95f, 0.95f),
        };

        public static Color RandomCarColor(System.Random rng) => CarColors[rng.Next(CarColors.Length)];

        /// <summary>What's on the roads. (Taxis and police cars come in their own colours.)</summary>
        public static readonly string[] CarKinds = { "Saloon", "Hatchback", "Taxi", "Saloon", "Hatchback", "Racer", "Saloon", "Police", "Hatchback", "Saloon" };

        /// <summary>A parked car; its nose points along local +Z.</summary>
        /// <param name="kind">Which model; otherwise it depends on where it's parked.</param>
        public static Transform Car(Transform parent, Vector3 pos, float yaw, Color color, string kind = null)
        {
            if (kind == null) kind = CarKinds[Mathf.Abs(Mathf.RoundToInt(pos.x * 3f + pos.z * 7f + pos.y * 5f)) % CarKinds.Length];
            if (ModelShapes.Has(kind)) return ModelCar(parent, pos, yaw, color, kind);

            var paint = Palette.Get("CarPaint_" + ColorUtility.ToHtmlStringRGB(color), color, 0.85f, 0.35f);
            var black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            var tyre = Palette.Get("Tyre", new Color(0.05f, 0.05f, 0.05f), 0.2f);
            var chrome = Palette.Get("Chrome", new Color(0.8f, 0.8f, 0.82f), 0.9f, 1f);
            var carGlass = Palette.Get("CarGlass", new Color(0.08f, 0.1f, 0.13f), 0.95f, 0.4f);
            var head = Palette.Emissive("Headlight", new Color(1f, 0.95f, 0.8f), 1.2f);
            var tail = Palette.Emissive("Taillight", new Color(0.8f, 0.05f, 0.05f), 1.2f);

            var car = Group(parent, "Car", pos, yaw);
            Box(car, "Body", new Vector3(0f, 0.58f, 0f), new Vector3(1.8f, 0.62f, 4.3f), paint);
            Box(car, "Cabin", new Vector3(0f, 1.13f, -0.25f), new Vector3(1.6f, 0.52f, 2.2f), paint);
            Box(car, "Windows", new Vector3(0f, 1.11f, -0.25f), new Vector3(1.62f, 0.38f, 2.22f), carGlass, false);
            Box(car, "Bumper_F", new Vector3(0f, 0.38f, 2.16f), new Vector3(1.82f, 0.22f, 0.1f), black, false);
            Box(car, "Bumper_R", new Vector3(0f, 0.38f, -2.16f), new Vector3(1.82f, 0.22f, 0.1f), black, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(car, "Headlight", new Vector3(0.6f * s, 0.68f, 2.152f), new Vector3(0.38f, 0.12f, 0.01f), head, false);
                Box(car, "Taillight", new Vector3(0.65f * s, 0.7f, -2.152f), new Vector3(0.3f, 0.12f, 0.01f), tail, false);
                Box(car, "Mirror", new Vector3(0.95f * s, 1.0f, 0.7f), new Vector3(0.12f, 0.1f, 0.18f), paint, false);
                for (int e = -1; e <= 1; e += 2)
                {
                    var wheelPos = new Vector3(0.82f * s, 0.33f, 1.35f * e);
                    Cyl(car, "Tyre", wheelPos, 0.66f, 0.24f, tyre, false, Quaternion.Euler(0f, 0f, 90f));
                    Cyl(car, "Hub", wheelPos + new Vector3(0.01f * s, 0f, 0f), 0.36f, 0.25f, chrome, false, Quaternion.Euler(0f, 0f, 90f));
                }
            }
            Knockable.Attach(car.gameObject, 1200f, 3f, isCar: true);    // drivable, and shunted when hit
            return car;
        }

        /// <summary>A car from a model: the body in one piece, and four wheels that turn.</summary>
        static Transform ModelCar(Transform parent, Vector3 pos, float yaw, Color color, string kind)
        {
            var paint = Palette.Get("CarPaint_" + ColorUtility.ToHtmlStringRGB(color), color, 0.85f, 0.35f);
            var car = Group(parent, "Car", pos, yaw);
            var body = ModelShapes.Place(car, kind, "Body", default, 0f, null, ("Paint", paint));
            Bounds all = ModelShapes.Size(kind, "Body"), wheel = ModelShapes.Size(kind, "Tyre");

            // Solid up to the bonnet, and again for the cabin. It starts high enough to clear a kerb
            bool low = kind == "Racer";
            const float Floor = 0.27f;
            float belt = low ? 0.85f : 0.95f, roof = Mathf.Min(all.max.y, 1.66f);
            float back = low ? -1.3f : -1.2f, front = low ? 0.1f : 0.6f;
            var lower = body.AddComponent<BoxCollider>();
            lower.center = new Vector3(0f, (Floor + belt) / 2f, all.center.z);
            lower.size = new Vector3(1.8f, belt - Floor, all.size.z);
            var cabin = body.AddComponent<BoxCollider>();
            cabin.center = new Vector3(0f, (belt + roof) / 2f - 0.01f, (back + front) / 2f);
            cabin.size = new Vector3(1.55f, roof - belt + 0.02f, front - back);

            // The wheel is modelled for the left
            for (int s = -1; s <= 1; s += 2)
                for (int e = -1; e <= 1; e += 2)
                    ModelShapes.Place(car, kind, "Tyre", new Vector3((0.96f - wheel.extents.x) * s, wheel.extents.y, 1.35f * e), s < 0 ? 0f : 180f);
            Knockable.Attach(car.gameObject, 1200f, 3f, isCar: true);
            return car;
        }

        public static void Tree(Transform parent, Vector3 pos, float size, System.Random rng)
        {
            var bark = Palette.Get("Bark", new Color(0.32f, 0.22f, 0.14f), 0.15f);
            var leaves = rng.NextDouble() < 0.5
                ? Palette.Get("TreeLeaf", new Color(0.18f, 0.42f, 0.16f), 0.15f)
                : Palette.Get("TreeLeafLight", new Color(0.3f, 0.52f, 0.2f), 0.15f);
            float turn = (float)rng.NextDouble() * 360f;
            var tr = Group(parent, "Tree", pos, turn);
            string kind = "Tree" + (1 + (int)(turn * 10f) % 4);
            if (ModelShapes.Has(kind))
            {
                var trunk = ModelShapes.Place(tr, kind, "Trunk", default, 0f, Vector3.one * size);
                var solid = trunk.AddComponent<MeshCollider>();
                solid.sharedMesh = trunk.GetComponent<MeshFilter>().sharedMesh;
                solid.convex = true;
                ModelShapes.Place(tr, kind, "Canopy", default, 0f, Vector3.one * size, ("Leaves", leaves));
                return;
            }
            Cyl(tr, "Trunk", new Vector3(0f, 1.3f * size, 0f), 0.28f * size, 2.6f * size, bark);
            Ball(tr, "Canopy", new Vector3(0f, 3.4f * size, 0f), new Vector3(2.8f, 2.4f, 2.8f) * size, leaves, false);
            Ball(tr, "Canopy", new Vector3(0.7f * size, 3.9f * size, 0.3f * size), new Vector3(1.9f, 1.8f, 1.9f) * size, leaves, false);
            Ball(tr, "Canopy", new Vector3(-0.6f * size, 3.0f * size, -0.5f * size), new Vector3(1.8f, 1.6f, 1.8f) * size, leaves, false);
        }

        /// <summary>Street light; the lamp arm reaches toward local +Z.</summary>
        public static void StreetLight(Transform parent, Vector3 pos, float yaw)
        {
            var pole = Palette.Get("PoleGrey", new Color(0.35f, 0.37f, 0.4f), 0.5f, 0.6f);
            var lamp = Palette.Emissive("StreetLamp", new Color(1f, 0.93f, 0.75f), 1.5f);
            var g = Group(parent, "StreetLight", pos, yaw);
            Cyl(g, "Pole", new Vector3(0f, 3f, 0f), 0.16f, 6f, pole);
            Box(g, "Arm", new Vector3(0f, 5.95f, 0.7f), new Vector3(0.1f, 0.1f, 1.4f), pole, false);
            Box(g, "Head", new Vector3(0f, 5.9f, 1.35f), new Vector3(0.32f, 0.12f, 0.55f), pole, false);
            Box(g, "Lamp", new Vector3(0f, 5.835f, 1.35f), new Vector3(0.26f, 0.02f, 0.45f), lamp, false);
            Knockable.Attach(g.gameObject, 120f, 2f);                       // a car can knock it over
        }

        /// <summary>Park bench; a seated person faces local +Z.</summary>
        public static void Bench(Transform parent, Vector3 pos, float yaw)
        {
            var wood = Palette.Get("BenchWood", new Color(0.55f, 0.36f, 0.2f), 0.3f);
            var iron = Palette.Get("Iron", new Color(0.12f, 0.12f, 0.13f), 0.4f, 0.5f);
            var g = Group(parent, "Bench", pos, yaw);
            Box(g, "Seat", new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.07f, 0.45f), wood);
            Box(g, "Back", new Vector3(0f, 0.75f, -0.22f), new Vector3(1.8f, 0.35f, 0.05f), wood, true, Quaternion.Euler(-10f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
                Box(g, "Leg", new Vector3(0.8f * s, 0.22f, 0f), new Vector3(0.06f, 0.44f, 0.45f), iron);
            Knockable.Attach(g.gameObject, 45f, 2f);
        }

        public static void Bin(Transform parent, Vector3 pos, Color color, string name = "Bin")
        {
            var mat = Palette.Get("Bin_" + ColorUtility.ToHtmlStringRGB(color), color, 0.4f);
            var g = Group(parent, name, pos);
            Cyl(g, "Body", new Vector3(0f, 0.45f, 0f), 0.5f, 0.9f, mat);
            Cyl(g, "Lid", new Vector3(0f, 0.92f, 0f), 0.54f, 0.05f, Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f), false);
            Knockable.Attach(g.gameObject, 15f, 1.5f);
        }

        /// <summary>Shopping trolley; the handle is at local -Z.</summary>
        public static void Trolley(Transform parent, Vector3 pos, float yaw)
        {
            var wire = Palette.Get("TrolleyWire", new Color(0.75f, 0.77f, 0.8f), 0.8f, 0.9f);
            var red = Palette.Get("TrolleyHandle", new Color(0.1f, 0.5f, 0.25f), 0.5f);
            var g = Group(parent, "Trolley", pos, yaw);
            Box(g, "Floor", new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.02f, 0.85f), wire);
            Box(g, "Side_L", new Vector3(-0.27f, 0.68f, 0f), new Vector3(0.02f, 0.45f, 0.85f), wire, false);
            Box(g, "Side_R", new Vector3(0.27f, 0.68f, 0f), new Vector3(0.02f, 0.45f, 0.85f), wire, false);
            Box(g, "Front", new Vector3(0f, 0.68f, 0.42f), new Vector3(0.55f, 0.45f, 0.02f), wire, false);
            Box(g, "Back", new Vector3(0f, 0.68f, -0.42f), new Vector3(0.55f, 0.45f, 0.02f), wire, false);
            Box(g, "Handle", new Vector3(0f, 1.0f, -0.5f), new Vector3(0.58f, 0.04f, 0.04f), red, false);
            Box(g, "Frame", new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.03f, 0.8f), wire, false);
            for (int s = -1; s <= 1; s += 2)
                for (int e = -1; e <= 1; e += 2)
                    Cyl(g, "Wheel", new Vector3(0.2f * s, 0.06f, 0.35f * e), 0.11f, 0.04f,
                        Palette.Get("Tyre", new Color(0.05f, 0.05f, 0.05f), 0.2f), false, Quaternion.Euler(0f, 0f, 90f));
        }

        public static void PointLight(Transform parent, Vector3 pos, float range, float intensity, Color color)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
            l.shadows = LightShadows.None;
        }

        /// <summary>A row of parking bays with lines and randomly parked cars. Bays run along X; cars face <paramref name="carYaw"/>.</summary>
        public static void ParkingRow(Transform parent, float x0, int bays, float zCenter, float depth, float y, float carYaw,
            float fill, System.Random rng)
        {
            var paint = Palette.Get("LinePaint", new Color(0.95f, 0.95f, 0.92f), 0.3f);
            for (int i = 0; i <= bays; i++)
                Box(parent, "BayLine", new Vector3(x0 + i * 2.5f, y + 0.006f, zCenter), new Vector3(0.08f, 0.01f, depth), paint, false);
            for (int i = 0; i < bays; i++)
                if (rng.NextDouble() < fill)
                    Car(parent, new Vector3(x0 + 1.25f + i * 2.5f, y, zCenter), carYaw, RandomCarColor(rng));
        }
    }
}
