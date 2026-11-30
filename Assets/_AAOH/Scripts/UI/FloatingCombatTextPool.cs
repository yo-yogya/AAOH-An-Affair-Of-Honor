using System.Collections.Generic;
using UnityEngine;

namespace AAOH.UI
{
    /// <summary>
    /// Pre-warmed zero-GC object pool for floating damage, heal, miss, and status popups.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FloatingCombatTextPool : MonoBehaviour
    {
        [Header("Pool Setup")]
        [SerializeField] private FloatingCombatTextItem itemPrefab = null;
        [SerializeField] private RectTransform spawnLayer = null;
        [Min(4)] [SerializeField] private int initialPoolSize = 16;

        [Header("Anchors")]
        [SerializeField] private RectTransform playerPopupAnchor = null;
        [SerializeField] private RectTransform opponentPopupAnchor = null;
        [SerializeField] private float horizontalJitterPx = 36f;

        private readonly Queue<FloatingCombatTextItem> _available = new Queue<FloatingCombatTextItem>(16);
        private readonly List<FloatingCombatTextItem> _active = new List<FloatingCombatTextItem>(16);
        private int _spawnSequence;

        public int AvailableCount => _available.Count;
        public int ActiveCount => _active.Count;

        private void Awake()
        {
            Prewarm();
        }

        private void Update()
        {
            if (_active.Count == 0)
            {
                return;
            }

            float dt = Time.deltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                FloatingCombatTextItem item = _active[i];
                if (item.Step(dt))
                {
                    item.Hide();
                    _active.RemoveAt(i);
                    _available.Enqueue(item);
                }
            }
        }

        public void Prewarm()
        {
            if (itemPrefab == null || (_available.Count + _active.Count) >= initialPoolSize)
            {
                return;
            }

            RectTransform parent = ResolveSpawnLayer();
            int needed = initialPoolSize - (_available.Count + _active.Count);
            for (int i = 0; i < needed; i++)
            {
                FloatingCombatTextItem instance = Instantiate(itemPrefab, parent);
                instance.Hide();
                _available.Enqueue(instance);
            }
        }

        public void SpawnForPlayer(string message, Color color, float scale = 1f)
        {
            SpawnAtAnchor(playerPopupAnchor, message, color, scale);
        }

        public void SpawnForOpponent(string message, Color color, float scale = 1f)
        {
            SpawnAtAnchor(opponentPopupAnchor, message, color, scale);
        }

        public void ReturnAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                FloatingCombatTextItem item = _active[i];
                item.Hide();
                _available.Enqueue(item);
            }
            _active.Clear();
        }

        private void SpawnAtAnchor(RectTransform anchor, string message, Color color, float scale)
        {
            FloatingCombatTextItem item = RentItem();
            if (item == null)
            {
                return;
            }

            RectTransform parent = ResolveSpawnLayer();
            Vector2 anchoredPos = Vector2.zero;
            if (anchor != null && parent != null)
            {
                Vector3 localPos = parent.InverseTransformPoint(anchor.position);
                anchoredPos = new Vector2(localPos.x, localPos.y);
            }

            // Deterministic horizontal spread so simultaneous popups (e.g., dmg + status) don't overlap
            int offsetSign = (_spawnSequence % 3) - 1;
            _spawnSequence++;
            anchoredPos.x += offsetSign * horizontalJitterPx;

            item.Show(message, color, anchoredPos, scale);
            _active.Add(item);
        }

        private FloatingCombatTextItem RentItem()
        {
            if (_available.Count > 0)
            {
                return _available.Dequeue();
            }

            if (itemPrefab != null)
            {
                FloatingCombatTextItem created = Instantiate(itemPrefab, ResolveSpawnLayer());
                created.Hide();
                return created;
            }

            if (_active.Count > 0)
            {
                // Recycle oldest popup cleanly if no prefab exists
                FloatingCombatTextItem recycled = _active[0];
                _active.RemoveAt(0);
                return recycled;
            }

            return null;
        }

        private RectTransform ResolveSpawnLayer()
        {
            return spawnLayer != null ? spawnLayer : transform as RectTransform;
        }
    }
}
