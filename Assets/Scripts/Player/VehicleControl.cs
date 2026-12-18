using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Getting on and off vehicles with E (Y on a gamepad): any car in the town (anything <see cref="Knockable.isCar"/>) and any
    /// <see cref="Rideable"/> within reach of the player. The player disappears into a car, but stays in view on
    /// everything else. Lives on the camera, because the player is switched off while driving a car.
    /// </summary>
    public class VehicleControl : MonoBehaviour
    {
        public GameObject player;
        public ThirdPersonCamera followCamera;
        public float reach = 3.2f;          // to a car; things you stand on have to be closer

        public static Vehicle Current { get; private set; }

        Knockable nearest;
        /// <summary>There's something within reach that E would get into.</summary>
        public static bool Offering { get; private set; }
        float savedDistance, savedPivot;
        GUIStyle style;
        readonly Collider[] hits = new Collider[96];

        void Awake() => Current = null;

        void Update()
        {
            if (player == null) return;
            Offering = false;
            if (Current != null)
            {
                // (in the air on a board, the same button grinds)
                if (GameInput.InteractPressed && !(Current is Rideable board && board.IsBoard && board.Airborne)) GetOut();
                return;
            }
            nearest = player.activeSelf && !Health.Dead ? FindVehicle() : null;
            Offering = nearest != null;
            if (nearest != null && GameInput.InteractPressed) GetIn(nearest);
        }

        Knockable FindVehicle()
        {
            Vector3 at = player.transform.position + Vector3.up * 0.8f;
            int n = Physics.OverlapSphereNonAlloc(at, reach, hits, ~0, QueryTriggerInteraction.Ignore);
            Knockable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var k = hits[i].GetComponentInParent<Knockable>();
                if (k == null || k.BeingDriven) continue;         // (another player has it)
                Vector3 gap = hits[i].bounds.ClosestPoint(at) - at;
                if (!k.isCar)
                {
                    if (k.GetComponent<Rideable>() == null) continue;
                    if (new Vector2(gap.x, gap.z).magnitude > 1.5f) continue;
                    gap.y = 0f;                              // a board at your feet counts as close
                }
                float d = gap.sqrMagnitude;
                if (d < bestD) { bestD = d; best = k; }
            }
            return best;
        }

        void GetIn(Knockable vehicle)
        {
            var gun = player.GetComponent<Gun>();
            if (gun != null) gun.Holster();
            var ride = vehicle.GetComponent<Rideable>();
            Vehicle drive = ride;
            if (drive == null) drive = vehicle.GetComponent<DrivableCar>();
            if (drive == null) drive = vehicle.gameObject.AddComponent<DrivableCar>();
            drive.StartDriving();
            Current = drive;
            nearest = null;
            if (ride != null) Mount(ride);
            else player.SetActive(false);

            if (followCamera == null) return;
            savedDistance = followCamera.distance;
            savedPivot = followCamera.pivotHeight;
            followCamera.target = vehicle.transform;
            followCamera.maxDistance = Mathf.Max(followCamera.maxDistance, 12f);
            followCamera.distance = ride != null ? 4.5f : 7.5f;
            followCamera.pivotHeight = ride != null ? 1.5f : 1.4f;
        }

        /// <summary>Stands (or sits) the player on it, in view, with their own movement switched off.</summary>
        void Mount(Rideable ride)
        {
            SetWalking(false);
            player.transform.SetParent(ride.mount, false);
            player.transform.localPosition = Vector3.zero;
            player.transform.localRotation = Quaternion.identity;
            player.GetComponent<WalkAnimator>().riding = ride;
            var gun = player.GetComponent<Gun>();
            if (gun != null && gun.briefcase != null) gun.briefcase.SetActive(ride.IsBoard);      // both hands on the bars
        }

        void Dismount()
        {
            player.transform.SetParent(null, true);
            player.GetComponent<WalkAnimator>().riding = null;
            var gun = player.GetComponent<Gun>();
            if (gun != null && gun.briefcase != null) gun.briefcase.SetActive(true);
        }

        void SetWalking(bool on)
        {
            player.GetComponent<CharacterController>().enabled = on;
            player.GetComponent<PlayerController>().enabled = on;
            var gun = player.GetComponent<Gun>();
            if (gun != null) gun.enabled = on;
        }

        public void GetOut()
        {
            if (Current == null) return;
            bool riding = Current is Rideable;
            if (riding) Dismount();
            Current.StopDriving();
            var t = Current.transform;
            Current = null;
            if (Multiplayer.Instance != null) Multiplayer.Instance.LeftVehicle(t);

            // Step out on the driver's side (right), or the left if that's blocked
            var facing = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
            Vector3 side = facing * Vector3.right * (riding ? 0.7f : 1.7f);
            Vector3 exit = t.position + side;
            if (Physics.CheckCapsule(exit + Vector3.up * 0.75f, exit + Vector3.up * 1.6f, 0.3f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore))
                exit = t.position - side;
            if (Physics.Raycast(exit + Vector3.up * 1.6f, Vector3.down, out RaycastHit hit, 5f, Shapes.SolidLayers, QueryTriggerInteraction.Ignore))
                exit.y = hit.point.y;

            player.transform.SetPositionAndRotation(exit + Vector3.up * 0.05f, facing);
            if (riding) SetWalking(true);
            else player.SetActive(true);
            if (followCamera != null)
            {
                followCamera.target = player.transform;
                followCamera.distance = savedDistance;
                followCamera.pivotHeight = savedPivot;
            }
        }

        static string Tricks(Rideable board)
        {
            string flip = GameInput.Button("Click", "X", "Square"), grab = GameInput.Button("Right-click", "B", "Circle"), grind = GameInput.Button("E", "Y", "Triangle");
            string way = GameInput.Button("W/A/S/D", "left stick", "left stick"), up = GameInput.Button("W then S", "stick up then down", "stick up then down");
            bool skate = board.kind == RideKind.Skateboard;
            return $"In the air, with {way}:  " + (skate ? $"{flip} flip · " : "") + $"hold {grab} to grab · left/right spin"
                + (skate ? $" · {grind} by a rail or ledge to grind\nQuick {up}: manual · then keep your balance" : "");
        }

        void OnGUI()
        {
            if (CharacterPicker.IsOpen) return;
            string text = null;
            string leave = GameInput.Button("E", "Y", "Triangle"), stop = GameInput.Button("Space", "A", "Cross");
            string go = GameInput.Button("W", "RT", "R2"), back = GameInput.Button("S", "LT", "L2"), steer = GameInput.Button("A/D", "Left stick", "Left stick");
            if (Current is Rideable on)
                text = $"{Mathf.Abs(on.Speed) * 3.6f:0} km/h    " + (on.IsBoard
                    ? $"{go} push · {back} slow down · {steer} turn · hold {stop} and let go to ollie · {leave} get off\n" + Tricks(on)
                    : $"{go}/{back} ride · {steer} steer · {stop} brake · {leave} get off");
            else if (Current != null)
                text = $"{Mathf.Abs(Current.Speed) * 3.6f:0} km/h    {go}/{back} drive · {steer} steer · {stop} brake · {leave} get out";
            else if (nearest != null)
            {
                var ride = nearest.GetComponent<Rideable>();
                text = ride != null ? $"Press {leave} to ride the {ride.label}" : $"Press {leave} to drive";
            }
            if (text == null) return;
            if (style == null)
                style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(12, 12, 8, 8) };
            var size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect((Screen.width - size.x) / 2f, Screen.height - size.y - 24f, size.x, size.y), text, style);
        }
    }
}
