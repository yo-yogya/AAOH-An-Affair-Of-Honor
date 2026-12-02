using System;
using AAOH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// End-of-match modal displaying Victory/Defeat/Draw outcome and rematch/setup actions.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleResultModalUI : MonoBehaviour
    {
        [Header("Transition Fade")]
        [SerializeField] private CanvasGroup canvasGroup = null;
        [Min(0f)] [SerializeField] private float fadeDurationSeconds = CanvasGroupFader.DefaultFadeDurationSeconds;

        [Header("Text Elements")]
        [SerializeField] private TMP_Text titleText = null;
        [SerializeField] private TMP_Text summaryText = null;
        [SerializeField] private Image headerBannerImage = null;

        [Header("Buttons (Min 120px Touch Height)")]
        [SerializeField] private Button rematchButton = null;
        [SerializeField] private Button changeSetupButton = null;

        [Header("Outcome Colors")]
        [SerializeField] private Color victoryColor = new Color(0.18f, 0.78f, 0.42f, 1f);
        [SerializeField] private Color defeatColor = new Color(0.86f, 0.24f, 0.24f, 1f);
        [SerializeField] private Color drawColor = new Color(0.85f, 0.68f, 0.24f, 1f);

        private Action _onRematchRequested;
        private Action _onSetupRequested;
        private CanvasGroupFader _fader;

        private void Awake()
        {
            if (canvasGroup == null)
            {
                TryGetComponent(out canvasGroup);
            }

            if (rematchButton != null)
            {
                rematchButton.onClick.AddListener(HandleRematchClicked);
            }

            if (changeSetupButton != null)
            {
                changeSetupButton.onClick.AddListener(HandleSetupClicked);
            }

            Hide();
        }

        private void Update()
        {
            _fader.Tick(gameObject, canvasGroup, Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            if (rematchButton != null)
            {
                rematchButton.onClick.RemoveListener(HandleRematchClicked);
            }

            if (changeSetupButton != null)
            {
                changeSetupButton.onClick.RemoveListener(HandleSetupClicked);
            }
        }

        public void BindCallbacks(Action onRematchRequested, Action onSetupRequested)
        {
            _onRematchRequested = onRematchRequested;
            _onSetupRequested = onSetupRequested;
        }

        public void Show(in BattleEndedEvent evt)
        {
            _fader.BeginFadeIn(gameObject, canvasGroup, fadeDurationSeconds, blocksRaycasts: true, interactable: true);

            string title;
            Color accent;
            switch (evt.Outcome)
            {
                case BattleOutcome.PlayerVictory:
                    title = "VICTORY";
                    accent = victoryColor;
                    break;
                case BattleOutcome.OpponentVictory:
                    title = "DEFEAT";
                    accent = defeatColor;
                    break;
                default:
                    title = "DRAW";
                    accent = drawColor;
                    break;
            }

            if (titleText != null)
            {
                titleText.text = title;
                titleText.color = accent;
            }

            if (headerBannerImage != null)
            {
                headerBannerImage.color = accent;
            }

            if (summaryText != null)
            {
                summaryText.text =
                    $"Rounds: {evt.TotalRounds}  |  Turns: {evt.TotalTurns}\n" +
                    $"Your HP: {evt.PlayerFinalHealth}  |  Opponent HP: {evt.OpponentFinalHealth}\n" +
                    $"{evt.EndReason}";
            }
        }

        public void Hide()
        {
            _fader.HideImmediate(gameObject, canvasGroup);
        }

        public void HideAnimated()
        {
            _fader.BeginFadeOut(gameObject, canvasGroup, fadeDurationSeconds);
        }

        public void StepTransition(float deltaTime)
        {
            _fader.Tick(gameObject, canvasGroup, deltaTime);
        }

        private void HandleRematchClicked()
        {
            Hide();
            _onRematchRequested?.Invoke();
        }

        private void HandleSetupClicked()
        {
            Hide();
            _onSetupRequested?.Invoke();
        }
    }
}
