using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;
using P = OfficeSupply.TownPlan;

namespace OfficeSupply
{
    /// <summary>
    /// A green mesh fence round the whole town (<see cref="TownPlan.FenceX0"/>..<see cref="TownPlan.FenceZ1"/>), with
    /// a roadblock wherever a road leaves it (<see cref="TownPlan.Roadblocks"/>). Both are solid, so the player
    /// stays inside the town. Everything is on the Ignore Raycast layer so the camera never snaps onto it.
    /// </summary>
    public static class FenceBuilder
    {
        const float Height = 2.2f, PostGap = 2.5f, Ground = -0.15f;
        static Material post, mesh, concrete, red, white, orange, amber, signMat;

        public static void Build(Transform t, System.Random rng)
        {
            post = Palette.Get("FencePost", new Color(0.13f, 0.25f, 0.16f), 0.45f, 0.5f);
            mesh = Palette.Transparent("FenceMesh", new Color(0.12f, 0.22f, 0.14f, 0.45f));
            concrete = Palette.Get("Concrete", new Color(0.62f, 0.62f, 0.6f), 0.12f);
            red = Palette.Get("BarrierRed", new Color(0.8f, 0.08f, 0.06f), 0.4f);
            white = Palette.Get("White", new Color(0.93f, 0.93f, 0.92f), 0.5f);
            orange = Palette.Get("ConeOrange", new Color(1f, 0.45f, 0.05f), 0.4f);
            amber = Palette.Emissive("BarrierLamp", new Color(1f, 0.6f, 0.05f), 2f);
            signMat = Palette.Get("SignRed", new Color(0.75f, 0.05f, 0.05f), 0.4f);

            // Each side: fixed coordinate, range along it, yaw that turns local +Z inwards
            Side(t, "North", true, P.FenceZ1, P.FenceX0, P.FenceX1, 180f);
            Side(t, "South", true, P.FenceZ0, P.FenceX0, P.FenceX1, 0f);
            Side(t, "West", false, P.FenceX0, P.FenceZ0, P.FenceZ1, 90f);
            Side(t, "East", false, P.FenceX1, P.FenceZ0, P.FenceZ1, -90f);
            SetLayerRecursive(t.gameObject, 2);
        }

        /// <summary>One side of the fence, broken where roads cross it; each break gets a roadblock.</summary>
        static void Side(Transform parent, string name, bool alongX, float fixedCoord, float from, float to, float yaw)
        {
            var side = Group(parent, name);
            var gaps = new List<(float a, float b, string road)>();
            foreach (var r in P.Roadblocks)
            {
                if (alongX && r.RunsAlongX && Mathf.Approximately(r.Z0, fixedCoord)) gaps.Add((r.X0, r.X1, r.Name));
                if (!alongX && !r.RunsAlongX && Mathf.Approximately(r.X0, fixedCoord)) gaps.Add((r.Z0, r.Z1, r.Name));
            }
            gaps.Sort((p, q) => p.a.CompareTo(q.a));

            float cursor = from;
            foreach (var g in gaps)
            {
                Segment(side, alongX, fixedCoord, cursor, g.a, yaw);
                Roadblock(side, alongX, fixedCoord, g.a, g.b, yaw, g.road);
                cursor = g.b;
            }
            Segment(side, alongX, fixedCoord, cursor, to, yaw);
        }

        static Vector3 At(bool alongX, float fixedCoord, float along, float y)
            => alongX ? new Vector3(along, y, fixedCoord) : new Vector3(fixedCoord, y, along);

        /// <summary>Fence between two points along a side: posts, top and bottom rails, and a see-through mesh panel.</summary>
        static void Segment(Transform parent, bool alongX, float fixedCoord, float a, float b, float yaw)
        {
            float len = b - a;
            if (len < 0.1f) return;
            var g = Group(parent, "FenceRun", At(alongX, fixedCoord, (a + b) / 2f, 0f), yaw);
            float h = Height - Ground;
            Box(g, "Mesh", new Vector3(0f, Ground + h / 2f, 0f), new Vector3(len, h, 0.04f), mesh);
            Box(g, "TopRail", new Vector3(0f, Height - 0.05f, 0f), new Vector3(len, 0.08f, 0.08f), post, false);
            Box(g, "BottomRail", new Vector3(0f, 0.15f, 0f), new Vector3(len, 0.08f, 0.08f), post, false);
            int posts = Mathf.Max(1, Mathf.CeilToInt(len / PostGap));
            for (int i = 0; i <= posts; i++)
            {
                float x = -len / 2f + len * i / posts;
                Box(g, "Post", new Vector3(x, Ground + (h + 0.1f) / 2f, 0f), new Vector3(0.1f, h + 0.1f, 0.1f), post, false);
            }
        }

