using AAOH.AR.Targeting;
using UnityEditor;
using UnityEngine;

namespace AAOH.AR.Editor
{
    /// <summary>
    /// Editor utility to instantiate or save a ready-to-test Opponent Hitbox
    /// backed by a temporary Sprite stand-in (and pre-wired RealTimePersonDetectionBridge).
    /// </summary>
    public static class OpponentHitboxCreator
    {
        private const string PrefabsFolder = "Assets/_AAOH/Prefabs";
        private const string PrefabPath = PrefabsFolder + "/OpponentHitbox_StandIn.prefab";

        [MenuItem("AAOH/Targeting/Create Opponent Hitbox (Sprite Stand-In)", priority = 20)]
        public static void CreateOpponentHitboxInScene()
        {
            GameObject root = BuildOpponentHitboxObject();
            Undo.RegisterCreatedObjectUndo(root, "Create Opponent Hitbox (Sprite Stand-In)");
            Selection.activeGameObject = root;
            Debug.Log("[AAOH Targeting] Created 'OpponentHitbox_StandIn' in the active scene.");
        }

        [MenuItem("AAOH/Targeting/Save Opponent Hitbox Prefab", priority = 21)]
        public static void SaveOpponentHitboxPrefab()
        {
            EnsurePrefabsFolder();
            GameObject tempRoot = BuildOpponentHitboxObject();
            tempRoot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            try
            {
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, PrefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Selection.activeObject = prefab;
                Debug.Log($"[AAOH Targeting] Saved Opponent Hitbox prefab to '{PrefabPath}'.");
            }
            finally
            {
                Object.DestroyImmediate(tempRoot);
            }
        }

        private static GameObject BuildOpponentHitboxObject()
        {
            Sprite wizardSprite = TempOpponentSpritePostprocessor.EnsureWizardSpriteImported();

            var root = new GameObject("OpponentHitbox_StandIn");
            root.transform.position = new Vector3(0f, 0f, 3f);

            var spriteSource = root.AddComponent<SpriteOpponentStandInSource>();
            if (wizardSprite != null)
            {
                var sourceSo = new SerializedObject(spriteSource);
                sourceSo.FindProperty("customSprite").objectReferenceValue = wizardSprite;
                sourceSo.FindProperty("tintColor").colorValue = Color.white;
                sourceSo.ApplyModifiedPropertiesWithoutUndo();
            }
            spriteSource.EnsureSpriteVisual();

            var realTimeBridge = root.AddComponent<RealTimePersonDetectionBridge>();
            realTimeBridge.enabled = false;

            var hitbox = root.AddComponent<OpponentHitbox>();
            var so = new SerializedObject(hitbox);
            so.FindProperty("trackingSource").objectReferenceValue = spriteSource;
            so.FindProperty("temporarySpriteSource").objectReferenceValue = spriteSource;
            so.FindProperty("showRuntimeWireframe").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            var trackingCtrl = root.AddComponent<ARPersonTrackingController>();
            var ctrlSo = new SerializedObject(trackingCtrl);
            ctrlSo.FindProperty("opponentHitbox").objectReferenceValue = hitbox;
            ctrlSo.FindProperty("spriteStandInSource").objectReferenceValue = spriteSource;
            ctrlSo.FindProperty("realTimeBridge").objectReferenceValue = realTimeBridge;
            ctrlSo.FindProperty("liveTrackingEnabled").boolValue = false;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static void EnsurePrefabsFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_AAOH"))
            {
                AssetDatabase.CreateFolder("Assets", "_AAOH");
            }

            if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            {
                AssetDatabase.CreateFolder("Assets/_AAOH", "Prefabs");
            }
        }
    }
}
