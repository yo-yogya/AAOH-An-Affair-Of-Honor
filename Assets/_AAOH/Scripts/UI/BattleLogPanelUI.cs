using System;
using System.Collections.Generic;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Pokémon FireRed-style battle narration panel occupying the bottom dock slot in place of the move list.
    /// Supports real-width 2-line TMP auto-pagination, typewriter reveal, speed preferences,
    /// fast-forward taps, and blinking ▼ confirm prompts (§4).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleLogPanelUI : MonoBehaviour, IPointerDownHandler
    {
        private const string TextSpeedPrefKey = "AAOH_BattleLog_TextSpeed";

        private enum DisplayPhase
        {
            Idle = 0,
            Typing = 1,
            AutoHolding = 2,
            WaitingForInput = 3
        }

        [Header("Configuration & Bindings")]
        [SerializeField] private BattleLogConfigSO config = null;
        [SerializeField] private CanvasGroup canvasGroup = null;
        [SerializeField] private TMP_Text messageText = null;
        [SerializeField] private TMP_Text waitCursorText = null;
        [SerializeField] private Button tapAdvanceButton = null;

        private readonly List<string> _pages = new List<string>(4);
        private BattleLogTextSpeed _textSpeedOverride = BattleLogTextSpeed.Medium;
        private bool _loadedSpeedPref;

        private DisplayPhase _phase = DisplayPhase.Idle;
        private int _currentPageIndex;
        private int _currentPageCharCount;
        private int _revealedCharCount;
        private float _typingAccum;
        private float _secondsPerChar;
        private float _autoHoldRemaining;
        private float _overrideAutoHoldSeconds = -1f;
        private float _cursorBlinkTimer;
        private bool _waitForInputMode;
        private bool _leaveMessageVisibleOnComplete = true;
        private bool _confirmTriggeredThisFrame;
        private string _lastDisplayedPageText = string.Empty;
        private Action _onMessageComplete;

        public bool IsOpen => gameObject.activeSelf && (canvasGroup == null || canvasGroup.alpha > 0.01f);
        public bool IsBusy => _phase != DisplayPhase.Idle;
        public bool IsWaitingForInput => _phase == DisplayPhase.WaitingForInput;
        public bool IsTyping => _phase == DisplayPhase.Typing;
        public string CurrentFullPageText => !string.IsNullOrEmpty(_lastDisplayedPageText)
            ? _lastDisplayedPageText
            : (messageText != null ? messageText.text : string.Empty);
        public int CurrentVisibleCharacters => messageText != null ? messageText.maxVisibleCharacters : _revealedCharCount;
        public int PageCount => _pages.Count;

        public BattleLogTextSpeed ConfiguredTextSpeed
        {
            get
            {
                if (!_loadedSpeedPref)
                {
                    _loadedSpeedPref = true;
                    BattleLogConfigSO cfg = ResolveConfig();
                    if (PlayerPrefs.HasKey(TextSpeedPrefKey))
                    {
                        int saved = PlayerPrefs.GetInt(TextSpeedPrefKey, (int)cfg.DefaultTextSpeed);
                        _textSpeedOverride = Enum.IsDefined(typeof(BattleLogTextSpeed), saved)
                            ? (BattleLogTextSpeed)saved
                            : cfg.DefaultTextSpeed;
                    }
                    else
                    {
                        _textSpeedOverride = cfg.DefaultTextSpeed;
                    }
                }
                return _textSpeedOverride;
            }
        }

        public event Action<BattleLogTextSpeed> OnTextSpeedChanged;

        private void Awake()
        {
            if (canvasGroup == null)
            {
                TryGetComponent(out canvasGroup);
            }

            if (tapAdvanceButton != null)
            {
                tapAdvanceButton.onClick.AddListener(HandleTapAdvance);
            }

            HideCursor();
        }

        private void OnDestroy()
        {
            if (tapAdvanceButton != null)
            {
                tapAdvanceButton.onClick.RemoveListener(HandleTapAdvance);
            }
        }

        private void Update()
        {
            _confirmTriggeredThisFrame = false;

            if (_phase == DisplayPhase.Idle)
            {
                return;
            }

            CheckKeyboardConfirm();

            BattleLogConfigSO cfg = ResolveConfig();
            float dt = Mathf.Min(Mathf.Max(0f, Time.unscaledDeltaTime), cfg.MaxFrameDtSeconds) * Mathf.Max(0f, Time.timeScale);
            if (dt > 0f)
            {
                Step(dt);
            }
        }

        public void SetTextSpeed(BattleLogTextSpeed speed)
        {
            _loadedSpeedPref = true;
            _textSpeedOverride = speed;
            PlayerPrefs.SetInt(TextSpeedPrefKey, (int)speed);
            PlayerPrefs.Save();
            OnTextSpeedChanged?.Invoke(speed);
        }

        public BattleLogTextSpeed CycleTextSpeed()
        {
            BattleLogTextSpeed next = (BattleLogTextSpeed)(((int)ConfiguredTextSpeed + 1) % 4);
            SetTextSpeed(next);
            return next;
        }

        public string GetTextSpeedShortLabel()
        {
            switch (ConfiguredTextSpeed)
            {
                case BattleLogTextSpeed.Slow: return "Text: Slow";
                case BattleLogTextSpeed.Fast: return "Text: Fast";
                case BattleLogTextSpeed.Instant: return "Text: Inst";
                default: return "Text: Med";
            }
        }

        public void EnterLogMode()
        {
            if (this == null)
            {
                return;
            }

            ClearPendingMessageInternal(clearText: true);
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }

            if (messageText != null)
            {
                messageText.text = string.Empty;
                messageText.maxVisibleCharacters = 0;
            }

            HideCursor();
        }

        public void ExitLogModeImmediate()
        {
            if (this == null)
            {
                return;
            }

            ClearPendingMessageInternal(clearText: true);

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }

            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        public void ShowMessage(
            string fullText,
            bool waitForInput = false,
            float overrideAutoHoldSeconds = -1f,
            bool leaveVisibleOnComplete = true,
            Action onComplete = null)
        {
            EnterLogMode();

            string safeText = fullText ?? string.Empty;
            if (string.IsNullOrEmpty(safeText))
            {
                onComplete?.Invoke();
                return;
            }

            _waitForInputMode = waitForInput;
            _overrideAutoHoldSeconds = overrideAutoHoldSeconds;
            _leaveMessageVisibleOnComplete = leaveVisibleOnComplete;
            _onMessageComplete = onComplete;

            PaginateText(safeText, _pages);
            _currentPageIndex = 0;
            StartCurrentPage();
        }

        public void Step(float deltaSeconds)
        {
            if (_phase == DisplayPhase.Idle)
            {
                return;
            }

            BattleLogConfigSO cfg = ResolveConfig();
            if (_phase == DisplayPhase.Typing)
            {
                if (_secondsPerChar <= 0.0001f)
                {
                    CompleteCurrentPageTyping();
                    return;
                }

                _typingAccum += Mathf.Max(0f, deltaSeconds);
                while (_typingAccum >= _secondsPerChar && _revealedCharCount < _currentPageCharCount)
                {
                    _typingAccum -= _secondsPerChar;
                    _revealedCharCount++;
                }

                ApplyRevealedCharacters(_revealedCharCount);

                if (_revealedCharCount >= _currentPageCharCount)
                {
                    CompleteCurrentPageTyping();
                }
            }
            else if (_phase == DisplayPhase.AutoHolding)
            {
                _autoHoldRemaining -= Mathf.Max(0f, deltaSeconds);
                if (_autoHoldRemaining <= 0f)
                {
                    AdvanceToNextPageOrFinish();
                }
            }
            else if (_phase == DisplayPhase.WaitingForInput)
            {
                _cursorBlinkTimer += Mathf.Max(0f, deltaSeconds);
                if (waitCursorText != null)
                {
                    float period = 1f / Mathf.Max(0.5f, cfg.WaitCursorBlinkHz);
                    bool visible = (_cursorBlinkTimer % period) < (period * 0.5f);
                    waitCursorText.enabled = visible;
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            HandleTapAdvance();
        }

        /// <summary>
        /// Implements §4.3 Fast-Forward & Confirm:
        /// typing -> finish page immediately; hold/wait -> skip hold or confirm ▼.
        /// </summary>
        public void HandleConfirmOrTap()
        {
            if (_phase == DisplayPhase.Idle)
            {
                return;
            }

            if (_phase == DisplayPhase.Typing)
            {
                CompleteCurrentPageTyping();
                return;
            }

            if (_phase == DisplayPhase.AutoHolding || _phase == DisplayPhase.WaitingForInput)
            {
                AdvanceToNextPageOrFinish();
            }
        }

        public static void SplitPagesForTmp(TMP_Text textComponent, string fullText, int maxLinesPerPage, List<string> outPages)
        {
            outPages.Clear();
            if (string.IsNullOrEmpty(fullText))
            {
                return;
            }

            if (textComponent == null)
            {
                outPages.Add(fullText);
                return;
            }

            int safeMaxLines = Mathf.Max(1, maxLinesPerPage);
            string prevText = textComponent.text;
            int prevMaxVisible = textComponent.maxVisibleCharacters;
            TextOverflowModes prevOverflow = textComponent.overflowMode;
            textComponent.overflowMode = TextOverflowModes.Overflow;
            textComponent.textWrappingMode = TextWrappingModes.Normal;
            textComponent.maxVisibleCharacters = int.MaxValue;

            try
            {
                string remaining = fullText.Trim();
                int guard = 0;
                while (!string.IsNullOrEmpty(remaining) && guard < 24)
                {
                    guard++;
                    textComponent.text = remaining;
                    textComponent.ForceMeshUpdate(ignoreActiveState: true);
                    TMP_TextInfo info = textComponent.textInfo;

                    if (info.lineCount <= safeMaxLines || info.characterCount <= 0)
                    {
                        outPages.Add(remaining);
                        break;
                    }

                    TMP_LineInfo lastVisibleLine = info.lineInfo[safeMaxLines - 1];
                    int endInfoIdx = lastVisibleLine.lastCharacterIndex;
                    if (endInfoIdx < 0 || endInfoIdx >= info.characterInfo.Length)
                    {
                        outPages.Add(remaining);
                        break;
                    }

                    int rawEndCharIdx = info.characterInfo[endInfoIdx].index + Mathf.Max(1, info.characterInfo[endInfoIdx].stringLength);
                    rawEndCharIdx = Mathf.Clamp(rawEndCharIdx, 1, remaining.Length);

                    string page = remaining.Substring(0, rawEndCharIdx).TrimEnd();
                    if (string.IsNullOrEmpty(page))
                    {
                        outPages.Add(remaining);
                        break;
                    }

                    outPages.Add(page);
                    remaining = rawEndCharIdx < remaining.Length
                        ? remaining.Substring(rawEndCharIdx).TrimStart()
                        : string.Empty;
                }
            }
            finally
            {
                textComponent.overflowMode = prevOverflow;
                textComponent.text = prevText;
                textComponent.maxVisibleCharacters = prevMaxVisible;
            }

            if (outPages.Count == 0)
            {
                outPages.Add(fullText);
            }
        }

        private void PaginateText(string safeText, List<string> outPages)
        {
            BattleLogConfigSO cfg = ResolveConfig();
            SplitPagesForTmp(messageText, safeText, cfg.MaxVisibleLines, outPages);
        }

        private void StartCurrentPage()
        {
            if (_currentPageIndex >= _pages.Count)
            {
                FinishMessageSequence();
                return;
            }

            BattleLogConfigSO cfg = ResolveConfig();
            cfg.GetSpeedTimings(ConfiguredTextSpeed, out int msPerChar, out int _);
            _secondsPerChar = msPerChar / 1000f;
            _typingAccum = 0f;
            _cursorBlinkTimer = 0f;
            HideCursor();

            string page = _pages[_currentPageIndex];
            _lastDisplayedPageText = page;
            if (messageText != null)
            {
                messageText.text = page;
                messageText.textWrappingMode = TextWrappingModes.Normal;
                messageText.overflowMode = TextOverflowModes.Overflow;
                messageText.maxVisibleCharacters = 0;
                messageText.ForceMeshUpdate(ignoreActiveState: true);
                _currentPageCharCount = Mathf.Max(page.Length, messageText.textInfo.characterCount);
            }
            else
            {
                _currentPageCharCount = page.Length;
            }

            _revealedCharCount = 0;
            _phase = DisplayPhase.Typing;

            if (_secondsPerChar <= 0.0001f || _currentPageCharCount <= 0)
            {
                CompleteCurrentPageTyping();
            }
        }

        private void CompleteCurrentPageTyping()
        {
            _revealedCharCount = _currentPageCharCount;
            ApplyRevealedCharacters(int.MaxValue);

            BattleLogConfigSO cfg = ResolveConfig();
            cfg.GetSpeedTimings(ConfiguredTextSpeed, out _, out int autoHoldMs);

            bool hasMorePages = _currentPageIndex + 1 < _pages.Count;
            bool mustWaitForInput = _waitForInputMode && !hasMorePages;

            if (mustWaitForInput)
            {
                _phase = DisplayPhase.WaitingForInput;
                _cursorBlinkTimer = 0f;
                if (waitCursorText != null)
                {
                    waitCursorText.enabled = true;
                }
            }
            else
            {
                _phase = DisplayPhase.AutoHolding;
                _autoHoldRemaining = _overrideAutoHoldSeconds >= 0f && !hasMorePages
                    ? _overrideAutoHoldSeconds
                    : (autoHoldMs / 1000f);

                if (hasMorePages && _waitForInputMode)
                {
                    _phase = DisplayPhase.WaitingForInput;
                    if (waitCursorText != null)
                    {
                        waitCursorText.enabled = true;
                    }
                }
                else if (_autoHoldRemaining <= 0.0001f)
                {
                    AdvanceToNextPageOrFinish();
                }
            }
        }

        private void AdvanceToNextPageOrFinish()
        {
            HideCursor();
            _currentPageIndex++;
            if (_currentPageIndex < _pages.Count)
            {
                StartCurrentPage();
            }
            else
            {
                FinishMessageSequence();
            }
        }

        private void FinishMessageSequence()
        {
            HideCursor();
            _phase = DisplayPhase.Idle;

            if (!_leaveMessageVisibleOnComplete)
            {
                _lastDisplayedPageText = string.Empty;
                if (messageText != null)
                {
                    messageText.text = string.Empty;
                    messageText.maxVisibleCharacters = 0;
                }
            }
            else if (messageText != null)
            {
                messageText.maxVisibleCharacters = int.MaxValue;
            }

            Action cb = _onMessageComplete;
            _onMessageComplete = null;
            cb?.Invoke();
        }

        private void ApplyRevealedCharacters(int count)
        {
            if (messageText != null)
            {
                messageText.maxVisibleCharacters = count;
            }
        }

        private void ClearPendingMessageInternal(bool clearText)
        {
            _phase = DisplayPhase.Idle;
            _onMessageComplete = null;
            _pages.Clear();
            _currentPageIndex = 0;
            _revealedCharCount = 0;
            _typingAccum = 0f;
            _autoHoldRemaining = 0f;
            HideCursor();

            if (clearText)
            {
                _lastDisplayedPageText = string.Empty;
                if (messageText != null)
                {
                    messageText.text = string.Empty;
                    messageText.maxVisibleCharacters = 0;
                }
            }
        }

        private void HideCursor()
        {
            if (waitCursorText != null)
            {
                waitCursorText.enabled = false;
            }
        }

        private void HandleTapAdvance()
        {
            if (_confirmTriggeredThisFrame)
            {
                return;
            }
            _confirmTriggeredThisFrame = true;
            HandleConfirmOrTap();
        }

        private void CheckKeyboardConfirm()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.enterKey.wasPressedThisFrame ||
                kb.numpadEnterKey.wasPressedThisFrame ||
                kb.spaceKey.wasPressedThisFrame)
            {
                HandleTapAdvance();
            }
        }

        private BattleLogConfigSO ResolveConfig()
        {
            if (config == null)
            {
                config = BattleLogConfigSO.CreateTransient();
            }
            return config;
        }
    }
}