        /// <summary>
        /// Closes a road where it crosses the fence: concrete blocks on the fence line, striped barriers with amber lamps
        /// just inside, a "ROAD CLOSED" sign and a few cones. An invisible wall stops the player jumping over.
        /// </summary>
        static void Roadblock(Transform parent, bool alongX, float fixedCoord, float a, float b, float yaw, string road)
        {
            float width = b - a;
            var g = Group(parent, "Roadblock (" + road + ")", At(alongX, fixedCoord, (a + b) / 2f, 0f), yaw);
            const float y0 = OutsideBuilder.RoadY;

            // Concrete blocks end to end across the road
            int blocks = Mathf.CeilToInt(width / 2f);
            float blockLen = width / blocks;
            for (int i = 0; i < blocks; i++)
            {
                float x = -width / 2f + blockLen * (i + 0.5f);
                Box(g, "BarrierBase", new Vector3(x, y0 + 0.2f, 0f), new Vector3(blockLen - 0.05f, 0.4f, 0.6f), concrete);
                Box(g, "BarrierTop", new Vector3(x, y0 + 0.6f, 0f), new Vector3(blockLen - 0.05f, 0.45f, 0.28f), concrete);
                Box(g, "BarrierStripe", new Vector3(x, y0 + 0.62f, 0.15f), new Vector3(blockLen * 0.45f, 0.12f, 0.01f), red, false);
            }
            var wall = new GameObject("BlockerWall");
            wall.transform.SetParent(g, false);
            wall.transform.localPosition = new Vector3(0f, y0 + Height / 2f + 0.3f, 0f);
            wall.AddComponent<BoxCollider>().size = new Vector3(width, Height + 0.6f, 0.6f);

            // Two striped barrier boards on legs, just inside
            float boardLen = width / 2f - 0.6f;
            foreach (int s in new[] { -1, 1 })
            {
                float cx = s * (width / 4f);
                var board = Group(g, "BarrierBoard", new Vector3(cx, y0, 1.6f));
                Box(board, "Board", new Vector3(0f, 1f, 0f), new Vector3(boardLen, 0.25f, 0.04f), white, false);
                int stripes = Mathf.Max(2, Mathf.RoundToInt(boardLen / 0.6f));
                for (int k = 0; k < stripes; k += 2)
                {
                    float sx = -boardLen / 2f + boardLen * (k + 0.5f) / stripes;
                    Box(board, "Stripe", new Vector3(sx, 1f, 0.025f), new Vector3(boardLen / stripes, 0.25f, 0.01f), red, false);
                }
                foreach (int e in new[] { -1, 1 })
                {
                    float lx = e * (boardLen / 2f - 0.2f);
                    Box(board, "Leg", new Vector3(lx, 0.5f, 0.15f), new Vector3(0.06f, 1.05f, 0.06f), white, false, Quaternion.Euler(-12f, 0f, 0f));
                    Box(board, "Leg", new Vector3(lx, 0.5f, -0.15f), new Vector3(0.06f, 1.05f, 0.06f), white, false, Quaternion.Euler(12f, 0f, 0f));
                    NoShadows(Ball(board, "Lamp", new Vector3(lx, 1.22f, 0f), Vector3.one * 0.16f, amber, false));
                }
            }

            // "ROAD CLOSED" sign in the middle, facing into the town
            var sign = Group(g, "RoadClosedSign", new Vector3(0f, y0, 2.4f));
            Box(sign, "Post", new Vector3(0f, 0.8f, -0.05f), new Vector3(0.08f, 1.6f, 0.08f), post, false);
            Box(sign, "Plate", new Vector3(0f, 1.8f, 0f), new Vector3(1.6f, 0.9f, 0.05f), white, false);
            Box(sign, "Border", new Vector3(0f, 1.8f, -0.01f), new Vector3(1.75f, 1.05f, 0.04f), signMat, false);
            Label(sign, "Text", "ROAD\nCLOSED", new Vector3(0f, 1.8f, 0.03f), 180f, 0.035f, Color.black);

            // Cones fanned out in front
            for (int i = 0; i < 5; i++)
            {
                float x = -width / 2f + 0.8f + (width - 1.6f) * i / 4f;
                var c = new Vector3(x, y0, 3.6f + (i % 2) * 0.6f);
                Box(g, "ConeBase", c + new Vector3(0f, 0.02f, 0f), new Vector3(0.4f, 0.04f, 0.4f), orange, false);
                Cyl(g, "Cone", c + new Vector3(0f, 0.36f, 0f), 0.22f, 0.64f, orange, false);
                Cyl(g, "ConeBand", c + new Vector3(0f, 0.42f, 0f), 0.2f, 0.12f, white, false);
            }
        }
    }
}
