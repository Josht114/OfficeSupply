using System;
using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// The people selling guns, body armour and melee weapons from behind the counter in some of the shops (chosen in
    /// <see cref="TownPlan.Vendors"/>): E at the counter opens a price list, worked with the keys, a gamepad or the mouse.
    /// </summary>
    public class Vendors : MonoBehaviour
    {
        sealed class Seller
        {
            public Trade Trade;
            public Vector3 Counter;             // where customers stand
            public GameObject Model;
        }

        struct Item
        {
            public string Name, Note;
            public int Price;
            public Action Buy;                  // null if there's no point buying it
        }

        static readonly Dictionary<string, int> Prices = new Dictionary<string, int>
        {
            ["Revolver"] = 200, ["Submachine gun"] = 300, ["Assault rifle"] = 600, ["Shotgun"] = 400, ["Sniper rifle"] = 800, ["Minigun"] = 2000, ["Rocket launcher"] = 1500, ["Flamethrower"] = 1000,
            ["Baseball bat"] = 50, ["Crowbar"] = 75, ["Sledgehammer"] = 250, ["Katana"] = 400, ["Laser sword"] = 1500,
        };

        static Vendors instance;
        public static bool IsOpen => instance != null && instance.open != null;

        static readonly Color Pink = new Color(1f, 0.45f, 0.78f);

        readonly List<Seller> sellers = new List<Seller>();
        readonly List<Item> items = new List<Item>();
        VehicleControl control;
        Gun gun;
        Seller open, near;
        int at, openedFrame, closeFrame;
        float lastStep;
        GUIStyle title, row, right, hint, prompt;

        public static void Begin(VehicleControl control)
        {
            var v = new GameObject("Vendors").AddComponent<Vendors>();
            instance = v;
            v.control = control;
            v.gun = control.player.GetComponent<Gun>();
            foreach (var shop in TownPlan.Shops)
            {
                var trade = TownPlan.VendorIn(shop.Sign);
                if (trade == Trade.None) continue;
                var turn = Quaternion.Euler(0f, shop.At.Yaw, 0f);
                var centre = new Vector3(shop.At.X, 0f, shop.At.Z);
                float back = -shop.At.D / 2f;
                string look = trade == Trade.Guns ? "Adventurer" : trade == Trade.Armour ? "Worker" : "Punk";
                var model = SuitManBuilder.Build(centre + turn * new Vector3(-0.4f, 0f, back + 0.65f), shop.At.Yaw, look, false);
                model.name = "Vendor";
                model.tag = "Untagged";
                model.transform.SetParent(v.transform, true);
                var bag = model.GetComponent<WalkAnimator>().elbowR.Find("Wrist/Briefcase");
                if (bag != null) bag.gameObject.SetActive(false);
                v.sellers.Add(new Seller { Trade = trade, Counter = centre + turn * new Vector3(0f, 0f, back + 2.3f), Model = model });
            }
        }

        void OnDestroy() { if (instance == this) instance = null; }

        void Update()
        {
            var cam = Camera.main;
            if (cam != null)
                foreach (var s in sellers)
                {
                    bool seen = (s.Counter - cam.transform.position).sqrMagnitude < 60f * 60f;
                    if (s.Model.activeSelf != seen) s.Model.SetActive(seen);
                }

            if (open != null) { Browse(); return; }
            near = null;
            if (CharacterPicker.IsOpen || Health.Dead || VehicleControl.Current != null || VehicleControl.Offering || GameInput.Blocked || !control.player.activeInHierarchy) return;
            Vector3 feet = control.player.transform.position;
            foreach (var s in sellers)
            {
                Vector3 gap = s.Counter - feet;
                if (Mathf.Abs(gap.y) < 1.5f && new Vector2(gap.x, gap.z).magnitude < 2.2f) near = s;
            }
            if (near == null || !GameInput.InteractPressed) return;
            open = near;
            at = 0;
            closeFrame = 0;
            openedFrame = Time.frameCount;
            lastStep = 1f;
            GameInput.Blocked = true;
            Stock();
        }

        void Browse()
        {
            // The game only hears the keys again a frame after we're done, so the one that closed this doesn't do anything else
            if (closeFrame > 0)
            {
                if (Time.frameCount <= closeFrame) return;
                open = null;
                GameInput.Blocked = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                return;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (Health.Dead || Time.frameCount > openedFrame && GameInput.MenuBackPressed) { closeFrame = Time.frameCount; return; }
            float step = GameInput.MenuStepUp;
            if (Mathf.Abs(step) > 0.6f && Mathf.Abs(lastStep) <= 0.6f) at = (at + (step > 0f ? items.Count - 1 : 1)) % items.Count;
            lastStep = step;
            if (Time.frameCount > openedFrame && GameInput.MenuConfirmPressed) Buy(at);
        }

        // ------------------------------------------------------------------ what they've got
        void Stock()
        {
            items.Clear();
            if (open.Trade == Trade.Armour)
            {
                Armour("Light vest", 50, 100);
                Armour("Full body armour", 100, 175);
                return;
            }
            for (int i = 0; i < gun.weapons.Count; i++)
            {
                var w = gun.weapons[i];
                if (w.melee != (open.Trade == Trade.Melee) || !Prices.TryGetValue(w.name, out int price)) continue;
                int which = i;
                if (!gun.Has(i)) items.Add(new Item { Name = w.name, Price = price, Buy = () => gun.Give(which) });
                else if (w.melee) items.Add(new Item { Name = w.name, Note = "You have one" });
                else if (gun.Full(i)) items.Add(new Item { Name = w.name + " ammo", Note = "Full" });
                else items.Add(new Item { Name = $"{w.name} ammo  (+{Gun.Extra(w)})", Price = Mathf.Max(20, price / 5), Buy = () => gun.Give(which) });
            }
            items.Sort((a, b) => a.Price == 0 != (b.Price == 0) ? (a.Price == 0 ? 1 : -1) : a.Price.CompareTo(b.Price));
        }

        void Armour(string name, int amount, int price)
        {
            bool full = Health.Instance.Armour >= Health.Full;
            items.Add(new Item { Name = $"{name}  (+{amount})", Price = full ? 0 : price, Note = full ? "Full" : null, Buy = full ? (Action)null : () => Health.Instance.AddArmour(amount) });
        }

        void Buy(int index)
        {
            at = index;
            var item = items[index];
            if (item.Buy == null) { Wallet.Instance.Refuse(); return; }
            if (!Wallet.Instance.Spend(item.Price)) return;
            item.Buy();
            Stock();
            at = Mathf.Clamp(items.FindIndex(i => i.Name.StartsWith(item.Name.Split(new[] { "  (" }, StringSplitOptions.None)[0])), 0, items.Count - 1);
        }

        // ------------------------------------------------------------------ on screen
        void OnGUI()
        {
            if (CharacterPicker.IsOpen) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.BoldAndItalic, alignment = TextAnchor.MiddleCenter };
                title.normal.textColor = Pink;
                row = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
                row.normal.textColor = Color.white;
                right = new GUIStyle(row) { alignment = TextAnchor.MiddleRight };
                hint = new GUIStyle(row) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
                prompt = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(12, 12, 8, 8) };
            }
            if (open == null)
            {
                if (near == null) return;
                string words = near.Trade == Trade.Guns ? "buy guns" : near.Trade == Trade.Armour ? "buy body armour" : "buy melee weapons";
                string text = $"Press {GameInput.Button("E", "Y", "Triangle")} to {words}";
                var size = prompt.CalcSize(new GUIContent(text));
                GUI.Box(new Rect((Screen.width - size.x) / 2f, Screen.height - size.y - 24f, size.x, size.y), text, prompt);
                return;
            }

            const float w = 480f, each = 34f;
            float h = 116f + items.Count * each, x = (Screen.width - w) / 2f, y = (Screen.height - h) / 2f;
            var old = GUI.color;
            void Fill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }
            Fill(new Rect(x, y, w, h), new Color(0.05f, 0.03f, 0.1f, 0.9f));
            Fill(new Rect(x, y, w, 4f), Pink);
            Fill(new Rect(x, y + h - 4f, w, 4f), new Color(0.3f, 0.8f, 1f));
            GUI.Label(new Rect(x, y + 12f, w, 40f), LootBuilder.Title(open.Trade), title);
            for (int i = 0; i < items.Count; i++)
            {
                var r = new Rect(x + 16f, y + 60f + i * each, w - 32f, each - 2f);
                if (i == at) Fill(r, new Color(1f, 0.35f, 0.75f, 0.35f));
                var item = items[i];
                bool can = item.Buy != null && item.Price <= Wallet.Instance.Money;
                GUI.color = can ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                GUI.Label(new Rect(r.x + 10f, r.y, r.width - 20f, r.height), item.Name, row);
                GUI.Label(new Rect(r.x + 10f, r.y, r.width - 20f, r.height), item.Note ?? "$" + item.Price, right);
                GUI.color = old;
                if (closeFrame == 0 && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Buy(i); break; }
            }
            string keys = GameInput.Button("W / S  choose   ·   Space or click  buy   ·   E  leave", "Stick  choose   ·   A  buy   ·   B  leave", "Stick  choose   ·   Cross  buy   ·   Circle  leave");
            GUI.Label(new Rect(x, y + h - 44f, w, 28f), keys, hint);
        }
    }
}
