using UnityEngine;
using UnityEngine.Rendering;

namespace OfficeSupply
{
    /// <summary>Creates the whole playable scene: lighting, office, player, camera, HUD.</summary>
    public static class OfficeWorld
    {
        public static GameObject BuildAll()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.56f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.44f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.25f, 0.27f);
            RenderSettings.fog = false;

            var sun = new GameObject("Sun");
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            var sunLight = sun.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.intensity = 0.55f;
            sunLight.color = new Color(1f, 0.97f, 0.9f);
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.6f;

            OfficeBuilder.Build();

            var player = SuitManBuilder.Build(OfficeBuilder.SpawnPoint, 0f);

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            cam.fieldOfView = 65f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.7f, 0.9f);

            var follow = cam.GetComponent<ThirdPersonCamera>();
            if (follow == null) follow = cam.gameObject.AddComponent<ThirdPersonCamera>();
            follow.target = player.transform;
            cam.transform.SetPositionAndRotation(OfficeBuilder.SpawnPoint + new Vector3(0f, 2.2f, -3f), Quaternion.Euler(12f, 0f, 0f));

            player.GetComponent<PlayerController>().cameraTransform = cam.transform;

            if (cam.GetComponent<Hud>() == null) cam.gameObject.AddComponent<Hud>();
            return player;
        }
    }
}
