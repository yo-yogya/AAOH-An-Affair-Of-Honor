using AAOH.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AAOH.Net
{
    /// <summary>
    /// Automatically attaches the code-only AAOH.Net multiplayer stack whenever a scene
    /// contains a BattleSessionController, without editing scenes or prefabs.
    /// </summary>
    public static class NetBootstrap
    {
        private static bool _hookedSceneLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            if (!_hookedSceneLoaded)
            {
                SceneManager.sceneLoaded += (_, _) => TryInstallInActiveScene();
                _hookedSceneLoaded = true;
            }

            TryInstallInActiveScene();
        }

        public static NetMatchAuthority TryInstallInActiveScene()
        {
            BattleSessionController session = Object.FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);
            if (session == null)
            {
                return null;
            }

            NetMatchAuthority existing = Object.FindAnyObjectByType<NetMatchAuthority>(FindObjectsInactive.Include);
            if (existing != null)
            {
                return existing;
            }

            PreBattleSetupUI setupUI = Object.FindAnyObjectByType<PreBattleSetupUI>(FindObjectsInactive.Include);
            BattleHUDController hud = Object.FindAnyObjectByType<BattleHUDController>(FindObjectsInactive.Include);

            var root = new GameObject("AAOH_NetRoot",
                typeof(NetConnection),
                typeof(NetMatchAuthority),
                typeof(NetLobbyOverlay));

            var connection = root.GetComponent<NetConnection>();
            var authority = root.GetComponent<NetMatchAuthority>();
            var overlay = root.GetComponent<NetLobbyOverlay>();

            overlay.Initialize(session, setupUI, connection, authority);
            authority.Initialize(session, setupUI, hud, connection, overlay);
            return authority;
        }
    }
}
