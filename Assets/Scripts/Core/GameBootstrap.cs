using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// If you press Play in a scene that doesn't already contain the office (e.g. a fresh empty scene),
    /// build it on the fly so the game is always playable.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureWorld()
        {
            if (Object.FindAnyObjectByType<PlayerController>() != null) return;

            // Drop any default directional light so we don't double up with our sun.
            foreach (var l in Object.FindObjectsByType<Light>())
                if (l.type == LightType.Directional) Object.Destroy(l.gameObject);

            OfficeWorld.BuildAll();
        }
    }
}
