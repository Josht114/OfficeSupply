using System.Collections.Generic;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Another player, shown a fraction of a second behind so their reports can be blended into smooth movement. While
    /// they drive or ride something, it moves with them. Their name floats overhead.
    /// </summary>
    public class RemotePlayer : MonoBehaviour
    {
        const float Delay = 0.12f;

        Multiplayer game;
        ulong id;
        GameObject body;
        string look = "Suit";
        Jetpack jetpack;
        ParticleSystem stream;
        bool swinging;
        WalkAnimator animator;
        List<Weapon> weapons;
        GameObject briefcase;
        Collider solid;
        TextMesh tag3d;
        readonly List<(float at, PlayerState s)> reports = new List<(float, PlayerState)>();
        int gun = -1, vehicleId = -1;
        Vehicle vehicle;

        public static RemotePlayer Create(Multiplayer game, ulong id, PlayerState first, string look)
        {
            var p = new GameObject("Player " + id).AddComponent<RemotePlayer>();
            p.game = game;
            p.id = id;
            p.look = look;
            p.MakeBody(first);
            return p;
        }

        void MakeBody(PlayerState first)
        {
            // The same man as ours, minus everything that listens to this keyboard
            body = SuitManBuilder.Build(first.Position, first.Yaw, look);
            body.name = "Remote body";
            animator = body.GetComponent<WalkAnimator>();
            var g = body.GetComponent<Gun>();
            weapons = g.weapons;
            briefcase = g.briefcase;
            DestroyImmediate(g);
            DestroyImmediate(body.GetComponent<PlayerController>());
            jetpack = body.GetComponent<Jetpack>();
            if (jetpack == null) jetpack = body.AddComponent<Jetpack>();
            jetpack.Remote = true;
            stream = null;
            DestroyImmediate(body.GetComponent<CharacterController>());
            var rb = body.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.height = 1.8f;
            capsule.radius = 0.3f;
            solid = capsule;
            tag3d = Shapes.Label(transform, "Name", "", Vector3.zero, 0f, 0.02f, Color.white);
        }

        public Vector3 Whereabouts => vehicle != null ? vehicle.transform.position : body != null ? body.transform.position : transform.position;
        public Vehicle Using => vehicle;

        public ulong Id => id;
        public Collider Solid => solid;
        public Vector3 Feet => body != null ? body.transform.position : transform.position;

        string called = "Player";
        int health = 100;
        float lie;

        public void SetName(string name)
        {
            called = name;
            Label();
        }

        void Label() => tag3d.text = health >= 100 ? called : health <= 0 ? called + "  (down)" : called + "  " + health;

        /// <summary>They've fired the gun they're holding.</summary>
        public void ShowShot(Gun ours, int which, Vector3 end)
        {
            if (body == null || !body.activeInHierarchy || which != gun) return;
            ours.ShowOther(weapons[gun], gun, end, body.transform);
            if (TownLife.Instance != null) TownLife.Instance.Frighten(body.transform.position, 28f);
        }

        /// <summary>They've chosen another character.</summary>
        public void SetLook(string file)
        {
            if (look == file) return;
            look = file;
            if (body == null) return;
            var model = body.transform.Find("Model");           // (has to be standing up to be measured)
            model.localRotation = Quaternion.identity;
            model.localPosition = Vector3.zero;
            lie = 0f;
            CharacterPicker.Wear(body, look);
        }

        public void Add(PlayerState s)
        {
            reports.Add((Time.unscaledTime, s));
            if (reports.Count > 40) reports.RemoveAt(0);
        }

        /// <summary>They've gone: let go of their vehicle and take them away.</summary>
        public void Leave()
        {
            LetGo();
            if (body != null) Destroy(body);
            Destroy(gameObject);
        }

        void Update()
        {
            if (body == null) { if (reports.Count == 0) return; MakeBody(reports[reports.Count - 1].s); gun = -1; lie = 0f; }
            float now = Time.unscaledTime - Delay;
            while (reports.Count > 2 && reports[1].at <= now) reports.RemoveAt(0);
            if (reports.Count == 0) return;
            var a = reports[0].s;
            var b = reports.Count > 1 ? reports[1].s : a;
            float t = reports.Count > 1 ? Mathf.Clamp01((now - reports[0].at) / Mathf.Max(0.001f, reports[1].at - reports[0].at)) : 0f;
            if (a.Vehicle != b.Vehicle || (a.Position - b.Position).sqrMagnitude > 100f) t = t < 1f ? 0f : 1f;      // a jump: don't slide there
            var s = t < 1f ? a : b;

            if (s.Vehicle != vehicleId || s.Vehicle >= 0 && vehicle == null) ChangeVehicle(s.Vehicle);
            if (vehicle != null)
                vehicle.Puppet(Vector3.Lerp(a.VehiclePosition, b.VehiclePosition, t), Quaternion.Slerp(a.VehicleRotation, b.VehicleRotation, t),
                    Mathf.Lerp(a.VehicleSpeed, b.VehicleSpeed, t), Mathf.Lerp(a.VehicleSteer, b.VehicleSteer, t));
            if (vehicle == null || !(vehicle is Rideable))
                body.transform.SetPositionAndRotation(Vector3.Lerp(a.Position, b.Position, t), Quaternion.Euler(0f, Mathf.LerpAngle(a.Yaw, b.Yaw, t), 0f));

            if (s.Health != health) { health = s.Health; Label(); }
            Health.Lie(body.transform.Find("Model"), ref lie, s.Dead, Time.deltaTime);
            bool there = !s.Dead && (vehicleId < 0 || vehicle is Rideable);
            if (solid.enabled != there) solid.enabled = there;

            animator.remoteSpeed = Mathf.Lerp(a.Speed, b.Speed, t);
            animator.remoteGrounded = s.Grounded;
            if (vehicle is Rideable board && board.Stance != null) board.Stance.Set(s.Trick);
            jetpack.Show(s.Jetpack, s.Flying);
            animator.aimPitch = Mathf.Lerp(a.Pitch, b.Pitch, t);
            int wanted = s.Gun < weapons.Count ? s.Gun : -1;
            if (wanted != gun) ChangeGun(wanted);
            bool swing = s.Attacking && gun >= 0 && weapons[gun].melee;
            if (swing && !swinging) animator.Swing(weapons[gun].interval);
            swinging = swing;
            bool flaming = s.Attacking && gun >= 0 && weapons[gun].flame;
            if (flaming && stream == null) stream = Flames.Stream(weapons[gun].muzzle);
            Flames.Run(stream, flaming);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || body == null) return;
            float height = vehicle == null ? 2.05f : vehicle is Rideable ? 2.4f : 2f;
            tag3d.transform.position = (vehicle != null ? vehicle.transform.position : body.transform.position) + Vector3.up * height;
            tag3d.transform.rotation = cam.transform.rotation;
            // Stays readable further away
            tag3d.transform.localScale = Vector3.one * Mathf.Clamp((tag3d.transform.position - cam.transform.position).magnitude / 8f, 0.8f, 5f);
        }

        void ChangeGun(int wanted)
        {
            if (gun >= 0) weapons[gun].model.SetActive(false);
            gun = wanted;
            animator.aiming = gun >= 0;
            briefcase.SetActive(gun < 0 && !(vehicle is Rideable ride && !ride.IsBoard));
            if (gun < 0) return;
            weapons[gun].model.SetActive(true);
            animator.aimPose = weapons[gun].pose;
            animator.foregrip = weapons[gun].foregrip;
        }

        // ------------------------------------------------------------------ vehicles
        void ChangeVehicle(int wanted)
        {
            if (vehicleId != wanted) LetGo();
            var k = game.VehicleAt(wanted);
            vehicleId = wanted;
            if (wanted < 0) return;
            if (k != null && game.Yields(wanted, id) && !k.BeingDriven)
            {
                vehicle = k.GetComponent<Vehicle>();
                if (vehicle == null) vehicle = k.gameObject.AddComponent<DrivableCar>();
                vehicle.StartPuppet();
            }
            solid.enabled = false;
            if (vehicle is Rideable ride)
            {
                body.transform.SetParent(ride.mount, false);
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.identity;
                animator.riding = ride;
                briefcase.SetActive(ride.IsBoard);
            }
            else if (k == null || k.isCar) body.SetActive(false);        // inside the car
        }

        void LetGo()
        {
            if (body != null)
            {
                body.transform.SetParent(null, true);
                body.transform.localScale = Vector3.one;
                body.SetActive(true);
                animator.riding = null;
                briefcase.SetActive(gun < 0);
                solid.enabled = true;
            }
            if (vehicle != null)
            {
                vehicle.StopPuppet();
                game.PutParked(vehicleId);
            }
            vehicle = null;
            vehicleId = -1;
        }
    }
}
