using System.Collections.Generic;
using UnityEngine;
using static OfficeSupply.Shapes;

namespace OfficeSupply
{
    /// <summary>Body armour and bundles of cash, for the pickups and the vendors' displays.</summary>
    public static class LootBuilder
    {
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();

        /// <summary>Saved with the scene when that's being built; while playing it's made on the spot, so no assets are written.</summary>
        static Material Mat(string name, Color colour, float smoothness = 0.3f)
        {
            if (!Application.isPlaying) return Palette.Get(name, colour, smoothness);
            if (made.TryGetValue(name, out var m) && m != null) return m;
            return made[name] = Palette.Create(name, new Palette.Spec { color = colour, smoothness = smoothness, emission = Color.black });
        }

        /// <summary>A bulletproof vest, about half a metre tall, centred on the parent.</summary>
        public static Transform Vest(Transform parent)
        {
            Material cloth = Mat("VestNavy", new Color(0.08f, 0.12f, 0.25f)), plate = Mat("VestPlate", new Color(0.13f, 0.18f, 0.34f)), strap = Mat("VestStrap", new Color(0.05f, 0.05f, 0.07f));
            var g = Group(parent, "Vest");
            foreach (int s in new[] { -1, 1 })
            {
                Box(g, "Panel", new Vector3(0f, -0.04f, s * 0.1f), new Vector3(0.42f, 0.4f, 0.06f), cloth, false);
                Box(g, "Plate", new Vector3(0f, -0.02f, s * 0.14f), new Vector3(0.3f, 0.27f, 0.03f), plate, false);
                foreach (int e in new[] { -1, 1 })
                    Box(g, "Yoke", new Vector3(e * 0.13f, 0.2f, s * 0.08f), new Vector3(0.11f, 0.12f, 0.06f), cloth, false, Quaternion.Euler(-s * 25f, 0f, 0f));
            }
            foreach (int e in new[] { -1, 1 })
            {
                Box(g, "Shoulder", new Vector3(e * 0.13f, 0.26f, 0f), new Vector3(0.11f, 0.04f, 0.16f), strap, false);
                Box(g, "Side", new Vector3(e * 0.2f, -0.1f, 0f), new Vector3(0.03f, 0.2f, 0.18f), strap, false);
            }
            for (int i = 0; i < 3; i++) Box(g, "Pouch", new Vector3(-0.12f + i * 0.12f, -0.18f, 0.15f), new Vector3(0.1f, 0.1f, 0.05f), strap, false);
            return g;
        }

        /// <summary>A bundle of notes in a paper band.</summary>
        public static Transform Cash(Transform parent)
        {
            Material note = Mat("CashGreen", new Color(0.25f, 0.6f, 0.3f)), dark = Mat("CashDark", new Color(0.12f, 0.38f, 0.17f)), band = Mat("CashBand", new Color(0.95f, 0.93f, 0.85f));
            var g = Group(parent, "Cash");
            for (int i = 0; i < 5; i++)
                Box(g, "Notes", new Vector3(0.004f * (i % 2), -0.06f + i * 0.03f, 0.004f * (i % 3)), new Vector3(0.36f, 0.026f, 0.17f), i % 2 == 0 ? note : dark, false);
            Box(g, "Band", Vector3.zero, new Vector3(0.08f, 0.16f, 0.185f), band, false);
            foreach (int s in new[] { -1, 1 }) Label(g, "Dollar", "$", new Vector3(0f, 0.28f, s * 0.004f), s > 0 ? 180f : 0f, 0.045f, new Color(0.35f, 1f, 0.45f));
            return g;
        }

        // ------------------------------------------------------------------ the vendors' corners of their shops
        static readonly Color Pink = new Color(1f, 0.36f, 0.72f);

        public static string Title(Trade trade) => trade == Trade.Guns ? "GUNS" : trade == Trade.Armour ? "BODY ARMOUR" : "MELEE WEAPONS";

        /// <summary>A sign over the shop window, and stock on a board behind the counter. Built with the shop, so it breaks with it.</summary>
        public static void Corner(Transform shop, Trade trade, float w, float d)
        {
            float hz = d / 2f;
            var black = Palette.Get("BlackPlastic", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            var board = Palette.Get("VendorBoard", new Color(0.2f, 0.2f, 0.23f), 0.2f);
            var glow = Palette.Emissive("VendorPink", Pink, 1.4f);
            string title = Title(trade);

            void Sign(string name, float y, float z, float width, float height, string text)
            {
                Box(shop, name, new Vector3(0.6f, y, z), new Vector3(width, height, 0.05f), black, false);
                foreach (int s in new[] { -1, 1 }) Box(shop, name + "Tube", new Vector3(0.6f, y + s * height / 2f, z + 0.03f), new Vector3(width, 0.04f, 0.04f), glow, false);
                Label(shop, name + "Text", text, new Vector3(0.6f, y, z + 0.035f), 180f, Mathf.Min(height * 0.11f, (width - 0.3f) / (text.Length * 6.4f)), Pink);
            }
            Sign("VendorSign", 2.62f, hz + 0.05f, 4f, 0.46f, title + " SOLD HERE");
            Sign("VendorTitle", 3.2f, -hz + 0.28f, 3.4f, 0.5f, title);

            var wall = Group(shop, "VendorStock", new Vector3(0f, 0f, -hz + 0.25f));
            Box(wall, "Pegboard", new Vector3(0f, 2.05f, 0f), new Vector3(4.6f, 1.7f, 0.04f), board, false);
            if (trade == Trade.Armour)
            {
                for (int i = 0; i < 5; i++) Vest(wall).localPosition = new Vector3(-1.8f + i * 0.9f, i % 2 == 0 ? 2.35f : 1.8f, 0.2f);
                return;
            }
            var hand = Group(wall, "Hand");
            int at = 0;
            foreach (var weapon in WeaponBuilder.Build(hand))
            {
                if (weapon.melee != (trade == Trade.Melee)) continue;
                var t = weapon.model.transform;
                weapon.model.SetActive(true);
                t.SetParent(wall, false);
                t.localRotation = Quaternion.Euler(0f, 90f, 0f);            // hung up side on
                t.localPosition = new Vector3(-1.75f + (at % 3) * 1.45f, 2.65f - (at / 3) * 0.55f, 0.08f);
                at++;
            }
            Object.DestroyImmediate(hand.gameObject);
        }
    }
}
