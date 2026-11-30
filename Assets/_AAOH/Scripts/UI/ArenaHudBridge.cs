using AAOH.AR;
using AAOH.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Optional bridge connecting Phase 3 UI controls (Lock Arena button, Non-AR Mode toggle,
    /// placement prompt) and BattleSessionController's CombatManager to Phase 4/5 AR & VFX rigs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaHudBridge : MonoBehaviour
    {
        [Header("Phase 3, 4 & 5 References")]
        [SerializeField] private BattleSessionController battleSession = null;
        [SerializeField] private ARArenaManager arenaManager = null;
        [SerializeField] private ArenaModeController arenaModeController = null;
        [SerializeField] private ArenaVisualController arenaVisualController = null;
        [SerializeField] private VFXPoolManager vfxPoolManager = null;

        [Header("Optional Placement Controls")]
        [SerializeField] private Button lockArenaButton = null;
        [SerializeField] private TMP_Text lockArenaButtonText = null;
        [SerializeField] private Button resetArenaButton = null;
        [SerializeField] private Button toggleModeButton = null;
        [SerializeField] private TMP_Text modeIndicatorText = null;
        [SerializeField] private TMP_Text placementHintText = null;

        private void Awake()
        {
            if (battleSession != null && arenaVisualController != null)
            {
                arenaVisualController.BindCombatManager(battleSession.CombatManager);
            }

            if (vfxPoolManager != null && arenaVisualController != null)
            {
                vfxPoolManager.SetAnchors(arenaVisualController.PlayerAnchor, arenaVisualController.OpponentAnchor);
            }

            if (lockArenaButton != null)
            {
                lockArenaButton.onClick.AddListener(HandleLockArenaClicked);
            }

            if (resetArenaButton != null)
            {
                resetArenaButton.onClick.AddListener(HandleResetArenaClicked);
            }

            if (toggleModeButton != null)
            {
                toggleModeButton.onClick.AddListener(HandleToggleModeClicked);
            }
        }

        private void OnEnable()
        {
            if (arenaManager != null)
            {
                arenaManager.OnPlacementStateChanged += HandlePlacementStateChanged;
                arenaManager.OnArenaLockChanged += HandleLockChanged;
                HandlePlacementStateChanged(arenaManager.PlacementState);
            }

            if (arenaModeController != null)
            {
                arenaModeController.OnActiveModeChanged += HandleModeChanged;
                HandleModeChanged(arenaModeController.ActiveMode);
            }
        }

        private void OnDisable()
        {
            if (arenaManager != null)
            {
                arenaManager.OnPlacementStateChanged -= HandlePlacementStateChanged;
                arenaManager.OnArenaLockChanged -= HandleLockChanged;
            }

            if (arenaModeController != null)
            {
                arenaModeController.OnActiveModeChanged -= HandleModeChanged;
            }
        }

        private void OnDestroy()
        {
            if (lockArenaButton != null)
            {
                lockArenaButton.onClick.RemoveListener(HandleLockArenaClicked);
            }

            if (resetArenaButton != null)
            {
                resetArenaButton.onClick.RemoveListener(HandleResetArenaClicked);
            }

            if (toggleModeButton != null)
            {
                toggleModeButton.onClick.RemoveListener(HandleToggleModeClicked);
            }

            if (arenaVisualController != null)
            {
                arenaVisualController.UnbindCombatManager();
            }
        }

        private void HandleLockArenaClicked()
        {
            arenaManager?.ToggleArenaLock();
        }

        private void HandleResetArenaClicked()
        {
            arenaManager?.ResetPlacement();
        }

        private void HandleToggleModeClicked()
        {
            arenaModeController?.ToggleNonARMode();
        }

        private void HandleLockChanged(bool locked)
        {
            if (lockArenaButtonText != null)
            {
                lockArenaButtonText.text = locked ? "Unlock Arena" : "Lock Arena";
            }
        }

        private void HandleModeChanged(ArenaPlayMode mode)
        {
            if (modeIndicatorText != null)
            {
                modeIndicatorText.text = mode == ArenaPlayMode.NonARTabletop ? "TABLETOP" : "AR MODE";
            }
        }

        private void HandlePlacementStateChanged(ArenaPlacementState state)
        {
            if (lockArenaButton != null)
            {
                lockArenaButton.interactable = state == ArenaPlacementState.PlacedAdjustable || state == ArenaPlacementState.Locked;
            }

            if (lockArenaButtonText != null)
            {
                lockArenaButtonText.text = state == ArenaPlacementState.Locked ? "Unlock Arena" : "Lock Arena";
            }

            if (placementHintText != null)
            {
                switch (state)
                {
                    case ArenaPlacementState.SearchingPlane:
                        placementHintText.text = "Scan a flat surface...";
                        break;
                    case ArenaPlacementState.ReadyToPlace:
                        placementHintText.text = "Tap surface to place Arena";
                        break;
                    case ArenaPlacementState.PlacedAdjustable:
                        placementHintText.text = "Drag / Pinch / Twist to adjust, then Lock";
                        break;
                    case ArenaPlacementState.Locked:
                        placementHintText.text = "Arena Locked";
                        break;
                }
            }
        }
    }
}
