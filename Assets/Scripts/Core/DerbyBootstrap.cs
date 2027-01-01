using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// Makes any scene playable: if no DerbyGame exists after the scene loads, this
    /// creates one. DerbyGame.Awake builds the rink, camera, teams and HUD at runtime.
    /// </summary>
    public static class DerbyBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureGameExists()
        {
            if (Object.FindFirstObjectByType<DerbyGame>() != null) return;

            GameObject gameObject = new GameObject("DerbyGame");
            gameObject.AddComponent<DerbyGame>();
        }
    }
}
