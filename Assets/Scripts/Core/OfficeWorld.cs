using UnityEngine;
using UnityEngine.Rendering;

namespace OfficeSupply
{
    /// <summary>Creates the whole playable scene: lighting, office, player, camera, HUD.</summary>
    public static class OfficeWorld
    {
        /// <summary>Root of all static scenery from the last <see cref="BuildAll"/>.</summary>
        public static GameObject WorldRoot { get; private set; }

        public static GameObject BuildAll()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.56f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.44f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.25f, 0.27f);
            var skyColor = new Color(0.62f, 0.75f, 0.9f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = skyColor;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 280f;

            var sun = new GameObject("Sun");
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            var sunLight = sun.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.intensity = 0.9f;
            sunLight.color = new Color(1f, 0.97f, 0.9f);
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.6f;

            var world = new GameObject("World").transform;
            OfficeBuilder.Build(world);
            var rng = new System.Random(2026);
            OutsideBuilder.Build(world, rng); // roads, plots and the shops, gym and coffee shop placed on them
            CarParkBuilder.Build(world, rng);
            WorldRoot = world.gameObject;
            WorldRoot.AddComponent<Destruction>().Index();      // before batching, while shapes can still be told apart

            // The town is thousands of static primitives: batch them when building at runtime.
            // (The editor scene builder marks them static instead.)
            // Things that can be knocked about (they have a rigidbody) are left out, or they couldn't move.
            if (Application.isPlaying)
            {
                var fixedParts = new System.Collections.Generic.List<GameObject>();
                foreach (var r in world.GetComponentsInChildren<MeshRenderer>())
                    if (r.GetComponentInParent<Rigidbody>() == null) fixedParts.Add(r.gameObject);
                StaticBatchingUtility.Combine(fixedParts.ToArray(), world.gameObject);
            }

            var player = SuitManBuilder.Build(OfficeBuilder.SpawnPoint, 0f);

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 350f;
            cam.fieldOfView = 65f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = skyColor;

            var follow = cam.GetComponent<ThirdPersonCamera>();
            if (follow == null) follow = cam.gameObject.AddComponent<ThirdPersonCamera>();
            follow.target = player.transform;
            cam.transform.SetPositionAndRotation(OfficeBuilder.SpawnPoint + new Vector3(0f, 2.2f, -3f), Quaternion.Euler(12f, 0f, 0f));

            player.GetComponent<PlayerController>().cameraTransform = cam.transform;

            if (cam.GetComponent<Hud>() == null) cam.gameObject.AddComponent<Hud>();

            // Any car can be driven; this red one waits at the kerb in front of the office (eastbound lane of the east arm)
            Props.Car(null, new Vector3(-8f, OutsideBuilder.RoadY, TownPlan.EwN - 1.8f), 90f, new Color(0.75f, 0.08f, 0.1f), "Racer");
            var vehicles = cam.GetComponent<VehicleControl>();
            if (vehicles == null) vehicles = cam.gameObject.AddComponent<VehicleControl>();
            vehicles.player = player;
            vehicles.followCamera = follow;
            return player;
        }
    }
}
