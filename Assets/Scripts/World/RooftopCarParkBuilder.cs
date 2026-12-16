using UnityEngine;
using static OfficeSupply.Shapes;
using P = OfficeSupply.TownPlan;

namespace OfficeSupply
{
    /// <summary>
    /// Car park on the roof of a low block west of the main road: a storage block at the back, shop units along the
    /// front (built separately by <see cref="ShopUnitBuilder"/>), and a deck on top reached by a ramp from Hill Road.
    /// Works in world coordinates from <see cref="TownPlan"/>.
    /// </summary>
    public static class RooftopCarParkBuilder
    {
        const float Slab = 0.3f, ShopsX0 = -80f;

        public static void Build(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Rooftop Car Park");
            var concrete = Palette.Get("Concrete", new Color(0.62f, 0.62f, 0.6f), 0.12f);
            var deck = Palette.Get("DeckSurface", new Color(0.36f, 0.37f, 0.39f), 0.2f);
            var paint = Palette.Get("LinePaint", new Color(0.95f, 0.95f, 0.92f), 0.3f);
            var bayGreen = Palette.Get("BayGreen", new Color(0.25f, 0.55f, 0.35f), 0.25f);
            var yellow = Palette.Get("SafetyYellow", new Color(0.95f, 0.78f, 0.1f), 0.4f);
            var sign = Palette.Get("ParkingBlue", new Color(0.08f, 0.3f, 0.7f), 0.4f);
            var shutter = Palette.Get("Shutter", new Color(0.55f, 0.57f, 0.6f), 0.5f, 0.5f);
            float x0 = P.RoofParkX0, x1 = P.RoofParkX1, z0 = P.RoofParkZ0, z1 = P.RoofParkZ1, top = P.RoofParkH;
            float rx0 = P.RoofParkRampX0, cz = (z0 + z1) / 2f;
            float under = top - Slab;

            // Storage block behind the shops
            Box(t, "StorageBlock", new Vector3((x0 + ShopsX0) / 2f, under / 2f, cz), new Vector3(ShopsX0 - x0, under, z1 - z0), concrete);
            for (int i = 0; i < 2; i++)
                Box(t, "RollerShutter", new Vector3(x0 + 4f + i * 6f, 1.6f, z0 - 0.02f), new Vector3(3.5f, 3.2f, 0.04f), shutter, false);

            // Deck over the storage block and the shops, plus a landing at the top of the ramp
            Box(t, "Deck", new Vector3((x0 + x1) / 2f, top - Slab / 2f, cz), new Vector3(x1 - x0, Slab, z1 - z0), deck);
            const float landing = 4f;
            Box(t, "Landing", new Vector3((rx0 + x0) / 2f, top - Slab / 2f, z0 + landing / 2f), new Vector3(x0 - rx0, Slab, landing), deck);
            foreach (float x in new[] { rx0 + 0.3f, x0 - 0.3f })
                Box(t, "LandingColumn", new Vector3(x, under / 2f, z0 + 0.3f), new Vector3(0.4f, under, 0.4f), concrete);

            // Parapets (open where the landing joins the deck)
            Parapet(t, x0, x1, z1, z1, top, concrete, yellow);
            Parapet(t, rx0, x1, z0, z0, top, concrete, yellow);
            Parapet(t, x1, x1, z0, z1, top, concrete, yellow);
            Parapet(t, x0, x0, z0 + landing, z1, top, concrete, yellow);
            Parapet(t, rx0, rx0, z0, z0 + landing, top, concrete, yellow);

            // Ramp from Hill Road up the west side, climbing south
            float run = (z1 + 0f) - (z0 + landing), rise = top;
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float length = Mathf.Sqrt(run * run + rise * rise) + 0.4f;
            float drop = Slab / 2f / Mathf.Cos(angle * Mathf.Deg2Rad);
            var rot = Quaternion.Euler(angle, 0f, 0f);
            var rampPos = new Vector3((rx0 + x0) / 2f, rise / 2f - drop, (z1 + z0 + landing) / 2f);
            Box(t, "Ramp", rampPos, new Vector3(x0 - rx0, Slab, length), deck, true, rot);
            Box(t, "RampWall", rampPos + rot * new Vector3(-(x0 - rx0) / 2f + 0.1f, 0.55f + Slab / 2f, 0f), new Vector3(0.2f, 1.1f, length), concrete, true, rot);
            Box(t, "RampArrow", rampPos + rot * new Vector3(0f, Slab / 2f + 0.006f, 0f), new Vector3(0.25f, 0.01f, 5f), paint, false, rot);
            Box(t, "RampSignPanel", new Vector3(rx0 - 0.15f, 2.2f, z1 - 1f), new Vector3(0.1f, 0.7f, 2.4f), sign, false);
            Label(t, "RampSignText", "ROOFTOP PARKING", new Vector3(rx0 - 0.21f, 2.2f, z1 - 1f), 90f, 0.025f, Color.white);
            Box(t, "RampSignPost", new Vector3(rx0 - 0.15f, 0.9f, z1 - 1f), new Vector3(0.08f, 1.8f, 0.08f), concrete, false);

            // Three rows of green bays, cars facing east or west
            (float cx, float yaw)[] rows = { (x0 + 2.5f, -90f), (-82.5f, 90f), (-77.5f, -90f) };
            for (float z = z0 + 5f; z < z1 - 2.4f; z += 2.5f)
                foreach (var row in rows)
                {
                    Box(t, "Bay", new Vector3(row.cx, top + 0.004f, z + 1.25f), new Vector3(4.8f, 0.01f, 2.3f), bayGreen, false);
                    Box(t, "BayLine", new Vector3(row.cx, top + 0.006f, z), new Vector3(5f, 0.01f, 0.1f), paint, false);
                    if (rng.NextDouble() < 0.45)
                        Props.Car(t, new Vector3(row.cx, top, z + 1.25f), row.yaw, Props.RandomCarColor(rng));
                }
            Props.StreetLight(t, new Vector3(x1 - 0.5f, top, -60f), -90f);
            Props.StreetLight(t, new Vector3(x1 - 0.5f, top, -80f), -90f);

            // "P" sign on the north edge, facing Hill Road
            Box(t, "PSignPanel", new Vector3(-90f, top + 1.9f, z1 + 0.2f), new Vector3(1.8f, 1.8f, 0.1f), sign, false);
            Label(t, "PSign", "P", new Vector3(-90f, top + 1.95f, z1 + 0.26f), 180f, 0.2f, Color.white);
            Box(t, "PSignPost", new Vector3(-90f, top + 0.6f, z1 + 0.2f), new Vector3(0.1f, 1.2f, 0.1f), concrete, false);
        }

        static void Parapet(Transform t, float x0, float x1, float z0, float z1, float y, Material wall, Material stripe)
        {
            bool alongX = Mathf.Approximately(z0, z1);
            var size = alongX ? new Vector3(x1 - x0 + 0.25f, 1.1f, 0.25f) : new Vector3(0.25f, 1.1f, z1 - z0 + 0.25f);
            Box(t, "Parapet", new Vector3((x0 + x1) / 2f, y + 0.55f, (z0 + z1) / 2f), size, wall);
            var s = alongX ? new Vector3(x1 - x0 + 0.27f, 0.12f, 0.27f) : new Vector3(0.27f, 0.12f, z1 - z0 + 0.27f);
            Box(t, "ParapetStripe", new Vector3((x0 + x1) / 2f, y + 0.9f, (z0 + z1) / 2f), s, stripe, false);
        }
    }
}
