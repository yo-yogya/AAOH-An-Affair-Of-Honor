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
    /// - Dark-fantasy themed Online + LAN Host/Join modal with SafeArea & mobile scroll support
    /// - Waiting-for-rematch overlay with Leave button
    /// - Error / Disconnect / Out-of-sync notice banner
    /// Zero scene or prefab edits required; loads shared runtime chrome from Resources/AAOH/UI/AAOHThemeChrome.
    /// </summary>
    public sealed class NetLobbyOverlay : MonoBehaviour
    {
        private static readonly Color DimmerBg = new Color(0.02f, 0.04f, 0.07f, 0.72f);
        private static readonly Color InputBg = new Color(9f / 255f, 14f / 255f, 22f / 255f, 0.98f);
        private static readonly Color GoldHeader = new Color(0.95f, 0.85f, 0.54f, 1f);
        private static readonly Color GoldAccent = new Color(0.84f, 0.68f, 0.34f, 1f);
        private static readonly Color GoldRuleColor = new Color(0.84f, 0.68f, 0.34f, 0.45f);
        private static readonly Color MutedSlate = new Color(0.76f, 0.82f, 0.90f, 1f);

        private BattleSessionController _session;
        private PreBattleSetupUI _setupUI;
        private NetConnection _connection;
        private NetMatchAuthority _authority;

        private Canvas _canvas;
        private RectTransform _safeRt;
        private TMP_FontAsset _font;
        private AAOHThemeChromeSO _themeChrome;

        private Sprite _whiteSprite;
        private Sprite _modalCardSprite;
        private Sprite _crestSprite;
        private Sprite _diamondBtnSprite;
        private Sprite _topBadgeSprite;
        private Sprite _insetInputSprite;
        private Sprite _hostBtnSprite;
        private Sprite _joinBtnSprite;
        private Sprite _slateBtnSprite;
        private Sprite _backBtnSprite;
        private Sprite _crownIconSprite;
        private Sprite _swordsIconSprite;
        private Sprite _signalIconSprite;

        private bool _ownsModalCardSprite;
        private bool _ownsHostBtnSprite;
        private bool _ownsJoinBtnSprite;
        private bool _ownsSlateBtnSprite;
        private bool _ownsBackBtnSprite;
        private bool _ownsTopBadgeSprite;
        private bool _ownsSignalIconSprite;

        private GameObject _entryBtnGo;
        private RectTransform _entryBtnRt;
        private GameObject _lobbyRoot;
        private RectTransform _lobbySafeWrapperRt;
        private RectTransform _lobbyCardRt;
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
        private RectTransform _rematchCardRt;
        private GameObject _noticeRoot;
        private RectTransform _noticeRt;
        private TMP_Text _noticeText;

        private bool _lobbyOpen;
        private Vector2 _lastSafeSize = new Vector2(-1f, -1f);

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
            EnsureThemeSprites();
            BuildUiHierarchy();
            ApplyResponsiveLayout(force: true);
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

            ReleaseOwnedSprite(ref _whiteSprite);
            ReleaseOwnedSprite(ref _insetInputSprite);
            if (_ownsModalCardSprite) ReleaseOwnedSprite(ref _modalCardSprite);
            if (_ownsHostBtnSprite) ReleaseOwnedSprite(ref _hostBtnSprite);
            if (_ownsJoinBtnSprite) ReleaseOwnedSprite(ref _joinBtnSprite);
            if (_ownsSlateBtnSprite) ReleaseOwnedSprite(ref _slateBtnSprite);
            if (_ownsBackBtnSprite) ReleaseOwnedSprite(ref _backBtnSprite);
            if (_ownsTopBadgeSprite) ReleaseOwnedSprite(ref _topBadgeSprite);
            if (_ownsSignalIconSprite) ReleaseOwnedSprite(ref _signalIconSprite);

            _themeChrome = null;
            _crestSprite = null;
            _diamondBtnSprite = null;
            _crownIconSprite = null;
            _swordsIconSprite = null;
            _modalCardSprite = null;
            _hostBtnSprite = null;
            _joinBtnSprite = null;
            _slateBtnSprite = null;
            _backBtnSprite = null;
            _topBadgeSprite = null;
            _signalIconSprite = null;
        }

        private static void ReleaseOwnedSprite(ref Sprite sprite)
        {
            if (sprite != null)
            {
                if (sprite.texture != null) Destroy(sprite.texture);
                Destroy(sprite);
                sprite = null;
            }
        }

        private void Start()
        {
            ApplyResponsiveLayout(force: true);
            if (AAOHSceneLaunchArgs.ConsumeOpenMultiplayerLobby())
            {
                OpenLobby();
            }
        }

        private void Update()
        {
            ApplyResponsiveLayout(force: false);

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
            ApplyResponsiveLayout(force: true);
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
                if (show)
                {
                    ApplyResponsiveLayout(force: true);
                }
            }
        }

        public void ShowNotice(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (_noticeRoot != null) _noticeRoot.SetActive(true);
            if (_noticeText != null) _noticeText.text = message;
            ApplyResponsiveLayout(force: true);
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
        // Code-Only UI Construction (Shared AAOH Dark-Fantasy Chrome)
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

        private void EnsureThemeSprites()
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

            _themeChrome = Resources.Load<AAOHThemeChromeSO>(AAOHThemeChromeSO.ResourcesLoadPath);

            _insetInputSprite = CreateSlicedBevelSprite(
                fillTop: new Color32(10, 15, 24, 250),
                fillBottom: new Color32(7, 11, 18, 252),
                rimColor: new Color32(114, 82, 28, 210),
                innerGlow: new Color32(200, 155, 60, 42),
                chamfer: 6,
                hatched: false);

            if (_themeChrome != null && _themeChrome.obsidianPanelFrame != null)
            {
                _modalCardSprite = _themeChrome.obsidianPanelFrame;
                _ownsModalCardSprite = false;
            }
            else
            {
                _modalCardSprite = CreateChamferedModalSprite();
                _ownsModalCardSprite = true;
            }

            _crestSprite = _themeChrome != null ? _themeChrome.starCrestMedallion : null;
            _diamondBtnSprite = _themeChrome != null ? _themeChrome.diamondButtonFrame : null;
            _crownIconSprite = _themeChrome != null ? _themeChrome.crownDualIcon : null;
            _swordsIconSprite = _themeChrome != null ? _themeChrome.swordsIcon : null;

            if (_themeChrome != null && _themeChrome.btnRoyalPrimary != null)
            {
                _hostBtnSprite = _themeChrome.btnRoyalPrimary;
                _ownsHostBtnSprite = false;
            }
            else
            {
                _hostBtnSprite = CreateSlicedBevelSprite(
                    new Color32(28, 92, 82, 255), new Color32(15, 56, 52, 255),
                    new Color32(200, 155, 60, 255), new Color32(118, 224, 192, 75), 6, false);
                _ownsHostBtnSprite = true;
            }

            if (_themeChrome != null && _themeChrome.btnRoyalSecondary != null)
            {
                _joinBtnSprite = _themeChrome.btnRoyalSecondary;
                _ownsJoinBtnSprite = false;
            }
            else
            {
                _joinBtnSprite = CreateSlicedBevelSprite(
                    new Color32(98, 52, 22, 255), new Color32(64, 31, 13, 255),
                    new Color32(200, 155, 60, 255), new Color32(240, 184, 96, 80), 6, false);
                _ownsJoinBtnSprite = true;
            }

            if (_themeChrome != null && _themeChrome.btnRoyalSlate != null)
            {
                _slateBtnSprite = _themeChrome.btnRoyalSlate;
                _ownsSlateBtnSprite = false;
            }
            else
            {
                _slateBtnSprite = CreateSlicedBevelSprite(
                    new Color32(26, 37, 54, 255), new Color32(15, 22, 34, 255),
                    new Color32(198, 164, 92, 240), new Color32(56, 189, 248, 40), 6, false);
                _ownsSlateBtnSprite = true;
            }

            if (_themeChrome != null && _themeChrome.btnOrangeChamfer != null)
            {
                _backBtnSprite = _themeChrome.btnOrangeChamfer;
                _ownsBackBtnSprite = false;
            }
            else
            {
                _backBtnSprite = CreateSlicedBevelSprite(
                    new Color32(158, 88, 30, 255), new Color32(96, 48, 14, 255),
                    new Color32(236, 168, 72, 255), new Color32(255, 194, 96, 85), 6, true);
                _ownsBackBtnSprite = true;
            }

            if (_themeChrome != null && _themeChrome.topBadgeBacking != null)
            {
                _topBadgeSprite = _themeChrome.topBadgeBacking;
                _ownsTopBadgeSprite = false;
            }
            else
            {
                _topBadgeSprite = CreateSlicedBevelSprite(
                    new Color32(18, 26, 38, 245), new Color32(12, 18, 28, 245),
                    new Color32(58, 78, 98, 230), new Color32(56, 189, 248, 24), 10, false);
                _ownsTopBadgeSprite = true;
            }

            Sprite fetchedSignal = _themeChrome != null && _themeChrome.signalIcon != null
                ? _themeChrome.signalIcon
                : Resources.Load<Sprite>("AAOH/UI/icon-signal");
            if (fetchedSignal != null)
            {
                _signalIconSprite = fetchedSignal;
                _ownsSignalIconSprite = false;
            }
            else
            {
                _signalIconSprite = CreateSignalIconSprite();
                _ownsSignalIconSprite = true;
            }
        }

        private static Sprite CreateChamferedModalSprite()
        {
            const int size = 64;
            const int border = 18;
            const int chamfer = 9;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 topBg = new Color32(20, 30, 44, 245);
            Color32 botBg = new Color32(10, 15, 22, 248);
            Color32 gold = new Color32(200, 155, 60, 255);
            Color32 goldHi = new Color32(230, 213, 184, 255);
            Color32 groove = new Color32(7, 10, 16, 252);

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float vt = 1f - (float)y / (size - 1);
                Color32 baseCol = Color32.Lerp(topBg, botBg, vt);
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int cornerSum = dx + dy;
                    if (cornerSum < chamfer)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    bool isOuter = dx == 0 || dy == 0 || cornerSum == chamfer;
                    bool isGold = dx <= 2 || dy <= 2 || cornerSum <= chamfer + 2;
                    pixels[y * size + x] = isOuter ? groove : (isGold ? Color32.Lerp(gold, goldHi, vt * 0.5f) : baseCol);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite CreateSlicedBevelSprite(Color32 fillTop, Color32 fillBottom, Color32 rimColor, Color32 innerGlow, int chamfer, bool hatched)
        {
            const int size = 64;
            const int border = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float vt = 1f - (float)y / (size - 1);
                Color32 baseCol = Color32.Lerp(fillTop, fillBottom, vt);
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int cornerSum = dx + dy;
                    if (cornerSum < chamfer)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    bool isOuter = dx <= 1 || dy <= 1 || cornerSum <= chamfer + 1;
                    bool isInner = !isOuter && (dx == 2 || dy == 2 || cornerSum == chamfer + 2);
                    Color32 col = baseCol;

                    if (isOuter)
                    {
                        col = rimColor;
                    }
                    else if (isInner)
                    {
                        float g = innerGlow.a / 255f;
                        col = Color32.Lerp(baseCol, new Color32(innerGlow.r, innerGlow.g, innerGlow.b, 255), g);
                    }
                    else if (hatched && dx < 14)
                    {
                        int stripe = ((x < size / 2 ? x + y : (size - 1 - x) + y) / 4) % 2;
                        if (stripe == 0)
                        {
                            col = Color32.Lerp(baseCol, new Color32(255, 210, 120, 255), 0.14f);
                        }
                    }

                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite CreateSignalIconSprite()
        {
            const int size = 48;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float cx = 23.5f;
            float cy = 26f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float absX = Mathf.Abs(dx);
                    bool draw = false;

                    if (dist <= 3.2f) draw = true;
                    if (y >= 11 && y <= 24 && absX <= 1.4f + (24 - y) * 0.12f) draw = true;

                    if (absX >= 3.0f && dy > -6.5f)
                    {
                        if (Mathf.Abs(dist - 8.2f) <= 1.25f || Mathf.Abs(dist - 13.8f) <= 1.25f)
                        {
                            draw = true;
                        }
                    }

                    pixels[y * size + x] = draw ? new Color32(150, 255, 224, 255) : new Color32(0, 0, 0, 0);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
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
            _safeRt = safeGo.GetComponent<RectTransform>();
            _safeRt.SetParent(rootRt, false);
            Stretch(_safeRt, 0f, 0f, 1f, 1f);

            // 1. Floating "MULTIPLAYER" Pill Button on Setup Screen
            Button entryBtn = CreateStyledButton(
                "NetMultiplayerEntryBtn",
                _safeRt,
                "MULTIPLAYER",
                _slateBtnSprite,
                Color.white,
                17f,
                GoldHeader,
                out _entryBtnGo);
            _entryBtnRt = _entryBtnGo.GetComponent<RectTransform>();
            _entryBtnRt.anchorMin = new Vector2(1f, 1f);
            _entryBtnRt.anchorMax = new Vector2(1f, 1f);
            _entryBtnRt.pivot = new Vector2(1f, 1f);
            _entryBtnRt.anchoredPosition = new Vector2(-18f, -118f);
            _entryBtnRt.sizeDelta = new Vector2(214f, 52f);
            entryBtn.onClick.AddListener(OpenLobby);

            // 2. Centered Online + LAN Lobby Panel (Backdrop spans full screen; SafeArea wrapper prevents notch clipping)
            _lobbyRoot = CreatePanel("NetLobbyModalBackdrop", rootRt, DimmerBg, out RectTransform backdropRt);
            Stretch(backdropRt, 0f, 0f, 1f, 1f);

            var lobbySafeGo = new GameObject("NetLobbySafeWrapper", typeof(RectTransform), typeof(SafeAreaFitter));
            _lobbySafeWrapperRt = lobbySafeGo.GetComponent<RectTransform>();
            _lobbySafeWrapperRt.SetParent(backdropRt, false);
            Stretch(_lobbySafeWrapperRt, 0f, 0f, 1f, 1f);

            GameObject card = CreateStyledPanel("NetLobbyCard", _lobbySafeWrapperRt, _modalCardSprite, Color.white, out _lobbyCardRt);
            _lobbyCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            _lobbyCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            _lobbyCardRt.pivot = new Vector2(0.5f, 0.5f);
            _lobbyCardRt.anchoredPosition = Vector2.zero;
            _lobbyCardRt.sizeDelta = new Vector2(920f, 640f);
            Shadow cardShadow = card.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            cardShadow.effectDistance = new Vector2(0f, -10f);

            // Top Star Crest Medallion (matches BattleSettingsModal / SetupSettingsModal)
            if (_crestSprite != null)
            {
                GameObject crest = CreateStyledPanel("LobbyCrest", _lobbyCardRt, _crestSprite, Color.white, out RectTransform cRt);
                cRt.anchorMin = new Vector2(0.5f, 1f);
                cRt.anchorMax = new Vector2(0.5f, 1f);
                cRt.pivot = new Vector2(0.5f, 0.5f);
                cRt.anchoredPosition = new Vector2(0f, -2f);
                cRt.sizeDelta = new Vector2(98f, 62f);
                crest.GetComponent<Image>().raycastTarget = false;
            }

            // Header Strip + Crown Icon + Diamond X Close Button + Gold Hairline Rule
            var headerGo = new GameObject("HeaderRow", typeof(RectTransform));
            RectTransform hdrRt = headerGo.GetComponent<RectTransform>();
            hdrRt.SetParent(_lobbyCardRt, false);
            hdrRt.anchorMin = new Vector2(0f, 1f);
            hdrRt.anchorMax = new Vector2(1f, 1f);
            hdrRt.pivot = new Vector2(0.5f, 1f);
            hdrRt.offsetMin = new Vector2(26f, -72f);
            hdrRt.offsetMax = new Vector2(-26f, -14f);

            float titleLeftOffset = 0f;
            if (_crownIconSprite != null)
            {
                GameObject iconGo = CreateStyledPanel("LobbyHeaderIcon", hdrRt, _crownIconSprite, Color.white, out RectTransform iconRt);
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = Vector2.zero;
                iconRt.sizeDelta = new Vector2(28f, 28f);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                titleLeftOffset = 38f;
            }

            TMP_Text title = CreateText("LobbyTitle", hdrRt, "MULTIPLAYER (1v1 TURN-BASED)", 24f, FontStyles.Bold, GoldHeader, TextAlignmentOptions.Left);
            title.characterSpacing = 1.4f;
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = new Vector2(0.86f, 1f);
            title.rectTransform.offsetMin = new Vector2(titleLeftOffset, 0f);
            title.rectTransform.offsetMax = Vector2.zero;
            title.fontSizeMin = 15f;
            title.fontSizeMax = 25f;

            Sprite closeSprite = _diamondBtnSprite != null ? _diamondBtnSprite : _slateBtnSprite;
            Button closeBtn = CreateStyledButton("LobbyCloseBtn", hdrRt, "X", closeSprite, Color.white, 20f, MutedSlate, out GameObject closeGo);
            RectTransform closeRt = closeGo.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 0.5f);
            closeRt.anchorMax = new Vector2(1f, 0.5f);
            closeRt.pivot = new Vector2(1f, 0.5f);
            closeRt.anchoredPosition = Vector2.zero;
            closeRt.sizeDelta = new Vector2(46f, 46f);
            closeBtn.onClick.AddListener(CloseLobbyAndCancel);

            GameObject ruleGo = CreatePanel("LobbyHeaderGoldRule", _lobbyCardRt, GoldRuleColor, out RectTransform ruleRt);
            ruleRt.anchorMin = new Vector2(0f, 1f);
            ruleRt.anchorMax = new Vector2(1f, 1f);
            ruleRt.pivot = new Vector2(0.5f, 1f);
            ruleRt.offsetMin = new Vector2(26f, -76f);
            ruleRt.offsetMax = new Vector2(-26f, -74f);
            ruleGo.GetComponent<Image>().raycastTarget = false;

            // Vertical Scrollable Body (fits cleanly without scroll on standard screens, scrolls on tiny/keyboard layouts)
            var scrollGo = new GameObject("LobbyModalScroll", typeof(RectTransform), typeof(ScrollRect));
            RectTransform sRt = scrollGo.GetComponent<RectTransform>();
            sRt.SetParent(_lobbyCardRt, false);
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(24f, 84f);
            sRt.offsetMax = new Vector2(-24f, -80f);

            var vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            RectTransform vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.SetParent(sRt, false);
            Stretch(vpRt, 0f, 0f, 1f, 1f);
            vpGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.004f);
            vpGo.GetComponent<RectMask2D>().padding = new Vector4(0f, 2f, 0f, 2f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            RectTransform ctRt = contentGo.GetComponent<RectTransform>();
            ctRt.SetParent(vpRt, false);
            ctRt.anchorMin = new Vector2(0f, 1f);
            ctRt.anchorMax = new Vector2(1f, 1f);
            ctRt.pivot = new Vector2(0.5f, 1f);
            ctRt.anchoredPosition = Vector2.zero;
            ctRt.sizeDelta = Vector2.zero;

            var ctVlg = contentGo.GetComponent<VerticalLayoutGroup>();
            ctVlg.padding = new RectOffset(4, 4, 2, 4);
            ctVlg.spacing = 7f;
            ctVlg.childControlWidth = true;
            ctVlg.childControlHeight = true;
            ctVlg.childForceExpandWidth = true;
            ctVlg.childForceExpandHeight = false;

            var ctFitter = contentGo.GetComponent<ContentSizeFitter>();
            ctFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            ctFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 42f;
            scroll.viewport = vpRt;
            scroll.content = ctRt;

            // Selected Loadout Summary Card
            GameObject picksCard = CreateStyledPanel("PicksSummaryCard", ctRt, _slateBtnSprite, Color.white, out RectTransform picksCardRt);
            picksCard.AddComponent<LayoutElement>().preferredHeight = 64f;
            var picksVlg = picksCard.AddComponent<VerticalLayoutGroup>();
            picksVlg.padding = new RectOffset(18, 18, 9, 9);
            picksVlg.childControlWidth = true;
            picksVlg.childControlHeight = true;
            picksVlg.childAlignment = TextAnchor.MiddleCenter;

            _picksSummaryText = CreateText("PicksSummaryText", picksCardRt, "Select Guild & Path on Setup screen first.", 15f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            _picksSummaryText.fontSizeMin = 11f;
            _picksSummaryText.fontSizeMax = 15.5f;

            // ONLINE (Relay Join Code) Section
            TMP_Text onlineHdr = CreateText("OnlineSectionLabel", ctRt, "ONLINE (RELAY JOIN CODE)", 14f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            onlineHdr.characterSpacing = 1.6f;
            onlineHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            GameObject onlineHostRow = CreateHorizontalRow("HostOnlineRow", ctRt, 50f, 10f);
            _hostOnlineBtn = CreateStyledButton("HostOnlineBtn", onlineHostRow.transform, "HOST ONLINE", _hostBtnSprite, Color.white, 18f, Color.white, out GameObject hostOnlineGo);
            var hostOnlineLe = hostOnlineGo.AddComponent<LayoutElement>();
            hostOnlineLe.minWidth = 140f;
            hostOnlineLe.flexibleWidth = 1.15f;
            hostOnlineLe.preferredHeight = 50f;
            AttachLeftButtonIcon(_hostOnlineBtn, _signalIconSprite);
            _hostOnlineBtn.onClick.AddListener(OnHostOnlineClicked);

            _hostedCodeDisplay = CreateSessionCodeBox("HostedJoinCodeDisplay", onlineHostRow.transform, "Session Code", 50f);
            _hostedCodeDisplay.readOnly = true;
            var codeLe = _hostedCodeDisplay.gameObject.AddComponent<LayoutElement>();
            codeLe.minWidth = 110f;
            codeLe.flexibleWidth = 1.0f;
            codeLe.preferredHeight = 50f;

            _copyCodeBtn = CreateStyledButton("CopyJoinCodeBtn", onlineHostRow.transform, "COPY", _slateBtnSprite, Color.white, 17f, GoldHeader, out GameObject copyGo);
            SetFixedSize(copyGo, 104f, 50f);
            _copyCodeBtn.interactable = false;
            _copyCodeBtn.onClick.AddListener(OnCopyJoinCodeClicked);

            GameObject onlineJoinRow = CreateHorizontalRow("JoinOnlineRow", ctRt, 50f, 10f);
            _joinCodeInput = CreateInput("JoinCodeInput", onlineJoinRow.transform, "Enter Join Code", 50f);
            _joinCodeInput.characterLimit = 16;
            _joinCodeInput.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            _joinCodeInput.onValidateInput += ValidateUpperCaseInputChar;
            _joinCodeInput.onValueChanged.AddListener(HandleJoinCodeValueChanged);
            _joinCodeInput.onSubmit.AddListener(HandleJoinCodeSubmit);
            var joinCodeLe = _joinCodeInput.gameObject.AddComponent<LayoutElement>();
            joinCodeLe.minWidth = 160f;
            joinCodeLe.flexibleWidth = 1.4f;
            joinCodeLe.preferredHeight = 50f;

            _joinOnlineBtn = CreateStyledButton("JoinOnlineBtn", onlineJoinRow.transform, "JOIN ONLINE", _joinBtnSprite, Color.white, 18f, Color.white, out GameObject joinOnlineGo);
            SetFixedSize(joinOnlineGo, 210f, 50f);
            _joinOnlineBtn.onClick.AddListener(OnJoinOnlineClicked);

            // LAN (Direct Wi-Fi) Section
            TMP_Text lanHdr = CreateText("LanSectionLabel", ctRt, "LAN (DIRECT WI-FI)", 14f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            lanHdr.characterSpacing = 1.6f;
            lanHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            GameObject hostRow = CreateHorizontalRow("HostLanRow", ctRt, 50f, 10f);
            _hostLanBtn = CreateStyledButton("HostLanBtn", hostRow.transform, "HOST LAN", _hostBtnSprite, Color.white, 18f, Color.white, out GameObject hostBtnGo);
            var hostLanLe = hostBtnGo.AddComponent<LayoutElement>();
            hostLanLe.minWidth = 160f;
            hostLanLe.flexibleWidth = 1.4f;
            hostLanLe.preferredHeight = 50f;
            _hostLanBtn.onClick.AddListener(OnHostLanClicked);

            _portInput = CreateInput("PortInput", hostRow.transform, "7777", 50f);
            _portInput.text = NetConnection.DefaultLanPort.ToString();
            _portInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            _portInput.keyboardType = TouchScreenKeyboardType.NumberPad;
            SetFixedSize(_portInput.gameObject, 146f, 50f);

            GameObject joinRow = CreateHorizontalRow("JoinLanRow", ctRt, 50f, 10f);
            _ipInput = CreateInput("IpInput", joinRow.transform, "127.0.0.1", 50f);
            _ipInput.text = "127.0.0.1";
            _ipInput.keyboardType = TouchScreenKeyboardType.NumbersAndPunctuation;
            var ipLe = _ipInput.gameObject.AddComponent<LayoutElement>();
            ipLe.minWidth = 160f;
            ipLe.flexibleWidth = 1.4f;
            ipLe.preferredHeight = 50f;

            _joinLanBtn = CreateStyledButton("JoinLanBtn", joinRow.transform, "JOIN LAN", _joinBtnSprite, Color.white, 18f, Color.white, out GameObject joinBtnGo);
            SetFixedSize(joinBtnGo, 210f, 50f);
            _joinLanBtn.onClick.AddListener(OnJoinLanClicked);

            // Status Pill Row
            GameObject pillRow = CreateHorizontalRow("StatusPillRow", ctRt, 34f, 0f);
            var pillRowHlg = pillRow.GetComponent<HorizontalLayoutGroup>();
            pillRowHlg.childAlignment = TextAnchor.MiddleCenter;
            pillRowHlg.childControlWidth = true;
            pillRowHlg.childControlHeight = true;
            pillRowHlg.childForceExpandWidth = false;
            pillRowHlg.childForceExpandHeight = false;

            GameObject leftSpacer = new GameObject("LeftSpacer", typeof(RectTransform), typeof(LayoutElement));
            leftSpacer.transform.SetParent(pillRow.transform, false);
            leftSpacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject pill = CreateStyledPanel("StatusPill", pillRow.transform, _topBadgeSprite, Color.white, out RectTransform pillRt);
            pillRt.sizeDelta = new Vector2(136f, 34f);
            var pillLe = pill.AddComponent<LayoutElement>();
            pillLe.minWidth = 120f;
            pillLe.minHeight = 34f;
            pillLe.preferredHeight = 34f;
            pillLe.flexibleHeight = 0f;
            var pillCsf = pill.AddComponent<ContentSizeFitter>();
            pillCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            pillCsf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var pillHlg = pill.AddComponent<HorizontalLayoutGroup>();
            pillHlg.padding = new RectOffset(22, 22, 4, 4);
            pillHlg.childAlignment = TextAnchor.MiddleCenter;
            pillHlg.childControlWidth = true;
            pillHlg.childControlHeight = true;
            _statusText = CreateText("StatusText", pillRt, "Offline", 15f, FontStyles.Bold, MutedSlate, TextAlignmentOptions.Center);
            _statusText.enableAutoSizing = true;
            _statusText.fontSizeMin = 12f;
            _statusText.fontSizeMax = 15f;
            _statusText.textWrappingMode = TextWrappingModes.NoWrap;

            GameObject rightSpacer = new GameObject("RightSpacer", typeof(RectTransform), typeof(LayoutElement));
            rightSpacer.transform.SetParent(pillRow.transform, false);
            rightSpacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // Sticky Footer: DISCONNECT / BACK
            var footerGo = new GameObject("LobbyModalFooter", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            RectTransform footerRt = footerGo.GetComponent<RectTransform>();
            footerRt.SetParent(_lobbyCardRt, false);
            footerRt.anchorMin = new Vector2(0f, 0f);
            footerRt.anchorMax = new Vector2(1f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0f);
            footerRt.offsetMin = new Vector2(26f, 16f);
            footerRt.offsetMax = new Vector2(-26f, 76f);
            var footerHlg = footerGo.GetComponent<HorizontalLayoutGroup>();
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = true;

            _cancelBtn = CreateStyledButton("LobbyCancelBtn", footerGo.transform, "DISCONNECT / BACK", _backBtnSprite, Color.white, 18f, Color.white, out GameObject cancelGo);
            cancelGo.AddComponent<LayoutElement>().preferredHeight = 56f;
            _cancelBtn.onClick.AddListener(CloseLobbyAndCancel);

            _lobbyRoot.SetActive(false);

            // 3. Waiting for Opponent Rematch Overlay (same obsidian/gold theme inside SafeArea)
            _rematchWaitRoot = CreatePanel("NetRematchWaitingPanel", rootRt, DimmerBg, out RectTransform remBackRt);
            Stretch(remBackRt, 0f, 0f, 1f, 1f);
            var remSafeGo = new GameObject("NetRematchSafeWrapper", typeof(RectTransform), typeof(SafeAreaFitter));
            RectTransform remSafeRt = remSafeGo.GetComponent<RectTransform>();
            remSafeRt.SetParent(remBackRt, false);
            Stretch(remSafeRt, 0f, 0f, 1f, 1f);

            GameObject remCard = CreateStyledPanel("NetRematchCard", remSafeRt, _modalCardSprite, Color.white, out _rematchCardRt);
            _rematchCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            _rematchCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            _rematchCardRt.pivot = new Vector2(0.5f, 0.5f);
            _rematchCardRt.anchoredPosition = Vector2.zero;
            _rematchCardRt.sizeDelta = new Vector2(580f, 290f);

            if (_crestSprite != null)
            {
                GameObject remCrest = CreateStyledPanel("RematchCrest", _rematchCardRt, _crestSprite, Color.white, out RectTransform rcRt);
                rcRt.anchorMin = new Vector2(0.5f, 1f);
                rcRt.anchorMax = new Vector2(0.5f, 1f);
                rcRt.pivot = new Vector2(0.5f, 0.5f);
                rcRt.anchoredPosition = new Vector2(0f, -2f);
                rcRt.sizeDelta = new Vector2(96f, 60f);
                remCrest.GetComponent<Image>().raycastTarget = false;
            }

            var remHdrGo = new GameObject("RematchHeader", typeof(RectTransform));
            RectTransform remHdrRt = remHdrGo.GetComponent<RectTransform>();
            remHdrRt.SetParent(_rematchCardRt, false);
            remHdrRt.anchorMin = new Vector2(0f, 1f);
            remHdrRt.anchorMax = new Vector2(1f, 1f);
            remHdrRt.pivot = new Vector2(0.5f, 1f);
            remHdrRt.offsetMin = new Vector2(26f, -68f);
            remHdrRt.offsetMax = new Vector2(-26f, -14f);

            float remTitleLeft = 0f;
            if (_swordsIconSprite != null)
            {
                GameObject remIcon = CreateStyledPanel("RematchHeaderIcon", remHdrRt, _swordsIconSprite, Color.white, out RectTransform riRt);
                riRt.anchorMin = new Vector2(0f, 0.5f);
                riRt.anchorMax = new Vector2(0f, 0.5f);
                riRt.pivot = new Vector2(0f, 0.5f);
                riRt.anchoredPosition = Vector2.zero;
                riRt.sizeDelta = new Vector2(26f, 26f);
                var riImg = remIcon.GetComponent<Image>();
                riImg.preserveAspect = true;
                riImg.raycastTarget = false;
                remTitleLeft = 36f;
            }

            TMP_Text remTitle = CreateText("RematchModalTitle", remHdrRt, "REMATCH", 22f, FontStyles.Bold, GoldHeader, TextAlignmentOptions.Left);
            remTitle.rectTransform.anchorMin = Vector2.zero;
            remTitle.rectTransform.anchorMax = Vector2.one;
            remTitle.rectTransform.offsetMin = new Vector2(remTitleLeft, 0f);
            remTitle.rectTransform.offsetMax = Vector2.zero;

            GameObject remRuleGo = CreatePanel("RematchHeaderGoldRule", _rematchCardRt, GoldRuleColor, out RectTransform remRuleRt);
            remRuleRt.anchorMin = new Vector2(0f, 1f);
            remRuleRt.anchorMax = new Vector2(1f, 1f);
            remRuleRt.pivot = new Vector2(0.5f, 1f);
            remRuleRt.offsetMin = new Vector2(26f, -72f);
            remRuleRt.offsetMax = new Vector2(-26f, -70f);
            remRuleGo.GetComponent<Image>().raycastTarget = false;

            TMP_Text remTxt = CreateText("WaitingText", _rematchCardRt, "Waiting for opponent...", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            remTxt.rectTransform.anchorMin = Vector2.zero;
            remTxt.rectTransform.anchorMax = Vector2.one;
            remTxt.rectTransform.offsetMin = new Vector2(26f, 96f);
            remTxt.rectTransform.offsetMax = new Vector2(-26f, -82f);

            Button leaveRemBtn = CreateStyledButton("WaitingLeaveBtn", _rematchCardRt, "LEAVE", _backBtnSprite, Color.white, 19f, Color.white, out GameObject leaveRemGo);
            RectTransform leaveRemRt = leaveRemGo.GetComponent<RectTransform>();
            leaveRemRt.anchorMin = new Vector2(0f, 0f);
            leaveRemRt.anchorMax = new Vector2(1f, 0f);
            leaveRemRt.pivot = new Vector2(0.5f, 0f);
            leaveRemRt.offsetMin = new Vector2(28f, 22f);
            leaveRemRt.offsetMax = new Vector2(-28f, 82f);
            leaveRemBtn.onClick.AddListener(() => _authority?.LeaveMatch());

            _rematchWaitRoot.SetActive(false);

            // 4. Error / Abort Notice Banner (inside SafeArea)
            _noticeRoot = CreateStyledPanel("NetNoticePanel", _safeRt, _modalCardSprite, Color.white, out _noticeRt);
            _noticeRt.anchorMin = new Vector2(0.5f, 1f);
            _noticeRt.anchorMax = new Vector2(0.5f, 1f);
            _noticeRt.pivot = new Vector2(0.5f, 1f);
            _noticeRt.anchoredPosition = new Vector2(0f, -124f);
            _noticeRt.sizeDelta = new Vector2(840f, 108f);
            var noticeHlg = _noticeRoot.AddComponent<HorizontalLayoutGroup>();
            noticeHlg.padding = new RectOffset(22, 22, 14, 14);
            noticeHlg.spacing = 12f;
            noticeHlg.childAlignment = TextAnchor.MiddleCenter;
            noticeHlg.childControlWidth = true;
            noticeHlg.childControlHeight = true;

            _noticeText = CreateText("NoticeText", _noticeRt, string.Empty, 19f, FontStyles.Bold, new Color(1f, 0.52f, 0.44f, 1f), TextAlignmentOptions.Left);
            _noticeText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button okBtn = CreateStyledButton("NoticeOkBtn", _noticeRt, "OK", _slateBtnSprite, Color.white, 17f, GoldHeader, out GameObject okGo);
            SetFixedSize(okGo, 108f, 52f);
            okBtn.onClick.AddListener(HideNotice);
            _noticeRoot.SetActive(false);
        }

        private void ApplyResponsiveLayout(bool force)
        {
            if (_safeRt == null) return;

            Vector2 safeSize = _safeRt.rect.size;
            if (safeSize.x <= 1f || safeSize.y <= 1f)
            {
                safeSize = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            }

            if (!force &&
                Mathf.Approximately(safeSize.x, _lastSafeSize.x) &&
                Mathf.Approximately(safeSize.y, _lastSafeSize.y))
            {
                return;
            }
            _lastSafeSize = safeSize;

            float safeW = safeSize.x;
            float safeH = safeSize.y;
            bool isLandscape = safeW >= safeH;

            if (_entryBtnRt != null)
            {
                _entryBtnRt.anchoredPosition = isLandscape ? new Vector2(-18f, -118f) : new Vector2(-18f, -142f);
                _entryBtnRt.sizeDelta = new Vector2(isLandscape ? 214f : 204f, 52f);
            }

            if (_lobbyCardRt != null)
            {
                float cardW = isLandscape
                    ? Mathf.Clamp(safeW * 0.78f, 560f, 920f)
                    : Mathf.Clamp(safeW - 44f, 320f, 920f);
                float cardH = isLandscape
                    ? Mathf.Clamp(safeH - 60f, 380f, 646f)
                    : Mathf.Clamp(safeH - 110f, 440f, 660f);
                _lobbyCardRt.sizeDelta = new Vector2(cardW, cardH);

                // Keep horizontal action rows comfortably proportioned on narrow portrait phones
                float actionBtnW = cardW < 760f ? 176f : 210f;
                float copyW = cardW < 760f ? 92f : 108f;
                float portW = cardW < 760f ? 122f : 146f;
                SetPreferredWidth(_joinOnlineBtn != null ? _joinOnlineBtn.gameObject : null, actionBtnW);
                SetPreferredWidth(_joinLanBtn != null ? _joinLanBtn.gameObject : null, actionBtnW);
                SetPreferredWidth(_copyCodeBtn != null ? _copyCodeBtn.gameObject : null, copyW);
                SetPreferredWidth(_portInput != null ? _portInput.gameObject : null, portW);
            }

            if (_rematchCardRt != null)
            {
                float remW = Mathf.Clamp(safeW - 48f, 320f, 580f);
                _rematchCardRt.sizeDelta = new Vector2(remW, isLandscape ? 286f : 310f);
            }

            if (_noticeRt != null)
            {
                float noticeW = Mathf.Clamp(safeW - 40f, 320f, 840f);
                _noticeRt.sizeDelta = new Vector2(noticeW, 108f);
                _noticeRt.anchoredPosition = new Vector2(0f, isLandscape ? -118f : -144f);
            }
        }

        private static void SetPreferredWidth(GameObject go, float width)
        {
            if (go != null && go.TryGetComponent(out LayoutElement le))
            {
                le.preferredWidth = width;
            }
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
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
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

        private GameObject CreateStyledPanel(string name, Transform parent, Sprite sprite, Color color, out RectTransform rt)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : _whiteSprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return go;
        }

        private Button CreateStyledButton(string name, Transform parent, string label, Sprite sprite, Color bgColor, float fontSize, Color textColor, out GameObject go)
        {
            go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : _whiteSprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bgColor;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text txt = CreateText(name + "_Text", go.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            txt.characterSpacing = 1.2f;
            Stretch(txt.rectTransform, 0.05f, 0.08f, 0.95f, 0.92f);
            return btn;
        }

        private static void AttachLeftButtonIcon(Button btn, Sprite iconSprite)
        {
            if (btn == null || iconSprite == null) return;
            var iconGo = new GameObject("SignalIcon", typeof(RectTransform), typeof(Image));
            RectTransform rt = iconGo.GetComponent<RectTransform>();
            rt.SetParent(btn.transform, false);
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(34f, 0f);
            rt.sizeDelta = new Vector2(22f, 22f);
            var img = iconGo.GetComponent<Image>();
            img.sprite = iconSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            Transform textChild = btn.transform.Find(btn.name + "_Text");
            if (textChild is RectTransform trt)
            {
                trt.offsetMin = new Vector2(50f, trt.offsetMin.y);
            }
        }

        private TMP_InputField CreateSessionCodeBox(string name, Transform parent, string captionText, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _insetInputSprite != null ? _insetInputSprite : _whiteSprite;
            img.type = _insetInputSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;

            TMP_Text caption = CreateText("SessionCodeCaption", go.transform, captionText, 12f, FontStyles.Normal, MutedSlate, TextAlignmentOptions.Left);
            caption.rectTransform.anchorMin = new Vector2(0.06f, 0.54f);
            caption.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
            caption.rectTransform.offsetMin = Vector2.zero;
            caption.rectTransform.offsetMax = Vector2.zero;

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            RectTransform areaRt = textArea.GetComponent<RectTransform>();
            areaRt.SetParent(go.transform, false);
            Stretch(areaRt, 0.06f, 0.08f, 0.94f, 0.56f);

            TMP_Text ph = CreateText("Placeholder", areaRt, "—", 19f, FontStyles.Normal, MutedSlate, TextAlignmentOptions.Left);
            Stretch(ph.rectTransform, 0f, 0f, 1f, 1f);

            TMP_Text val = CreateText("Text", areaRt, string.Empty, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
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

        private TMP_InputField CreateInput(string name, Transform parent, string placeholderText, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _insetInputSprite != null ? _insetInputSprite : _whiteSprite;
            img.type = _insetInputSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = _insetInputSprite != null ? Color.white : InputBg;

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            RectTransform areaRt = textArea.GetComponent<RectTransform>();
            areaRt.SetParent(go.transform, false);
            Stretch(areaRt, 0.05f, 0.1f, 0.95f, 0.9f);

            TMP_Text ph = CreateText("Placeholder", areaRt, placeholderText, 18f, FontStyles.Italic, MutedSlate, TextAlignmentOptions.Left);
            Stretch(ph.rectTransform, 0f, 0f, 1f, 1f);

            TMP_Text val = CreateText("Text", areaRt, string.Empty, 18f, FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
            Stretch(val.rectTransform, 0f, 0f, 1f, 1f);
            val.enableAutoSizing = false;

            var input = go.AddComponent<TMP_InputField>();
            input.targetGraphic = img;
            input.textViewport = areaRt;
            input.textComponent = val;
            input.placeholder = ph;
            input.shouldHideMobileInput = false;
            if (_font != null) input.fontAsset = _font;
            input.pointSize = 18f;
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
