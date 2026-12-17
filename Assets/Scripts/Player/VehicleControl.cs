using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// Getting in and out of cars: any car in the town (anything <see cref="Knockable.isCar"/>) within reach of the
    /// player can be driven with E. Lives on the camera, because the player is switched off while driving.
    /// </summary>
    public class VehicleControl : MonoBehaviour
    {
        public GameObject player;
        public ThirdPersonCamera followCamera;
        public float reach = 3.2f;

        public static DrivableCar Current { get; private set; }

        Knockable nearest;
        float savedDistance, savedPivot;
        GUIStyle style;
        readonly Collider[] hits = new Collider[32];

        void Update()
        {
            if (player == null) return;
            if (Current != null)
            {
                if (GameInput.InteractPressed) GetOut();
                return;
            }
            nearest = player.activeSelf ? FindCar() : null;
            if (nearest != null && GameInput.InteractPressed) GetIn(nearest);
        }

        Knockable FindCar()
        {
            Vector3 at = player.transform.position + Vector3.up * 0.8f;
            int n = Physics.OverlapSphereNonAlloc(at, reach, hits, ~0, QueryTriggerInteraction.Ignore);
            Knockable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var k = hits[i].GetComponentInParent<Knockable>();
                if (k == null || !k.isCar) continue;
                float d = (hits[i].ClosestPoint(at) - at).sqrMagnitude;
                if (d < bestD) { bestD = d; best = k; }
            }
            return best;
        }

        void GetIn(Knockable car)
        {
            var gun = player.GetComponent<Gun>();
            if (gun != null) gun.Holster();
            var drive = car.GetComponent<DrivableCar>();
            if (drive == null) drive = car.gameObject.AddComponent<DrivableCar>();
            drive.StartDriving();
            Current = drive;
            player.SetActive(false);
            if (followCamera != null)
            {
                savedDistance = followCamera.distance;
                savedPivot = followCamera.pivotHeight;
                followCamera.target = car.transform;
                followCamera.maxDistance = Mathf.Max(followCamera.maxDistance, 12f);
                followCamera.distance = 7.5f;
                followCamera.pivotHeight = 1.4f;
            }
        }

        void GetOut()
        {
            var car = Current.transform;
            // Step out on the driver's side (right), or the left if that's blocked
            Vector3 exit = car.position + car.right * 1.7f;
            if (Physics.CheckCapsule(exit + Vector3.up * 0.4f, exit + Vector3.up * 1.6f, 0.35f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                exit = car.position - car.right * 1.7f;
            if (Physics.Raycast(exit + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                exit.y = hit.point.y;

            Current.StopDriving();
            Current = null;
            player.transform.SetPositionAndRotation(exit + Vector3.up * 0.05f, Quaternion.Euler(0f, car.eulerAngles.y, 0f));
            player.SetActive(true);
            if (followCamera != null)
            {
                followCamera.target = player.transform;
                followCamera.distance = savedDistance;
                followCamera.pivotHeight = savedPivot;
            }
        }

        void OnGUI()
        {
            string text = null;
            if (Current != null) text = $"{Mathf.Abs(Current.Speed) * 3.6f:0} km/h    W/S drive · A/D steer · Space brake · E get out";
            else if (nearest != null) text = "Press E to drive";
            if (text == null) return;
            if (style == null)
                style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(12, 12, 8, 8) };
            var size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect((Screen.width - size.x) / 2f, Screen.height - size.y - 24f, size.x, size.y), text, style);
        }
    }
}
