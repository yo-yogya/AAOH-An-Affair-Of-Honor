using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using AAOH.Core;
using AAOH.Data;
using AAOH.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.Net
{
    /// <summary>
    /// Code-only UGUI overlay on its own high-sorting Canvas providing:
    /// - "MULTIPLAYER" pill button while PreBattleSetupUI is visible
    /// - LAN Host / Join modal reading local picks from setupUI.BuildMatchSetup()
    /// - Waiting-for-rematch overlay with Leave button
    /// - Error / Disconnect / Out-of-sync notice banner
    /// Zero scene or prefab edits required.
    /// </summary>
    public sealed class NetLobbyOverlay : MonoBehaviour
    {
        private static readonly Color DarkPanelBg = new Color(0.05f, 0.08f, 0.13f, 0.98f);
        private static readonly Color DimmerBg = new Color(0.02f, 0.03f, 0.05f, 0.76f);
        private static readonly Color InputBg = new Color(0.03f, 0.05f, 0.09f, 1f);
        private static readonly Color TealBtn = new Color(0.11f, 0.25f, 0.38f, 1f);
        private static readonly Color EmeraldBtn = new Color(0.10f, 0.30f, 0.26f, 1f);
        private static readonly Color AmberBtn = new Color(0.36f, 0.20f, 0.10f, 1f);
        private static readonly Color SlateBtn = new Color(0.14f, 0.19f, 0.27f, 1f);
        private static readonly Color GoldAccent = new Color(0.95f, 0.84f, 0.56f, 1f);

        private BattleSessionController _session;
        private PreBattleSetupUI _setupUI;
        private NetConnection _connection;
        private NetMatchAuthority _authority;

        private Canvas _canvas;
        private TMP_FontAsset _font;
        private Sprite _whiteSprite;

        private GameObject _entryBtnGo;
        private GameObject _lobbyRoot;
        private TMP_Text _picksSummaryText;
        private Button _hostOnlineBtn;
        private TMP_InputField _hostedCodeDisplay;
        private Button _copyCodeBtn;
        private TMP_InputField _joinCodeInput;
        private Button _joinOnlineBtn;
        private TMP_InputField _portInput;
        private TMP_InputField _ipInput;
        private TMP_Text _statusText;
        private Button _hostLanBtn;
        private Button _joinLanBtn;
        private Button _cancelBtn;

        private GameObject _rematchWaitRoot;
        private GameObject _noticeRoot;
        private TMP_Text _noticeText;

        private bool _lobbyOpen;

        public void Initialize(
            BattleSessionController session,
            PreBattleSetupUI setupUI,
            NetConnection connection,
            NetMatchAuthority authority)
        {
            _session = session;
            _setupUI = setupUI;
            _connection = connection;
            _authority = authority;

            ResolveFont();
            EnsureWhiteSprite();
            BuildUiHierarchy();
            AAOHMenuSfxController.BindHierarchyStatic(transform);
            if (_entryBtnGo != null && AAOHSceneLaunchArgs.IsSingleplayerSession)
            {
                _entryBtnGo.SetActive(false);
            }

            if (_connection != null)
            {
                _connection.OnStatusChanged += HandleStatusChanged;
                _connection.OnJoinCodeChanged += RefreshJoinCodeDisplay;
            }
            if (_authority != null)
            {
                _authority.OnErrorOrAbortNotice += ShowNotice;
                _authority.OnRematchWaitingChanged += RefreshRematchWaiting;
                _authority.OnOnlineBusyChanged += RefreshActionButtonsInteractable;
            }
            if (_setupUI != null)
            {
                _setupUI.OnSetupSelectionChanged += RefreshPicksSummary;
            }
        }

        private void OnDestroy()
        {
            if (_connection != null)
            {
                _connection.OnStatusChanged -= HandleStatusChanged;
                _connection.OnJoinCodeChanged -= RefreshJoinCodeDisplay;
            }
            if (_authority != null)
            {
                _authority.OnErrorOrAbortNotice -= ShowNotice;
                _authority.OnRematchWaitingChanged -= RefreshRematchWaiting;
                _authority.OnOnlineBusyChanged -= RefreshActionButtonsInteractable;
            }
            if (_setupUI != null) _setupUI.OnSetupSelectionChanged -= RefreshPicksSummary;
            if (_joinCodeInput != null)
            {
                _joinCodeInput.onValidateInput -= ValidateUpperCaseInputChar;
                _joinCodeInput.onValueChanged.RemoveListener(HandleJoinCodeValueChanged);
                _joinCodeInput.onSubmit.RemoveListener(HandleJoinCodeSubmit);
            }

            if (_whiteSprite != null)
            {
                if (_whiteSprite.texture != null) Destroy(_whiteSprite.texture);
                Destroy(_whiteSprite);
                _whiteSprite = null;
            }
        }

        private void Start()
        {
            if (AAOHSceneLaunchArgs.ConsumeOpenMultiplayerLobby())
            {
                OpenLobby();
            }
        }

        private void Update()
        {
            if (_entryBtnGo == null || _setupUI == null) return;

            bool setupActive = _setupUI.gameObject.activeInHierarchy;
            bool inOnlineMatch = _authority != null && _authority.IsOnlineActive;
            bool showEntry = !AAOHSceneLaunchArgs.IsSingleplayerSession && setupActive && !inOnlineMatch && !_lobbyOpen;
            if (_entryBtnGo.activeSelf != showEntry)
            {
                _entryBtnGo.SetActive(showEntry);
            }
        }

        public void OpenLobby()
        {
            _lobbyOpen = true;
            if (_lobbyRoot != null) _lobbyRoot.SetActive(true);
            HideNotice();
            RefreshPicksSummary();
            RefreshJoinCodeDisplay(_connection != null ? _connection.CurrentJoinCode : string.Empty);
            RefreshActionButtonsInteractable(_authority != null && _authority.IsOnlineOperationInFlight);
            HandleStatusChanged(_connection != null ? _connection.StatusText : "Ready for 1v1 Turn-Based");
        }

        public void CloseLobbyAndCancel()
        {
            _lobbyOpen = false;
            if (_lobbyRoot != null) _lobbyRoot.SetActive(false);
            _authority?.CancelLobby();
        }

        public void HideAllForBattleStart()
        {
            _lobbyOpen = false;
            if (_lobbyRoot != null) _lobbyRoot.SetActive(false);
            if (_rematchWaitRoot != null) _rematchWaitRoot.SetActive(false);
            HideNotice();
        }

        public void HideAllForCleanup()
        {
            _lobbyOpen = false;
            if (_lobbyRoot != null) _lobbyRoot.SetActive(false);
            if (_rematchWaitRoot != null) _rematchWaitRoot.SetActive(false);
        }

        public void ShowRematchWaiting(bool show)
        {
            if (_rematchWaitRoot != null && _rematchWaitRoot.activeSelf != show)
            {
                _rematchWaitRoot.SetActive(show);
            }
        }

        public void ShowNotice(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (_noticeRoot != null) _noticeRoot.SetActive(true);
            if (_noticeText != null) _noticeText.text = message;
        }

        public void HideNotice()
        {
            if (_noticeRoot != null) _noticeRoot.SetActive(false);
        }

        private void RefreshRematchWaiting()
        {
            if (_authority == null) return;
            ShowRematchWaiting(_authority.LocalRematchRequested && !_authority.RemoteRematchRequested);
        }

        private void HandleStatusChanged(string text)
        {
            if (_statusText != null)
            {
                string extra = (_connection != null && _connection.IsHost && _connection.IsListening)
                    ? $" (IP: {GetLocalIPv4()})"
                    : string.Empty;
                _statusText.text = (text ?? string.Empty) + extra;
            }
        }

        private void RefreshPicksSummary()
        {
            if (_picksSummaryText == null || _setupUI == null) return;
            MatchSetup pick = _setupUI.BuildMatchSetup();
            if (pick == null)
            {
                _picksSummaryText.text = "Select Guild & Path on Setup screen first.";
                return;
            }

            string gName = pick.PlayerGuild != null ? pick.PlayerGuild.GuildName : "-";
            string pName = pick.PlayerPath != null ? pick.PlayerPath.DisplayName : "-";
            string tName = pick.Terrain != null ? pick.Terrain.DisplayName : "Neutral Nexus";
            _picksSummaryText.text = $"Your Pick: {gName} • {pName}\nHost Arena: {tName}";
        }

        private void OnHostOnlineClicked()
        {
            HideNotice();
            RefreshPicksSummary();
            _authority?.StartHostOnline();
        }

        private void OnJoinOnlineClicked()
        {
            HideNotice();
            RefreshPicksSummary();
            string code = NormalizeJoinCodeInputField();
            _authority?.StartJoinOnline(code);
        }

        private string NormalizeJoinCodeInputField()
        {
            if (_joinCodeInput == null)
            {
                return string.Empty;
            }

            string normalized = UnityOnlineSessionService.NormalizeJoinCode(_joinCodeInput.text);
            if (!string.Equals(_joinCodeInput.text, normalized, System.StringComparison.Ordinal))
            {
                _joinCodeInput.SetTextWithoutNotify(normalized);
                _joinCodeInput.ForceLabelUpdate();
            }
            return normalized;
        }

        private static char ValidateUpperCaseInputChar(string text, int charIndex, char addedChar)
        {
            return char.ToUpperInvariant(addedChar);
        }

        private void HandleJoinCodeValueChanged(string value)
        {
            if (_joinCodeInput == null || string.IsNullOrEmpty(value))
            {
                return;
            }

            bool hasLower = false;
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                if (char.ToUpperInvariant(ch) != ch)
                {
                    hasLower = true;
                    break;
                }
            }

            if (!hasLower)
            {
                return;
            }

            int stringPos = _joinCodeInput.stringPosition;
            int stringAnchor = _joinCodeInput.selectionStringAnchorPosition;
            int stringFocus = _joinCodeInput.selectionStringFocusPosition;

            string upper = UnityOnlineSessionService.ToUpperInvariantFixedLength(value);
            _joinCodeInput.SetTextWithoutNotify(upper);

            int max = upper.Length;
            if (stringAnchor != stringFocus)
            {
                _joinCodeInput.selectionStringAnchorPosition = Mathf.Clamp(stringAnchor, 0, max);
                _joinCodeInput.selectionStringFocusPosition = Mathf.Clamp(stringFocus, 0, max);
            }
            else
            {
                _joinCodeInput.stringPosition = Mathf.Clamp(stringPos, 0, max);
            }
            _joinCodeInput.ForceLabelUpdate();
        }

        private void HandleJoinCodeSubmit(string _)
        {
            NormalizeJoinCodeInputField();
        }

        private void OnCopyJoinCodeClicked()
        {
            string code = _connection != null ? _connection.CurrentJoinCode : string.Empty;
            if (!string.IsNullOrEmpty(code))
            {
                GUIUtility.systemCopyBuffer = code;
                HandleStatusChanged($"Copied Join Code: {code}");
            }
        }

        private void RefreshJoinCodeDisplay(string code)
        {
            if (_hostedCodeDisplay != null)
            {
                _hostedCodeDisplay.text = string.IsNullOrEmpty(code) ? string.Empty : code;
            }
            if (_copyCodeBtn != null)
            {
                _copyCodeBtn.interactable = !string.IsNullOrEmpty(code);
            }
        }

        private void RefreshActionButtonsInteractable(bool busy)
        {
            bool enabled = !busy;
            if (_hostOnlineBtn != null) _hostOnlineBtn.interactable = enabled;
            if (_joinOnlineBtn != null) _joinOnlineBtn.interactable = enabled;
            if (_hostLanBtn != null) _hostLanBtn.interactable = enabled;
            if (_joinLanBtn != null) _joinLanBtn.interactable = enabled;
        }

        private void OnHostLanClicked()
        {
            HideNotice();
            RefreshPicksSummary();
            _authority?.HostLan(ParsePort());
        }

        private void OnJoinLanClicked()
        {
            HideNotice();
            RefreshPicksSummary();
            string ip = _ipInput != null ? _ipInput.text : "127.0.0.1";
            _authority?.JoinLan(ip, ParsePort());
        }

        private ushort ParsePort()
        {
            if (_portInput != null && ushort.TryParse(_portInput.text, out ushort p) && p > 0)
            {
                return p;
            }
            return NetConnection.DefaultLanPort;
        }

        // ------------------------------------------------------------------
        // Code-Only UI Construction
        // ------------------------------------------------------------------

        private void ResolveFont()
        {
            if (_setupUI != null)
            {
                TMP_Text existing = _setupUI.GetComponentInChildren<TMP_Text>(true);
                if (existing != null && existing.font != null)
                {
                    _font = existing.font;
                    return;
                }
            }

            _font = TMP_Settings.defaultFontAsset;
        }

        private void EnsureWhiteSprite()
        {
            if (_whiteSprite != null) return;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels32(new[]
            {
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255)
            });
            tex.Apply(false, true);
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }

        private void BuildUiHierarchy()
        {
            var canvasGo = new GameObject("AAOH_NetOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MobileCanvasScalerAdapter));
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.25f;

            RectTransform rootRt = canvasGo.GetComponent<RectTransform>();

            var safeGo = new GameObject("NetSafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            RectTransform safeRt = safeGo.GetComponent<RectTransform>();
            safeRt.SetParent(rootRt, false);
            Stretch(safeRt, 0f, 0f, 1f, 1f);

            // 1. Floating "MULTIPLAYER" Pill Button on Setup Screen (obsidian/gold matching SetupTopBar chrome)
            Button entryBtn = CreateButton(
                "NetMultiplayerEntryBtn",
                safeRt,
                "MULTIPLAYER",
                new Color(0.07f, 0.11f, 0.17f, 0.94f),
                18f,
                out _entryBtnGo);
            RectTransform entryRt = _entryBtnGo.GetComponent<RectTransform>();
            entryRt.anchorMin = new Vector2(1f, 1f);
            entryRt.anchorMax = new Vector2(1f, 1f);
            entryRt.pivot = new Vector2(1f, 1f);
            entryRt.anchoredPosition = new Vector2(-18f, -124f);
            entryRt.sizeDelta = new Vector2(216f, 52f);
            Outline entryOutline = _entryBtnGo.AddComponent<Outline>();
            entryOutline.effectColor = GoldAccent;
            entryOutline.effectDistance = new Vector2(1.5f, -1.5f);
            TMP_Text entryTmp = _entryBtnGo.transform.Find("NetMultiplayerEntryBtn_Text")?.GetComponent<TMP_Text>();
            if (entryTmp != null)
            {
                entryTmp.color = GoldAccent;
            }
            entryBtn.onClick.AddListener(OpenLobby);

            // 2. Centered Online + LAN Lobby Panel
            _lobbyRoot = CreatePanel("NetLobbyModalBackdrop", rootRt, DimmerBg, out RectTransform backdropRt);
            Stretch(backdropRt, 0f, 0f, 1f, 1f);

            GameObject card = CreatePanel("NetLobbyCard", backdropRt, DarkPanelBg, out RectTransform cardRt);
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(920f, 0f);
            var cardFitter = card.AddComponent<ContentSizeFitter>();
            cardFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            cardFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var cardVlg = card.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(28, 28, 22, 22);
            cardVlg.spacing = 12f;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = false;
            cardVlg.childForceExpandWidth = true;

            GameObject headerRow = CreateHorizontalRow("HeaderRow", cardRt, 48f, 12f);
            TMP_Text title = CreateText("LobbyTitle", headerRow.transform, "MULTIPLAYER (1v1 TURN-BASED)", 26f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            title.GetComponent<LayoutElement>().preferredHeight = 44f;
            Button closeBtn = CreateButton("LobbyCloseBtn", headerRow.transform, "CANCEL", SlateBtn, 18f, out GameObject closeGo);
            SetFixedSize(closeGo, 140f, 44f);
            closeBtn.onClick.AddListener(CloseLobbyAndCancel);

            _picksSummaryText = CreateText("PicksSummaryText", cardRt, "Select Guild & Path on Setup screen first.", 19f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            _picksSummaryText.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;

            // ONLINE (Relay Join Code) Section
            TMP_Text onlineHdr = CreateText("OnlineSectionLabel", cardRt, "ONLINE (RELAY JOIN CODE)", 16f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            onlineHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            GameObject onlineHostRow = CreateHorizontalRow("HostOnlineRow", cardRt, 54f, 10f);
            _hostOnlineBtn = CreateButton("HostOnlineBtn", onlineHostRow.transform, "HOST ONLINE", EmeraldBtn, 20f, out GameObject hostOnlineGo);
            hostOnlineGo.AddComponent<LayoutElement>().flexibleWidth = 1.1f;
            hostOnlineGo.GetComponent<LayoutElement>().preferredHeight = 52f;
            _hostOnlineBtn.onClick.AddListener(OnHostOnlineClicked);

            _hostedCodeDisplay = CreateInput("HostedJoinCodeDisplay", onlineHostRow.transform, "Session Code", 52f);
            _hostedCodeDisplay.readOnly = true;
            _hostedCodeDisplay.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.0f;
            _hostedCodeDisplay.gameObject.GetComponent<LayoutElement>().preferredHeight = 52f;

            _copyCodeBtn = CreateButton("CopyJoinCodeBtn", onlineHostRow.transform, "COPY", SlateBtn, 18f, out GameObject copyGo);
            SetFixedSize(copyGo, 110f, 52f);
            _copyCodeBtn.interactable = false;
            _copyCodeBtn.onClick.AddListener(OnCopyJoinCodeClicked);

            GameObject onlineJoinRow = CreateHorizontalRow("JoinOnlineRow", cardRt, 54f, 10f);
            _joinCodeInput = CreateInput("JoinCodeInput", onlineJoinRow.transform, "Enter Join Code", 52f);
            _joinCodeInput.characterLimit = 16;
            _joinCodeInput.onValidateInput += ValidateUpperCaseInputChar;
            _joinCodeInput.onValueChanged.AddListener(HandleJoinCodeValueChanged);
            _joinCodeInput.onSubmit.AddListener(HandleJoinCodeSubmit);
            _joinCodeInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.4f;
            _joinCodeInput.gameObject.GetComponent<LayoutElement>().preferredHeight = 52f;

            _joinOnlineBtn = CreateButton("JoinOnlineBtn", onlineJoinRow.transform, "JOIN ONLINE", TealBtn, 20f, out GameObject joinOnlineGo);
            SetFixedSize(joinOnlineGo, 210f, 52f);
            _joinOnlineBtn.onClick.AddListener(OnJoinOnlineClicked);

            // LAN (Direct Wi-Fi) Section
            TMP_Text lanHdr = CreateText("LanSectionLabel", cardRt, "LAN (DIRECT WI-FI)", 16f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            lanHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            GameObject hostRow = CreateHorizontalRow("HostLanRow", cardRt, 54f, 10f);
            _hostLanBtn = CreateButton("HostLanBtn", hostRow.transform, "HOST LAN", EmeraldBtn, 20f, out GameObject hostBtnGo);
            hostBtnGo.AddComponent<LayoutElement>().flexibleWidth = 1.4f;
            hostBtnGo.GetComponent<LayoutElement>().preferredHeight = 52f;
            _hostLanBtn.onClick.AddListener(OnHostLanClicked);

            _portInput = CreateInput("PortInput", hostRow.transform, "7777", 52f);
            _portInput.text = NetConnection.DefaultLanPort.ToString();
            _portInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            SetFixedSize(_portInput.gameObject, 150f, 52f);

            GameObject joinRow = CreateHorizontalRow("JoinLanRow", cardRt, 54f, 10f);
            _ipInput = CreateInput("IpInput", joinRow.transform, "127.0.0.1", 52f);
            _ipInput.text = "127.0.0.1";
            _ipInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.4f;
            _ipInput.gameObject.GetComponent<LayoutElement>().preferredHeight = 52f;

            _joinLanBtn = CreateButton("JoinLanBtn", joinRow.transform, "JOIN LAN", TealBtn, 20f, out GameObject joinBtnGo);
            SetFixedSize(joinBtnGo, 210f, 52f);
            _joinLanBtn.onClick.AddListener(OnJoinLanClicked);

            // Status footer
            _statusText = CreateText("StatusText", cardRt, "Ready for 1v1 Turn-Based", 18f, FontStyles.Normal, GoldAccent, TextAlignmentOptions.Center);
            _statusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;

            _cancelBtn = CreateButton("LobbyCancelBtn", cardRt, "DISCONNECT / BACK", AmberBtn, 19f, out GameObject cancelGo);
            cancelGo.AddComponent<LayoutElement>().preferredHeight = 48f;
            _cancelBtn.onClick.AddListener(CloseLobbyAndCancel);

            _lobbyRoot.SetActive(false);

            // 3. Waiting for Opponent Rematch Overlay (§7)
            _rematchWaitRoot = CreatePanel("NetRematchWaitingPanel", rootRt, DimmerBg, out RectTransform remBackRt);
            Stretch(remBackRt, 0f, 0f, 1f, 1f);
            GameObject remCard = CreatePanel("NetRematchCard", remBackRt, DarkPanelBg, out RectTransform remCardRt);
            remCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            remCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            remCardRt.pivot = new Vector2(0.5f, 0.5f);
            remCardRt.anchoredPosition = Vector2.zero;
            remCardRt.sizeDelta = new Vector2(720f, 0f);
            var remFitter = remCard.AddComponent<ContentSizeFitter>();
            remFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var remVlg = remCard.AddComponent<VerticalLayoutGroup>();
            remVlg.padding = new RectOffset(28, 28, 26, 26);
            remVlg.spacing = 18f;
            remVlg.childControlWidth = true;
            remVlg.childControlHeight = false;

            TMP_Text remTxt = CreateText("WaitingText", remCardRt, "Waiting for opponent...", 26f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Center);
            remTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

            Button leaveRemBtn = CreateButton("WaitingLeaveBtn", remCardRt, "LEAVE", AmberBtn, 22f, out GameObject leaveRemGo);
            leaveRemGo.AddComponent<LayoutElement>().preferredHeight = 64f;
            leaveRemBtn.onClick.AddListener(() => _authority?.LeaveMatch());

            _rematchWaitRoot.SetActive(false);

            // 4. Error / Abort Notice Overlay
            _noticeRoot = CreatePanel("NetNoticePanel", safeRt, DarkPanelBg, out RectTransform noticeRt);
            noticeRt.anchorMin = new Vector2(0.5f, 1f);
            noticeRt.anchorMax = new Vector2(0.5f, 1f);
            noticeRt.pivot = new Vector2(0.5f, 1f);
            noticeRt.anchoredPosition = new Vector2(0f, -132f);
            noticeRt.sizeDelta = new Vector2(880f, 112f);
            var noticeHlg = _noticeRoot.AddComponent<HorizontalLayoutGroup>();
            noticeHlg.padding = new RectOffset(20, 20, 12, 12);
            noticeHlg.spacing = 12f;
            noticeHlg.childControlWidth = true;
            noticeHlg.childControlHeight = true;

            _noticeText = CreateText("NoticeText", noticeRt, string.Empty, 20f, FontStyles.Bold, new Color(1f, 0.45f, 0.40f, 1f), TextAlignmentOptions.Left);
            _noticeText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button okBtn = CreateButton("NoticeOkBtn", noticeRt, "OK", SlateBtn, 18f, out GameObject okGo);
            SetFixedSize(okGo, 110f, 52f);
            okBtn.onClick.AddListener(HideNotice);
            _noticeRoot.SetActive(false);
        }

        private GameObject CreatePanel(string name, Transform parent, Color color, out RectTransform rt)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = color;
            return go;
        }

        private GameObject CreateHorizontalRow(string name, Transform parent, float height, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            return go;
        }

        private TMP_Text CreateText(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = size;
            tmp.raycastTarget = false;
            return tmp;
        }

        private Button CreateButton(string name, Transform parent, string label, Color bgColor, float fontSize, out GameObject go)
        {
            go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = bgColor;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text txt = CreateText(name + "_Text", go.transform, label, fontSize, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            Stretch(txt.rectTransform, 0.05f, 0.08f, 0.95f, 0.92f);
            return btn;
        }

        private TMP_InputField CreateInput(string name, Transform parent, string placeholderText, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = InputBg;

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            RectTransform areaRt = textArea.GetComponent<RectTransform>();
            areaRt.SetParent(go.transform, false);
            Stretch(areaRt, 0.05f, 0.1f, 0.95f, 0.9f);

            TMP_Text ph = CreateText("Placeholder", areaRt, placeholderText, 20f, FontStyles.Italic, new Color(0.62f, 0.68f, 0.78f, 0.75f), TextAlignmentOptions.Left);
            Stretch(ph.rectTransform, 0f, 0f, 1f, 1f);

            TMP_Text val = CreateText("Text", areaRt, string.Empty, 20f, FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
            Stretch(val.rectTransform, 0f, 0f, 1f, 1f);
            val.enableAutoSizing = false;

            var input = go.AddComponent<TMP_InputField>();
            input.targetGraphic = img;
            input.textViewport = areaRt;
            input.textComponent = val;
            input.placeholder = ph;
            if (_font != null) input.fontAsset = _font;
            input.pointSize = 20f;
            go.SetActive(true);
            return input;
        }

        private static void SetFixedSize(GameObject go, float w, float h)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
        }

        private static void Stretch(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static string GetLocalIPv4()
        {
            try
            {
                using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                {
                    socket.Connect("8.8.8.8", 65530);
                    if (socket.LocalEndPoint is IPEndPoint ep && !IPAddress.IsLoopback(ep.Address))
                    {
                        return ep.Address.ToString();
                    }
                }
            }
            catch
            {
                // Fall back to interface/DNS lookup when no default route exists.
            }

            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    {
                        continue;
                    }

                    UnicastIPAddressInformationCollection addrs = nic.GetIPProperties().UnicastAddresses;
                    for (int j = 0; j < addrs.Count; j++)
                    {
                        IPAddress addr = addrs[j].Address;
                        if (addr.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(addr))
                        {
                            return addr.ToString();
                        }
                    }
                }
            }
            catch
            {
                // Ignore interface enumeration failures on restricted platforms.
            }

            try
            {
                IPAddress[] addrs = Dns.GetHostEntry(Dns.GetHostName()).AddressList;
                for (int i = 0; i < addrs.Length; i++)
                {
                    if (addrs[i].AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(addrs[i]))
                    {
                        return addrs[i].ToString();
                    }
                }
            }
            catch
            {
                // Ignore DNS failures in sandboxed/offline environments.
            }
            return "127.0.0.1";
        }
    }
}
