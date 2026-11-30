using System;
using System.Collections.Generic;
using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Immutable registry holding all selectable CombatPathSO assets and selection fallback rules.
    /// </summary>
    [CreateAssetMenu(fileName = "CombatPathConfig", menuName = "AAOH/Data/Combat Path Config", order = 6)]
    public sealed class CombatPathConfigSO : ScriptableObject
    {
        [Header("Selection Rules")]
        [Min(1f)] [SerializeField] private float selectionTimeoutSeconds = 15f;
        [SerializeField] private CombatPathSO defaultPath;

        [Header("Available Paths")]
        [SerializeField] private List<CombatPathSO> paths = new List<CombatPathSO>();

        public float SelectionTimeoutSeconds => selectionTimeoutSeconds;
        public CombatPathSO DefaultPath => defaultPath;
        public IReadOnlyList<CombatPathSO> Paths => paths;

        /// <summary>
        /// Retrieves the CombatPathSO matching a CombatPathType, falling back to DefaultPath.
        /// </summary>
        public CombatPathSO GetPath(CombatPathType pathType)
        {
            if (paths != null)
            {
                for (int i = 0; i < paths.Count; i++)
                {
                    CombatPathSO path = paths[i];
                    if (path != null && path.PathType == pathType)
                    {
                        return path;
                    }
                }
            }

            return defaultPath;
        }

        /// <summary>
        /// Retrieves a CombatPathSO by string identifier (case-insensitive), falling back to DefaultPath.
        /// </summary>
        public CombatPathSO GetPathById(string pathId)
        {
            if (!string.IsNullOrWhiteSpace(pathId) && paths != null)
            {
                string trimmed = pathId.Trim();
                for (int i = 0; i < paths.Count; i++)
                {
                    CombatPathSO path = paths[i];
                    if (path != null && string.Equals(path.PathId, trimmed, StringComparison.OrdinalIgnoreCase))
                    {
                        return path;
                    }
                }
            }

            return defaultPath;
        }

        /// <summary>
        /// Creates a non-persisted transient instance for headless tests without mutating project assets.
        /// </summary>
        public static CombatPathConfigSO CreateTransient(
            IEnumerable<CombatPathSO> paths,
            CombatPathSO defaultPath = null,
            float selectionTimeoutSeconds = 15f)
        {
            var instance = CreateInstance<CombatPathConfigSO>();
            instance.selectionTimeoutSeconds = Mathf.Max(1f, selectionTimeoutSeconds);
            if (paths != null)
            {
                instance.paths.AddRange(paths);
            }
            instance.defaultPath = defaultPath != null
                ? defaultPath
                : (instance.paths.Count > 0 ? instance.paths[0] : null);
            return instance;
        }
    }
}
