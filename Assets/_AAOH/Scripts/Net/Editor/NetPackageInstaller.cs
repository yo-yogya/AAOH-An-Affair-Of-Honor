using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace AAOH.Net.Editor
{
    public static class NetPackageInstaller
    {
        private static AddAndRemoveRequest _request;
        private static bool _waiting;

        public static void InstallMultiplayerPackages()
        {
            string[] packagesToAdd =
            {
                "com.unity.netcode.gameobjects",
                "com.unity.services.multiplayer",
                "com.unity.multiplayer.playmode"
            };

            Debug.Log("[AAOH Net UPM] Installing Netcode, Multiplayer Services, and Multiplayer Play Mode...");
            _request = Client.AddAndRemove(packagesToAdd: packagesToAdd);
            _waiting = true;
            EditorApplication.update += PollRequest;
        }

        private static void PollRequest()
        {
            if (!_waiting || _request == null || !_request.IsCompleted)
            {
                return;
            }

            _waiting = false;
            EditorApplication.update -= PollRequest;

            if (_request.Status == StatusCode.Success)
            {
                foreach (var pkg in _request.Result)
                {
                    if (pkg.name.Contains("netcode", StringComparison.OrdinalIgnoreCase) ||
                        pkg.name.Contains("transport", StringComparison.OrdinalIgnoreCase) ||
                        pkg.name.Contains("multiplayer", StringComparison.OrdinalIgnoreCase) ||
                        pkg.name.Contains("authentication", StringComparison.OrdinalIgnoreCase) ||
                        pkg.name.Contains("services", StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.Log($"[AAOH Net UPM] Installed: {pkg.name}@{pkg.version}");
                    }
                }

                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[AAOH Net UPM] Package installation failed ({_request.Error?.errorCode}): {_request.Error?.message}");
                EditorApplication.Exit(1);
            }
        }
    }
}
