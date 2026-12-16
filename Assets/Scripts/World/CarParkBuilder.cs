using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>
    /// Four-level multi-storey car park beside the gym (ground, two decks and an open roof),
    /// entered from the road to the north at its north-west corner.
    /// A ramp core on the west side has two lanes separated by walls:
    /// lane A climbs north for levels 0→1 and 2→3, lane B climbs south for 1→2.
    /// </summary>
    public static class CarParkBuilder
    {
        public const float X0 = TownPlan.MscpX0, X1 = TownPlan.MscpX1, Z0 = TownPlan.MscpZ0, Z1 = TownPlan.MscpZ1;
        const float LevelH = 3f, Slab = 0.3f;
        const float RampZ0 = Z0 + 3f, RampZ1 = Z1 - 3f;               // 18 m ramps with 3 m landings
        const float LaneA0 = X0, LaneSplit = X0 + 3f, LaneB1 = X0 + 6f; // ramp core
        const float RowW = LaneB1 + 2.7f, RowE = X1 - 2.65f;            // car centres in the two bay rows
        const float AisleX = (RowW + RowE) / 2f;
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

            float[] bayLines = new float[(int)((Z1 - Z0 - 1f) / 2.5f) + 1];
            for (int k = 0; k < bayLines.Length; k++) bayLines[k] = Z0 + 0.5f + k * 2.5f;
            var columnZ = new System.Collections.Generic.List<float>();
            for (int k = 0; k < bayLines.Length; k += 3) columnZ.Add(bayLines[k]);
            float[] columnX = { LaneB1 + 0.2f, RowW + 2.6f, RowE - 2.55f, X1 - 0.25f };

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

                // Two rows of bays on the main deck: west row faces east, east row faces west
                foreach (float zl in bayLines)
                {
                    Box(lv, "BayLine", new Vector3(RowW, y + 0.006f, zl), new Vector3(5f, 0.01f, 0.08f), paint, false);
                    Box(lv, "BayLine", new Vector3(RowE, y + 0.006f, zl), new Vector3(5f, 0.01f, 0.08f), paint, false);
                }
                Box(lv, "AisleLine", new Vector3(AisleX, y + 0.006f, (Z0 + Z1) / 2f), new Vector3(0.2f, 0.01f, Z1 - Z0 - 4f), yellow, false);
                for (int k = 0; k < bayLines.Length - 1; k++)
                {
                    float zc = bayLines[k] + 1.25f;
                    if (rng.NextDouble() < 0.55) Props.Car(lv, new Vector3(RowW, y, zc), 90f, Props.RandomCarColor(rng));
                    if (rng.NextDouble() < 0.55) Props.Car(lv, new Vector3(RowE, y, zc), -90f, Props.RandomCarColor(rng));
                }

                if (L < Levels - 1)
                {
                    foreach (float cx in columnX)
                        foreach (float cz in columnZ)
                            Box(lv, "Column", new Vector3(cx, y + (LevelH - Slab) / 2f, cz), new Vector3(0.5f, LevelH - Slab, 0.5f), concrete);
                    foreach (float sx in new[] { AisleX - 2.5f, AisleX + 2.5f })
                        NoShadows(Box(lv, "LightStrip", new Vector3(sx, y + LevelH - Slab - 0.02f, (Z0 + Z1) / 2f), new Vector3(0.2f, 0.03f, Z1 - Z0 - 2f), strip, false));
                    Props.PointLight(lv, new Vector3(AisleX, y + 2.4f, (Z0 + Z1) / 2f), 18f, 0.9f, new Color(0.92f, 0.96f, 1f));
                }

                Label(lv, "LevelSign", L == Levels - 1 ? "ROOF" : (L == 0 ? "GROUND" : "LEVEL " + L),
                    new Vector3(LaneSplit, y + (L == Levels - 1 ? 0.6f : 2f), RampZ0 - 0.12f), 0f, 0.05f, new Color(1f, 0.85f, 0.2f));
            }

            Ramp(t, (LaneA0 + LaneSplit) / 2f, 0f, true);
            Ramp(t, (LaneSplit + LaneB1) / 2f, LevelH, false);
            Ramp(t, (LaneA0 + LaneSplit) / 2f, 2f * LevelH, true);

            // Ramp core walls, from the ground to 1 m above the roof. The west wall faces the road.
            float wallH = (Levels - 1) * LevelH + 1f;
            foreach (float wx in new[] { LaneA0, LaneSplit, LaneB1 })
                Box(t, "CoreWall", new Vector3(wx, wallH / 2f, (RampZ0 + RampZ1) / 2f), new Vector3(0.2f, wallH, RampZ1 - RampZ0), concrete);

            // Signs on the north face, read from the road (looking south)
            float signZ = Z1 + 0.2f;
            Box(t, "SignPanel", new Vector3(X1 - 4f, 5.5f, signZ), new Vector3(2.6f, 2.6f, 0.1f), sign, false);
            Label(t, "SignP", "P", new Vector3(X1 - 4f, 5.55f, signZ + 0.06f), 180f, 0.3f, Color.white);
            Box(t, "NamePanel", new Vector3(28f, 3.55f, signZ), new Vector3(7f, 0.9f, 0.1f), sign, false);
            Label(t, "SignText", "CAR PARK  ·  OPEN 24 HRS", new Vector3(28f, 3.55f, signZ + 0.06f), 180f, 0.045f, Color.white);

            // Entrance at the north-west corner, over the ramp core's north landing
            Box(t, "BarrierArm", new Vector3(X0 + 3f, 1f, Z1 - 0.6f), new Vector3(5.4f, 0.08f, 0.08f), yellow, false);
            Box(t, "BarrierPost", new Vector3(X0 + 5.85f, 0.55f, Z1 - 0.6f), new Vector3(0.3f, 1.1f, 0.3f), yellow);
            Box(t, "EntrancePanel", new Vector3(X0 + 3f, 3.55f, signZ), new Vector3(2.4f, 0.6f, 0.1f), sign, false);
            Label(t, "EntranceText", "ENTRANCE", new Vector3(X0 + 3f, 3.55f, signZ + 0.06f), 180f, 0.035f, Color.white);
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
            Box(parent, "RampArrow", pos + rot * new Vector3(0f, Slab / 2f + 0.006f, 0f), new Vector3(0.25f, 0.01f, 5f), paint, false, rot);
        }
    }
}
