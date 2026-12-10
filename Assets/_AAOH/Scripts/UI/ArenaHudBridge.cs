using AAOH.AR;
using AAOH.AR.Targeting;
using AAOH.Core;
using AAOH.Data;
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
        [SerializeField] private PreBattleSetupUI preBattleSetupUI = null;
        [SerializeField] private ARArenaManager arenaManager = null;
        [SerializeField] private ArenaModeController arenaModeController = null;
        [SerializeField] private ArenaVisualController arenaVisualController = null;
        [SerializeField] private VFXPoolManager vfxPoolManager = null;
        [SerializeField] private ARPersonTrackingController personTrackingController = null;

        [Header("Optional Placement Controls")]
        [SerializeField] private GameObject expandedControlsGroup = null;
        [SerializeField] private Button lockArenaButton = null;
        [SerializeField] private TMP_Text lockArenaButtonText = null;
        [SerializeField] private Button resetArenaButton = null;
        [SerializeField] private Button toggleModeButton = null;
        [SerializeField] private TMP_Text modeIndicatorText = null;
        [SerializeField] private Button togglePersonTrackingButton = null;
        [SerializeField] private TMP_Text togglePersonTrackingText = null;
        [SerializeField] private TMP_Text placementHintText = null;

        [Header("Collapsible Corner Pill Styling")]
        [SerializeField] private Color unlockedPillColor = new Color(0.20f, 0.30f, 0.24f, 0.92f);
        [SerializeField] private Color lockedPillColor = new Color(0.14f, 0.20f, 0.28f, 0.78f);

        private void Awake()
        {
            if (preBattleSetupUI == null)
            {
                preBattleSetupUI = FindFirstObjectByType<PreBattleSetupUI>(FindObjectsInactive.Include);
            }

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

            if (togglePersonTrackingButton != null)
            {
                togglePersonTrackingButton.onClick.AddListener(HandleTogglePersonTrackingClicked);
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

            if (personTrackingController != null)
            {
                personTrackingController.OnLiveTrackingStateChanged += HandlePersonTrackingStateChanged;
            }

            if (preBattleSetupUI != null)
            {
                preBattleSetupUI.OnSetupSelectionChanged += SyncPreviewArenaVisuals;
            }

            if (battleSession != null && battleSession.CombatManager != null)
            {
                battleSession.CombatManager.OnBattleStarted += HandleBattleStartedEnsureArVisible;
            }

            RefreshPersonTrackingLabel();
            SyncPreviewArenaVisuals();
        }

        private void Start()
        {
            if (arenaModeController != null)
            {
                HandleModeChanged(arenaModeController.ActiveMode);
            }
            if (arenaManager != null)
            {
                HandlePlacementStateChanged(arenaManager.PlacementState);
            }
            SyncPreviewArenaVisuals();
        }

        private void OnDisable()
        {
            if (preBattleSetupUI != null)
            {
                preBattleSetupUI.OnSetupSelectionChanged -= SyncPreviewArenaVisuals;
            }

            if (battleSession != null && battleSession.CombatManager != null)
            {
                battleSession.CombatManager.OnBattleStarted -= HandleBattleStartedEnsureArVisible;
            }

            if (arenaManager != null)
            {
                arenaManager.OnPlacementStateChanged -= HandlePlacementStateChanged;
                arenaManager.OnArenaLockChanged -= HandleLockChanged;
            }

            if (arenaModeController != null)
            {
                arenaModeController.OnActiveModeChanged -= HandleModeChanged;
            }

            if (personTrackingController != null)
            {
                personTrackingController.OnLiveTrackingStateChanged -= HandlePersonTrackingStateChanged;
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

            if (togglePersonTrackingButton != null)
            {
                togglePersonTrackingButton.onClick.RemoveListener(HandleTogglePersonTrackingClicked);
            }

            if (arenaVisualController != null)
            {
                arenaVisualController.UnbindCombatManager();
            }
        }

        private void HandleBattleStartedEnsureArVisible(BattleStartedEvent _)
        {
            if (arenaModeController != null && !arenaModeController.IsNonARMode)
            {
                arenaModeController.EnsureOpponentInCameraViewIfOffscreen();
            }
        }

        private void HandleLockArenaClicked()
        {
            arenaManager?.ToggleArenaLock();
        }

        private void HandleResetArenaClicked()
        {
            if (arenaModeController != null && !arenaModeController.IsNonARMode)
            {
                arenaModeController.RecenterArArenaInFrontOfCamera();
                return;
            }

            arenaManager?.ResetPlacement();
        }

        private void HandleToggleModeClicked()
        {
            arenaModeController?.ToggleNonARMode();
        }

        private void HandleTogglePersonTrackingClicked()
        {
            personTrackingController?.ToggleLiveTracking();
            RefreshPersonTrackingLabel();
        }

        private void HandlePersonTrackingStateChanged(bool _)
        {
            RefreshPersonTrackingLabel();
        }

        private void HandleLockChanged(bool locked)
        {
            ApplyLockedCollapseState(locked);
        }

        private void HandleModeChanged(ArenaPlayMode mode)
        {
            bool isAr = mode == ArenaPlayMode.ARFoundation;
            if (arenaVisualController != null)
            {
                arenaVisualController.SetArPassthroughStageVisuals(isAr);
            }

            if (modeIndicatorText != null)
            {
                modeIndicatorText.text = mode == ArenaPlayMode.NonARTabletop
                    ? "Switch to AR Camera"
                    : "Switch to Normal Mode";
            }

            RefreshPersonTrackingLabel();
            if (arenaManager != null)
            {
                HandlePlacementStateChanged(arenaManager.PlacementState);
            }
        }

        private void RefreshPersonTrackingLabel()
        {
            if (togglePersonTrackingText == null && togglePersonTrackingButton == null)
            {
                return;
            }

            bool isTabletop = arenaModeController != null && arenaModeController.IsNonARMode;
            bool isLive = !isTabletop && personTrackingController != null && personTrackingController.IsLiveTrackingEnabled;

            if (togglePersonTrackingButton != null)
            {
                togglePersonTrackingButton.interactable = !isTabletop && personTrackingController != null;
            }

            if (togglePersonTrackingText != null)
            {
                togglePersonTrackingText.text = isTabletop
                    ? "Track: Stand-In"
                    : (isLive ? "Track: Live AR" : "Track: Stand-In");
            }
        }

        private void HandlePlacementStateChanged(ArenaPlacementState state)
        {
            bool isTabletop = arenaModeController != null && arenaModeController.IsNonARMode;
            bool isLocked = state == ArenaPlacementState.Locked;

            if (lockArenaButton != null)
            {
                lockArenaButton.interactable = !isTabletop && (state == ArenaPlacementState.PlacedAdjustable || isLocked);
            }

            ApplyLockedCollapseState(isLocked);

            if (placementHintText != null)
            {
                if (isTabletop)
                {
                    placementHintText.text = "Normal Mode (No Camera)";
                    return;
                }

                switch (state)
                {
                    case ArenaPlacementState.SearchingPlane:
                        placementHintText.text = "AR Live • Aim or tap floor to orient Arena";
                        break;
                    case ArenaPlacementState.ReadyToPlace:
                        placementHintText.text = "AR Live • Tap floor to orient Arena";
                        break;
                    case ArenaPlacementState.PlacedAdjustable:
                        placementHintText.text = "AR Live • Tap floor to orient, or Lock";
                        break;
                    case ArenaPlacementState.Locked:
                        placementHintText.text = "AR Arena Locked";
                        break;
                }
            }
        }

        private void SyncPreviewArenaVisuals()
        {
            if (arenaVisualController == null || preBattleSetupUI == null || !preBattleSetupUI.gameObject.activeInHierarchy)
            {
                return;
            }

            MatchSetup preview = preBattleSetupUI.BuildMatchSetup();
            if (preview != null)
            {
                arenaVisualController.ApplyTerrain(preview.Terrain);
                arenaVisualController.ApplyPathOffsets(preview.PlayerPath, preview.OpponentPath);
                arenaVisualController.ApplyOpponentGuild(preview.OpponentGuild);
            }
        }

        private void ApplyLockedCollapseState(bool locked)
        {
            bool showExpanded = !locked;
            if (expandedControlsGroup != null)
            {
                if (expandedControlsGroup.activeSelf != showExpanded)
                {
                    expandedControlsGroup.SetActive(showExpanded);
                }
            }
            else
            {
                if (placementHintText != null && placementHintText.gameObject.activeSelf != showExpanded)
                {
                    placementHintText.gameObject.SetActive(showExpanded);
                }

                if (resetArenaButton != null && resetArenaButton.gameObject.activeSelf != showExpanded)
                {
                    resetArenaButton.gameObject.SetActive(showExpanded);
                }

                if (togglePersonTrackingButton != null && togglePersonTrackingButton.gameObject.activeSelf != showExpanded)
                {
                    togglePersonTrackingButton.gameObject.SetActive(showExpanded);
                }
            }

            // Always keep the Normal <-> AR Camera toggle reachable even when AR placement is locked.
            if (toggleModeButton != null && !toggleModeButton.gameObject.activeSelf)
            {
                toggleModeButton.gameObject.SetActive(true);
            }

            if (lockArenaButtonText != null)
            {
                lockArenaButtonText.text = locked ? "Unlock Arena" : "Lock Arena";
            }

            if (lockArenaButton != null && lockArenaButton.targetGraphic is Image pillImage)
            {
                pillImage.color = locked ? lockedPillColor : unlockedPillColor;
            }
        }
    }
}
