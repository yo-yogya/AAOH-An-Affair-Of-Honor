using System;
using System.Collections.Generic;
using AAOH.Core;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Bottom thumb-zone spell bar supporting vertical/horizontal ScrollRect scrolling or optional
    /// page stepping, tap-to-cast dispatch, and hold-to-inspect tooltips.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpellBarController : MonoBehaviour
    {
        [Header("Container & Prefab")]
        [SerializeField] private Transform buttonContainer = null;
        [SerializeField] private SpellButtonUI spellButtonPrefab = null;
        [SerializeField] private SpellTooltipPanel tooltipPanel = null;
        [Min(1)] [SerializeField] private int prewarmCount = 8;

        [Header("Pagination / Scroll (Optional)")]
        [SerializeField] private ScrollRect scrollRect = null;
        [SerializeField] private Button previousPageButton = null;
        [SerializeField] private Button nextPageButton = null;
        [SerializeField] private TMP_Text pageIndicatorText = null;
        [Min(1)] [SerializeField] private int spellsPerPage = 4;

        private readonly List<SpellButtonUI> _slots = new List<SpellButtonUI>(12);
        private Func<SpellSO, bool> _onCastRequested;
        private int _currentPageIndex;
        private int _totalPages = 1;

        public IReadOnlyList<SpellButtonUI> Slots => _slots;

        private void Awake()
        {
            CacheExistingChildSlots();
            PrewarmSlots();

            if (previousPageButton != null)
            {
                previousPageButton.onClick.AddListener(PreviousPage);
            }

            if (nextPageButton != null)
            {
                nextPageButton.onClick.AddListener(NextPage);
            }
        }

        private void OnDestroy()
        {
            if (previousPageButton != null)
            {
                previousPageButton.onClick.RemoveListener(PreviousPage);
            }

            if (nextPageButton != null)
            {
                nextPageButton.onClick.RemoveListener(NextPage);
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                UnwireSlot(_slots[i]);
            }
        }

        public void Initialize(IReadOnlyList<SpellSO> loadout, Func<SpellSO, bool> onCastRequested)
        {
            _onCastRequested = onCastRequested;
            EnsureSlotCount(loadout != null ? loadout.Count : 0);

            int boundCount = 0;
            if (loadout != null)
            {
                for (int i = 0; i < loadout.Count; i++)
                {
                    SpellButtonUI slot = _slots[i];
                    slot.Bind(loadout[i]);
                    if (loadout[i] != null)
                    {
                        boundCount++;
                    }
                }
            }

            for (int i = boundCount; i < _slots.Count; i++)
            {
                _slots[i].Bind(null);
            }

            _totalPages = Mathf.Max(1, Mathf.CeilToInt((float)Mathf.Max(1, boundCount) / Mathf.Max(1, spellsPerPage)));
            _currentPageIndex = 0;
            ApplyPageScroll();
        }

        public void RefreshFromCombatant(
            CombatantState playerState,
            bool isPlayersTurn,
            CombatPacingMode pacingMode = CombatPacingMode.TurnBased,
            float secondsPerCooldownTurn = 1.5f)
        {
            if (playerState == null)
            {
                return;
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                SpellButtonUI slot = _slots[i];
                SpellSO spell = slot.BoundSpell;
                if (spell == null)
                {
                    continue;
                }

                int remainingCd = playerState.GetRemainingCooldown(spell);
                float remainingRtSec = playerState.GetRemainingCooldownSeconds(spell);
                int effectiveCost = playerState.GetEffectiveEnergyCost(spell);
                int effectiveMaxCd = playerState.GetEffectiveCooldownTurns(spell);
                float effectiveMaxSec = Mathf.Max(0.5f, effectiveMaxCd * Mathf.Max(0.5f, secondsPerCooldownTurn));

                bool turnOrRtReady = pacingMode == CombatPacingMode.RealTime || isPlayersTurn;
                bool canCast = turnOrRtReady && playerState.CanCastSpell(spell, pacingMode, out _);

                slot.RefreshState(
                    canCast,
                    remainingCd,
                    remainingRtSec,
                    effectiveCost,
                    effectiveMaxCd,
                    effectiveMaxSec,
                    playerState.CurrentEnergy,
                    pacingMode);
            }
        }

        public void NextPage()
        {
            if (_currentPageIndex + 1 < _totalPages)
            {
                _currentPageIndex++;
                ApplyPageScroll();
            }
        }

        public void PreviousPage()
        {
            if (_currentPageIndex > 0)
            {
                _currentPageIndex--;
                ApplyPageScroll();
            }
        }

        private void ApplyPageScroll()
        {
            if (scrollRect != null)
            {
                float progress = _totalPages > 1
                    ? (float)_currentPageIndex / (_totalPages - 1)
                    : 0f;

                if (scrollRect.vertical && !scrollRect.horizontal)
                {
                    // Vertical ScrollRect: 1 = top (first moves), 0 = bottom (scrolled down)
                    scrollRect.verticalNormalizedPosition = 1f - progress;
                }
                else
                {
                    scrollRect.horizontalNormalizedPosition = progress;
                }
            }

            bool showPagination = _totalPages > 1;

            if (previousPageButton != null)
            {
                if (previousPageButton.gameObject.activeSelf != showPagination)
                {
                    previousPageButton.gameObject.SetActive(showPagination);
                }
                previousPageButton.interactable = showPagination && _currentPageIndex > 0;
            }

            if (nextPageButton != null)
            {
                if (nextPageButton.gameObject.activeSelf != showPagination)
                {
                    nextPageButton.gameObject.SetActive(showPagination);
                }
                nextPageButton.interactable = showPagination && _currentPageIndex + 1 < _totalPages;
            }

            if (pageIndicatorText != null)
            {
                if (pageIndicatorText.gameObject.activeSelf != showPagination)
                {
                    pageIndicatorText.gameObject.SetActive(showPagination);
                }

                if (showPagination)
                {
                    pageIndicatorText.SetText("{0}/{1}", (float)(_currentPageIndex + 1), (float)_totalPages);
                }
            }
        }

        private void CacheExistingChildSlots()
        {
            Transform parent = buttonContainer != null ? buttonContainer : transform;
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).TryGetComponent(out SpellButtonUI existing) && !_slots.Contains(existing))
                {
                    WireSlot(existing);
                    _slots.Add(existing);
                }
            }
        }

        private void PrewarmSlots()
        {
            EnsureSlotCount(prewarmCount);
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].BoundSpell == null)
                {
                    _slots[i].Bind(null);
                }
            }
        }

        private void EnsureSlotCount(int required)
        {
            Transform parent = buttonContainer != null ? buttonContainer : transform;
            while (_slots.Count < required && spellButtonPrefab != null)
            {
                SpellButtonUI created = Instantiate(spellButtonPrefab, parent);
                WireSlot(created);
                _slots.Add(created);
            }
        }

        private void WireSlot(SpellButtonUI slot)
        {
            if (slot == null) return;
            slot.OnSpellTapped -= HandleSpellTapped;
            slot.OnSpellTapped += HandleSpellTapped;
            slot.OnSpellInspectStarted -= HandleSpellInspectStarted;
            slot.OnSpellInspectStarted += HandleSpellInspectStarted;
            slot.OnSpellInspectEnded -= HandleSpellInspectEnded;
            slot.OnSpellInspectEnded += HandleSpellInspectEnded;
        }

        private void UnwireSlot(SpellButtonUI slot)
        {
            if (slot == null) return;
            slot.OnSpellTapped -= HandleSpellTapped;
            slot.OnSpellInspectStarted -= HandleSpellInspectStarted;
            slot.OnSpellInspectEnded -= HandleSpellInspectEnded;
        }

        private void HandleSpellTapped(SpellSO spell)
        {
            DismissTooltip();
            _onCastRequested?.Invoke(spell);
        }

        public void DismissTooltip()
        {
            if (tooltipPanel != null)
            {
                tooltipPanel.Hide();
            }
        }

        public void SetPanelActiveAndInteractable(bool visibleAndInteractable)
        {
            if (!visibleAndInteractable)
            {
                DismissTooltip();
            }

            if (TryGetComponent(out CanvasGroup cg))
            {
                cg.alpha = visibleAndInteractable ? 1f : 0f;
                cg.interactable = visibleAndInteractable;
                cg.blocksRaycasts = visibleAndInteractable;
            }

            if (gameObject.activeSelf != visibleAndInteractable)
            {
                gameObject.SetActive(visibleAndInteractable);
            }
        }

        private void HandleSpellInspectStarted(SpellSO spell, int remainingCooldown, int currentEnergy)
        {
            if (tooltipPanel == null)
            {
                return;
            }

            int effCost = spell != null ? spell.EnergyCost : 0;
            int effMaxCd = spell != null ? spell.CooldownTurns : 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].BoundSpell == spell)
                {
                    effCost = _slots[i].EffectiveEnergyCost;
                    effMaxCd = _slots[i].EffectiveMaxCooldownTurns;
                    break;
                }
            }

            tooltipPanel.Show(spell, remainingCooldown, effCost, effMaxCd, currentEnergy);
        }

        private void HandleSpellInspectEnded()
        {
            if (tooltipPanel != null)
            {
                tooltipPanel.Hide();
            }
        }
    }
}
