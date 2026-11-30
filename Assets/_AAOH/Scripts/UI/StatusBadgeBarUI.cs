using System.Collections.Generic;
using AAOH.Core;
using UnityEngine;

namespace AAOH.UI
{
    /// <summary>
    /// Displays pooled status effect badges for one combatant without per-turn Instantiate/Destroy churn.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StatusBadgeBarUI : MonoBehaviour
    {
        [SerializeField] private Transform badgeContainer = null;
        [SerializeField] private StatusBadgeItemUI badgePrefab = null;
        [Min(1)] [SerializeField] private int prewarmCount = 6;

        private readonly List<StatusBadgeItemUI> _pool = new List<StatusBadgeItemUI>(8);

        private void Awake()
        {
            CacheExistingChildren();
            PrewarmPool();
        }

        public void Refresh(IReadOnlyList<ActiveStatusInstance> activeStatuses)
        {
            int needed = activeStatuses != null ? activeStatuses.Count : 0;
            EnsureCapacity(needed);

            int used = 0;
            if (activeStatuses != null)
            {
                for (int i = 0; i < activeStatuses.Count; i++)
                {
                    ActiveStatusInstance inst = activeStatuses[i];
                    if (inst == null || inst.IsExpired)
                    {
                        continue;
                    }

                    if (used < _pool.Count)
                    {
                        _pool[used].Bind(inst);
                        used++;
                    }
                }
            }

            for (int i = used; i < _pool.Count; i++)
            {
                _pool[i].Hide();
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                _pool[i].Hide();
            }
        }

        private void CacheExistingChildren()
        {
            Transform parent = badgeContainer != null ? badgeContainer : transform;
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).TryGetComponent(out StatusBadgeItemUI item) && !_pool.Contains(item))
                {
                    item.Hide();
                    _pool.Add(item);
                }
            }
        }

        private void PrewarmPool()
        {
            EnsureCapacity(prewarmCount);
        }

        private void EnsureCapacity(int count)
        {
            Transform parent = badgeContainer != null ? badgeContainer : transform;
            while (_pool.Count < count && badgePrefab != null)
            {
                StatusBadgeItemUI created = Instantiate(badgePrefab, parent);
                created.Hide();
                _pool.Add(created);
            }
        }
    }
}
