using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// Four-level multi-storey car park east of the office (ground, two decks and an open roof).
    /// A ramp core on the west side has two lanes separated by walls:
    /// lane A (x 20..23) climbs north for 0→1 and 2→3, lane B (x 23..26) climbs south for 1→2.
    /// </summary>
    public static class CarParkBuilder
    {
        const float X0 = 20f, X1 = 48f, Z0 = -9.2f, Z1 = 25f;
        const float LevelH = 3f, Slab = 0.3f;
        const float RampZ0 = -6f, RampZ1 = 12f;
        const float LaneA0 = 20f, LaneSplit = 23f, LaneB1 = 26f;
        const int Levels = 4; // 0 = ground ... 3 = roof

        static Material concrete, deck, paint, yellow, sign;

        public static void Build(Transform parent, System.Random rng)
        {
            var t = Group(parent, "Car Park");
            concrete = Palette.Get("Concrete", new Color(0.62f, 0.62f, 0.6f), 0.12f);
            deck = Palette.Get("DeckSurface", new Color(0.36f, 0.37f, 0.39f), 0.2f);
            paint = Palette.Get("LinePaint", new Color(0.95f, 0.95f, 0.92f), 0.3f);
            yellow = Palette.Get("SafetyYellow", new Color(0.95f, 0.78f, 0.1f), 0.4f);
            sign = Palette.Get("ParkingBlue", new Color(0.08f, 0.3f, 0.7f), 0.4f);
            var strip = Palette.Emissive("CarParkStrip", new Color(0.9f, 0.95f, 1f), 1.3f);

            for (int L = 0; L < Levels; L++)
            {
                float y = L * LevelH;
                var lv = Group(t, L == Levels - 1 ? "Roof" : "Level " + L);

                if (L == 0)
                {
                    SlabPiece(lv, X0, X1, Z0, Z1, y);
                }
                else
                {
                    bool openA = L % 2 == 1; // the lane the previous ramp arrives through
                    SlabPiece(lv, LaneB1, X1, Z0, Z1, y);              // main deck
                    SlabPiece(lv, X0, LaneB1, Z0, RampZ0, y);           // south landing
                    SlabPiece(lv, X0, LaneB1, RampZ1, Z1, y);           // north landing
                    if (openA) SlabPiece(lv, LaneSplit, LaneB1, RampZ0, RampZ1, y);
                    else SlabPiece(lv, LaneA0, LaneSplit, RampZ0, RampZ1, y);

                    // Perimeter parapets
                    Parapet(lv, X0, X1, Z0, Z0, y);
                    Parapet(lv, X0, X1, Z1, Z1, y);
                    Parapet(lv, X1, X1, Z0, Z1, y);
                    Parapet(lv, X0, X0, Z0, RampZ0, y);
                    Parapet(lv, X0, X0, RampZ1, Z1, y);

                    // Guard rail across the far end of the ramp opening
                    float ox0 = openA ? LaneA0 : LaneSplit, ox1 = openA ? LaneSplit : LaneB1;
                    float railZ = openA ? RampZ0 : RampZ1;
                    Box(lv, "GuardRail", new Vector3((ox0 + ox1) / 2f, y + 0.55f, railZ), new Vector3(ox1 - ox0, 1.1f, 0.12f), yellow);
                }

                // Parking bays on the main deck: west row faces east, east row faces west
                for (int k = 0; k <= 13; k++)
                {
                    float zl = -8f + k * 2.5f;
                    Box(lv, "BayLine", new Vector3(28.8f, y + 0.006f, zl), new Vector3(5f, 0.01f, 0.08f), paint, false);
                    Box(lv, "BayLine", new Vector3(45.2f, y + 0.006f, zl), new Vector3(5f, 0.01f, 0.08f), paint, false);
                }
                Box(lv, "AisleArrow", new Vector3(37f, y + 0.006f, 8f), new Vector3(0.3f, 0.01f, 6f), yellow, false);
                for (int k = 0; k < 13; k++)
                {
                    float zc = -8f + 1.25f + k * 2.5f;
                    if (rng.NextDouble() < 0.55) Props.Car(lv, new Vector3(28.8f, y, zc), 90f, Props.RandomCarColor(rng));
                    if (rng.NextDouble() < 0.55) Props.Car(lv, new Vector3(45.2f, y, zc), -90f, Props.RandomCarColor(rng));
                }

                // Columns (stop under the next slab) and lighting
                if (L < Levels - 1)
                {
                    foreach (float cx in new[] { 26.2f, 31.5f, 42.5f, 47.75f })
                        foreach (float cz in new[] { -8.7f, -5.5f, 2f, 9.5f, 17f, 24.5f })
                        {
                            if (cx < 27f && cz > RampZ0 && cz < RampZ1) continue; // core wall is there
                            Box(lv, "Column", new Vector3(cx, y + (LevelH - Slab) / 2f, cz), new Vector3(0.5f, LevelH - Slab, 0.5f), concrete);
                        }
                    foreach (float sx in new[] { 34f, 40f })
                        NoShadows(Box(lv, "LightStrip", new Vector3(sx, y + LevelH - Slab - 0.02f, 8f), new Vector3(0.2f, 0.03f, 30f), strip, false));
                    Props.PointLight(lv, new Vector3(37f, y + 2.4f, 8f), 20f, 0.9f, new Color(0.92f, 0.96f, 1f));
                }

                // Level marker on the end of the lane divider
                Label(lv, "LevelSign", L == Levels - 1 ? "ROOF" : (L == 0 ? "GROUND" : "LEVEL " + L),
                    new Vector3(LaneSplit, y + (L == Levels - 1 ? 0.6f : 2f), RampZ0 - 0.12f), 0f, 0.05f, new Color(1f, 0.85f, 0.2f));
            }

            // Ramps
            Ramp(t, (LaneA0 + LaneSplit) / 2f, 0f, true);
            Ramp(t, (LaneSplit + LaneB1) / 2f, LevelH, false);
            Ramp(t, (LaneA0 + LaneSplit) / 2f, 2f * LevelH, true);

            // Ramp core walls, from the ground to 1 m above the roof
            float wallH = (Levels - 1) * LevelH + 1f;
            foreach (float wx in new[] { LaneA0, LaneSplit, LaneB1 })
                Box(t, "CoreWall", new Vector3(wx, wallH / 2f, (RampZ0 + RampZ1) / 2f), new Vector3(0.2f, wallH, RampZ1 - RampZ0), concrete);
            for (int k = 0; k < Levels - 1; k++)
                Box(t, "CoreStripe", new Vector3(LaneA0 - 0.11f, k * LevelH + 1.2f, (RampZ0 + RampZ1) / 2f), new Vector3(0.02f, 0.25f, RampZ1 - RampZ0), yellow, false);

            // Big "P" sign on the front
            Box(t, "SignPanel", new Vector3(30f, 5f, Z0 - 0.15f), new Vector3(2.6f, 2.6f, 0.1f), sign, false);
            Label(t, "SignP", "P", new Vector3(30f, 5.05f, Z0 - 0.21f), 0f, 0.3f, Color.white);
            Box(t, "NamePanel", new Vector3(38f, 4.5f, Z0 - 0.15f), new Vector3(6.5f, 0.9f, 0.1f), sign, false);
            Label(t, "SignText", "CAR PARK  ·  OPEN 24 HRS", new Vector3(38f, 4.5f, Z0 - 0.21f), 0f, 0.045f, Color.white);
            Box(t, "EntranceBarrier", new Vector3(37f, 1f, Z0 + 0.4f), new Vector3(3.5f, 0.08f, 0.08f), yellow, false);
            Box(t, "BarrierPost", new Vector3(35.1f, 0.55f, Z0 + 0.4f), new Vector3(0.3f, 1.1f, 0.3f), yellow);
        }

        static void SlabPiece(Transform parent, float x0, float x1, float z0, float z1, float topY)
        {
            Box(parent, "Slab", new Vector3((x0 + x1) / 2f, topY - Slab / 2f, (z0 + z1) / 2f),
                new Vector3(x1 - x0, Slab, z1 - z0), deck);
        }

        static void Parapet(Transform parent, float x0, float x1, float z0, float z1, float y)
        {
            bool alongX = Mathf.Approximately(z0, z1);
            var size = alongX ? new Vector3(x1 - x0 + 0.2f, 1.1f, 0.2f) : new Vector3(0.2f, 1.1f, z1 - z0 + 0.2f);
            Box(parent, "Parapet", new Vector3((x0 + x1) / 2f, y + 0.55f, (z0 + z1) / 2f), size, concrete);
            var stripeSize = alongX ? new Vector3(x1 - x0 + 0.22f, 0.12f, 0.22f) : new Vector3(0.22f, 0.12f, z1 - z0 + 0.22f);
            Box(parent, "ParapetStripe", new Vector3((x0 + x1) / 2f, y + 0.9f, (z0 + z1) / 2f), stripeSize, yellow, false);
        }

        /// <summary>A ramp climbing one level along the ramp core. Its top surface meets both slabs.</summary>
        static void Ramp(Transform parent, float cx, float yLow, bool climbsNorth)
        {
            float run = RampZ1 - RampZ0;
            float angle = Mathf.Atan2(LevelH, run) * Mathf.Rad2Deg;
            float length = Mathf.Sqrt(run * run + LevelH * LevelH) + 0.4f;
            float drop = Slab / 2f / Mathf.Cos(angle * Mathf.Deg2Rad);
            var pos = new Vector3(cx, yLow + LevelH / 2f - drop, (RampZ0 + RampZ1) / 2f);
            var rot = Quaternion.Euler(climbsNorth ? -angle : angle, 0f, 0f);
            Box(parent, "Ramp", pos, new Vector3(LaneSplit - LaneA0 - 0.2f, Slab, length), deck, true, rot);
            var arrow = Box(parent, "RampArrow", pos + rot * new Vector3(0f, Slab / 2f + 0.006f, 0f), new Vector3(0.25f, 0.01f, 5f), paint, false, rot);
            arrow.name = climbsNorth ? "RampArrow_North" : "RampArrow_South";
        }
    }
}
