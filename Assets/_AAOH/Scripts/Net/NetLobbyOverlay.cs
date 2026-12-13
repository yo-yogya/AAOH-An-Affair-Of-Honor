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
        private static readonly Color DarkPanelBg = new Color(15f / 255f, 22f / 255f, 32f / 255f, 0.94f);
        private static readonly Color DimmerBg = new Color(0.01f, 0.02f, 0.04f, 0.78f);
        private static readonly Color InputBg = new Color(9f / 255f, 14f / 255f, 22f / 255f, 0.98f);
        private static readonly Color SteelBorder = new Color(44f / 255f, 62f / 255f, 80f / 255f, 1f);
        private static readonly Color GoldHeader = new Color(230f / 255f, 213f / 255f, 184f / 255f, 1f);
        private static readonly Color GoldAccent = new Color(200f / 255f, 155f / 255f, 60f / 255f, 1f);
        private static readonly Color CyanAccent = new Color(56f / 255f, 189f / 255f, 248f / 255f, 1f);
        private static readonly Color MutedSlate = new Color(138f / 255f, 155f / 255f, 168f / 255f, 1f);
        private static readonly Color TealBtn = new Color(0.16f, 0.42f, 0.72f, 1f);
        private static readonly Color EmeraldBtn = new Color(0.10f, 0.50f, 0.42f, 1f);
        private static readonly Color AmberBtn = new Color(0.60f, 0.34f, 0.12f, 1f);
        private static readonly Color SlateBtn = new Color(0.14f, 0.21f, 0.30f, 1f);
        private static readonly Color CrimsonBtn = new Color(61f / 255f, 21f / 255f, 26f / 255f, 1f);
        private static readonly Color CrimsonRim = new Color(153f / 255f, 43f / 255f, 54f / 255f, 1f);

        private BattleSessionController _session;
        private PreBattleSetupUI _setupUI;
        private NetConnection _connection;
        private NetMatchAuthority _authority;

        private Canvas _canvas;
        private TMP_FontAsset _font;
        private Sprite _whiteSprite;
        private Sprite _modalCardSprite;
        private Sprite _insetInputSprite;
        private Sprite _bevelBtnSprite;
        private Sprite _emeraldBtnSprite;
        private Sprite _royalBlueBtnSprite;
        private Sprite _crimsonBtnSprite;
        private Sprite _slateBtnSprite;
        private Sprite _amberHatchedBtnSprite;
        private Sprite _statusPillSprite;
        private Sprite _signalIconSprite;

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

        private bool _ownsSignalIconSprite;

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

            ReleaseOwnedSprite(ref _whiteSprite);
            ReleaseOwnedSprite(ref _modalCardSprite);
            ReleaseOwnedSprite(ref _insetInputSprite);
            ReleaseOwnedSprite(ref _bevelBtnSprite);
            ReleaseOwnedSprite(ref _emeraldBtnSprite);
            ReleaseOwnedSprite(ref _royalBlueBtnSprite);
            ReleaseOwnedSprite(ref _crimsonBtnSprite);
            ReleaseOwnedSprite(ref _slateBtnSprite);
            ReleaseOwnedSprite(ref _amberHatchedBtnSprite);
            ReleaseOwnedSprite(ref _statusPillSprite);
            if (_ownsSignalIconSprite)
            {
                ReleaseOwnedSprite(ref _signalIconSprite);
            }
            else
            {
                _signalIconSprite = null;
            }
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

            _modalCardSprite = CreateChamferedModalSprite();
            _insetInputSprite = CreateSlicedBevelSprite(
                fillTop: new Color32(10, 15, 24, 248),
                fillBottom: new Color32(7, 11, 18, 252),
                rimColor: new Color32(44, 62, 80, 255),
                innerGlow: new Color32(56, 189, 248, 26),
                chamfer: 6,
                hatched: false);
            _bevelBtnSprite = CreateSlicedBevelSprite(
                fillTop: new Color32(248, 250, 255, 255),
                fillBottom: new Color32(185, 195, 210, 255),
                rimColor: new Color32(255, 255, 255, 255),
                innerGlow: new Color32(255, 255, 255, 65),
                chamfer: 6,
                hatched: false);
            _emeraldBtnSprite = CreateSlicedBevelSprite(
                fillTop: new Color32(22, 112, 92, 255),
                fillBottom: new Color32(12, 66, 56, 255),
                rimColor: new Color32(56, 224, 178, 255),
                innerGlow: new Color32(72, 240, 196, 95),
                chamfer: 6,
                hatched: false);
            _royalBlueBtnSprite = CreateSlicedBevelSprite(
                fillTop: new Color32(34, 92, 168, 255),
                fillBottom: new Color32(18, 52, 108, 255),
                rimColor: new Color32(56, 189, 248, 255),
                innerGlow: new Color32(86, 206, 255, 95),
                chamfer: 6,
                hatched: false);
            _crimsonBtnSprite = CreateSlicedBevelSprite(
                fillTop: new Color32(68, 22, 28, 255),
                fillBottom: new Color32(46, 14, 18, 255),
                rimColor: new Color32(168, 48, 60, 255),
                innerGlow: new Color32(220, 72, 82, 70),
                chamfer: 6,
                hatched: false);
            _slateBtnSprite = CreateSlicedBevelSprite(
                fillTop: new Color32(34, 48, 66, 255),
                fillBottom: new Color32(20, 30, 44, 255),
                rimColor: new Color32(92, 138, 176, 235),
                innerGlow: new Color32(56, 189, 248, 55),
                chamfer: 6,
                hatched: false);
            _amberHatchedBtnSprite = CreateSlicedBevelSprite(
                fillTop: new Color32(158, 88, 30, 255),
                fillBottom: new Color32(96, 48, 14, 255),
                rimColor: new Color32(236, 168, 72, 255),
                innerGlow: new Color32(255, 194, 96, 85),
                chamfer: 6,
                hatched: true);
            _statusPillSprite = CreateSlicedBevelSprite(
                fillTop: new Color32(18, 26, 38, 245),
                fillBottom: new Color32(12, 18, 28, 245),
                rimColor: new Color32(58, 78, 98, 230),
                innerGlow: new Color32(56, 189, 248, 24),
                chamfer: 10,
                hatched: false);
            Sprite fetchedSignal = Resources.Load<Sprite>("AAOH/UI/icon-signal");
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
            Color32 botBg = new Color32(12, 18, 28, 248);
            Color32 steel = new Color32(44, 62, 80, 255);
            Color32 cyanRim = new Color32(56, 189, 248, 200);
            Color32 gold = new Color32(200, 155, 60, 255);
            Color32 goldHi = new Color32(235, 198, 112, 255);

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

                    bool isOuterRim = dx <= 1 || dy <= 1 || cornerSum <= chamfer + 1;
                    bool isInnerBevel = !isOuterRim && (dx == 2 || dy == 2 || cornerSum == chamfer + 2);
                    bool isCornerBracket = (dx <= 11 && dy <= 4) || (dy <= 11 && dx <= 4);

                    Color32 col = baseCol;
                    if (isCornerBracket && (dx <= 2 || dy <= 2 || cornerSum <= chamfer + 3))
                    {
                        col = (dx == 0 || dy == 0) ? goldHi : gold;
                    }
                    else if (isOuterRim)
                    {
                        col = (y > size - 4) ? cyanRim : steel;
                    }
                    else if (isInnerBevel)
                    {
                        col = Color32.Lerp(baseCol, new Color32(56, 189, 248, 255), 0.28f);
                    }
                    else if (dx <= 6 || dy <= 6)
                    {
                        col = Color32.Lerp(baseCol, new Color32(56, 189, 248, 255), 0.08f);
                    }

                    pixels[y * size + x] = col;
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

                    // Center dot + tower stem
                    if (dist <= 3.2f) draw = true;
                    if (y >= 11 && y <= 24 && absX <= 1.4f + (24 - y) * 0.12f) draw = true;

                    // Side signal arcs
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
            RectTransform safeRt = safeGo.GetComponent<RectTransform>();
            safeRt.SetParent(rootRt, false);
            Stretch(safeRt, 0f, 0f, 1f, 1f);

            // 1. Floating "MULTIPLAYER" Pill Button on Setup Screen (obsidian/gold matching SetupTopBar chrome)
            Button entryBtn = CreateStyledButton(
                "NetMultiplayerEntryBtn",
                safeRt,
                "MULTIPLAYER",
                _slateBtnSprite,
                Color.white,
                18f,
                GoldHeader,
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
            entryBtn.onClick.AddListener(OpenLobby);

            // 2. Centered Online + LAN Lobby Panel
            _lobbyRoot = CreatePanel("NetLobbyModalBackdrop", rootRt, DimmerBg, out RectTransform backdropRt);
            Stretch(backdropRt, 0f, 0f, 1f, 1f);

            GameObject card = CreateStyledPanel("NetLobbyCard", backdropRt, _modalCardSprite, Color.white, out RectTransform cardRt);
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(920f, 0f);
            Shadow cardShadow = card.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            cardShadow.effectDistance = new Vector2(0f, -10f);
            var cardFitter = card.AddComponent<ContentSizeFitter>();
            cardFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            cardFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var cardVlg = card.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(30, 30, 24, 24);
            cardVlg.spacing = 14f;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = false;
            cardVlg.childForceExpandWidth = true;

            GameObject headerRow = CreateHorizontalRow("HeaderRow", cardRt, 50f, 12f);
            TMP_Text title = CreateText("LobbyTitle", headerRow.transform, "MULTIPLAYER (1v1 TURN-BASED)", 25f, FontStyles.Bold, GoldHeader, TextAlignmentOptions.Left);
            title.characterSpacing = 1.6f;
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            title.GetComponent<LayoutElement>().preferredHeight = 46f;
            Button closeBtn = CreateStyledButton("LobbyCloseBtn", headerRow.transform, "CANCEL", _crimsonBtnSprite, Color.white, 17f, Color.white, out GameObject closeGo);
            SetFixedSize(closeGo, 146f, 44f);
            closeBtn.onClick.AddListener(CloseLobbyAndCancel);

            _picksSummaryText = CreateText("PicksSummaryText", cardRt, "Select Guild & Path on Setup screen first.", 18f, FontStyles.Normal, GoldHeader, TextAlignmentOptions.Center);
            _picksSummaryText.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;

            // ONLINE (Relay Join Code) Section
            TMP_Text onlineHdr = CreateText("OnlineSectionLabel", cardRt, "ONLINE (RELAY JOIN CODE)", 15f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            onlineHdr.characterSpacing = 1.8f;
            onlineHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            GameObject onlineHostRow = CreateHorizontalRow("HostOnlineRow", cardRt, 58f, 10f);
            _hostOnlineBtn = CreateStyledButton("HostOnlineBtn", onlineHostRow.transform, "HOST ONLINE", _emeraldBtnSprite, Color.white, 20f, Color.white, out GameObject hostOnlineGo);
            hostOnlineGo.AddComponent<LayoutElement>().flexibleWidth = 1.15f;
            hostOnlineGo.GetComponent<LayoutElement>().preferredHeight = 58f;
            AttachLeftButtonIcon(_hostOnlineBtn, _signalIconSprite);
            _hostOnlineBtn.onClick.AddListener(OnHostOnlineClicked);

            _hostedCodeDisplay = CreateSessionCodeBox("HostedJoinCodeDisplay", onlineHostRow.transform, "Session Code", 58f);
            _hostedCodeDisplay.readOnly = true;
            _hostedCodeDisplay.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.0f;
            _hostedCodeDisplay.gameObject.GetComponent<LayoutElement>().preferredHeight = 58f;

            _copyCodeBtn = CreateStyledButton("CopyJoinCodeBtn", onlineHostRow.transform, "COPY", _slateBtnSprite, Color.white, 18f, Color.white, out GameObject copyGo);
            SetFixedSize(copyGo, 112f, 58f);
            _copyCodeBtn.interactable = false;
            _copyCodeBtn.onClick.AddListener(OnCopyJoinCodeClicked);

            GameObject onlineJoinRow = CreateHorizontalRow("JoinOnlineRow", cardRt, 58f, 10f);
            _joinCodeInput = CreateInput("JoinCodeInput", onlineJoinRow.transform, "Enter Join Code", 58f);
            _joinCodeInput.characterLimit = 16;
            _joinCodeInput.onValidateInput += ValidateUpperCaseInputChar;
            _joinCodeInput.onValueChanged.AddListener(HandleJoinCodeValueChanged);
            _joinCodeInput.onSubmit.AddListener(HandleJoinCodeSubmit);
            _joinCodeInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.4f;
            _joinCodeInput.gameObject.GetComponent<LayoutElement>().preferredHeight = 58f;

            _joinOnlineBtn = CreateStyledButton("JoinOnlineBtn", onlineJoinRow.transform, "JOIN ONLINE", _royalBlueBtnSprite, Color.white, 20f, Color.white, out GameObject joinOnlineGo);
            SetFixedSize(joinOnlineGo, 224f, 58f);
            _joinOnlineBtn.onClick.AddListener(OnJoinOnlineClicked);

            // LAN (Direct Wi-Fi) Section
            TMP_Text lanHdr = CreateText("LanSectionLabel", cardRt, "LAN (DIRECT WI-FI)", 15f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            lanHdr.characterSpacing = 1.8f;
            lanHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            GameObject hostRow = CreateHorizontalRow("HostLanRow", cardRt, 58f, 10f);
            _hostLanBtn = CreateStyledButton("HostLanBtn", hostRow.transform, "HOST LAN", _emeraldBtnSprite, Color.white, 20f, Color.white, out GameObject hostBtnGo);
            hostBtnGo.AddComponent<LayoutElement>().flexibleWidth = 1.4f;
            hostBtnGo.GetComponent<LayoutElement>().preferredHeight = 58f;
            _hostLanBtn.onClick.AddListener(OnHostLanClicked);

            _portInput = CreateInput("PortInput", hostRow.transform, "7777", 58f);
            _portInput.text = NetConnection.DefaultLanPort.ToString();
            _portInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            SetFixedSize(_portInput.gameObject, 156f, 58f);

            GameObject joinRow = CreateHorizontalRow("JoinLanRow", cardRt, 58f, 10f);
            _ipInput = CreateInput("IpInput", joinRow.transform, "127.0.0.1", 58f);
            _ipInput.text = "127.0.0.1";
            _ipInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.4f;
            _ipInput.gameObject.GetComponent<LayoutElement>().preferredHeight = 58f;

            _joinLanBtn = CreateStyledButton("JoinLanBtn", joinRow.transform, "JOIN LAN", _royalBlueBtnSprite, Color.white, 20f, Color.white, out GameObject joinBtnGo);
            SetFixedSize(joinBtnGo, 224f, 58f);
            _joinLanBtn.onClick.AddListener(OnJoinLanClicked);

            // Status pill footer (compact centered pill matching mockup)
            GameObject pillRow = CreateHorizontalRow("StatusPillRow", cardRt, 36f, 0f);
            var pillRowHlg = pillRow.GetComponent<HorizontalLayoutGroup>();
            pillRowHlg.childAlignment = TextAnchor.MiddleCenter;
            pillRowHlg.childControlWidth = true;
            pillRowHlg.childControlHeight = true;
            pillRowHlg.childForceExpandWidth = false;
            pillRowHlg.childForceExpandHeight = false;

            GameObject leftSpacer = new GameObject("LeftSpacer", typeof(RectTransform), typeof(LayoutElement));
            leftSpacer.transform.SetParent(pillRow.transform, false);
            leftSpacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject pill = CreateStyledPanel("StatusPill", pillRow.transform, _statusPillSprite, Color.white, out RectTransform pillRt);
            pillRt.sizeDelta = new Vector2(128f, 34f);
            var pillLe = pill.AddComponent<LayoutElement>();
            pillLe.minWidth = 112f;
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
            _statusText = CreateText("StatusText", pillRt, "Offline", 16f, FontStyles.Normal, MutedSlate, TextAlignmentOptions.Center);
            _statusText.enableAutoSizing = false;
            _statusText.textWrappingMode = TextWrappingModes.NoWrap;

            GameObject rightSpacer = new GameObject("RightSpacer", typeof(RectTransform), typeof(LayoutElement));
            rightSpacer.transform.SetParent(pillRow.transform, false);
            rightSpacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

            _cancelBtn = CreateStyledButton("LobbyCancelBtn", cardRt, "DISCONNECT / BACK", _amberHatchedBtnSprite, Color.white, 19f, Color.white, out GameObject cancelGo);
            cancelGo.AddComponent<LayoutElement>().preferredHeight = 56f;
            _cancelBtn.onClick.AddListener(CloseLobbyAndCancel);

            _lobbyRoot.SetActive(false);

            // 3. Waiting for Opponent Rematch Overlay (§7)
            _rematchWaitRoot = CreatePanel("NetRematchWaitingPanel", rootRt, DimmerBg, out RectTransform remBackRt);
            Stretch(remBackRt, 0f, 0f, 1f, 1f);
            GameObject remCard = CreateStyledPanel("NetRematchCard", remBackRt, _modalCardSprite, Color.white, out RectTransform remCardRt);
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

            TMP_Text remTxt = CreateText("WaitingText", remCardRt, "Waiting for opponent...", 26f, FontStyles.Bold, GoldHeader, TextAlignmentOptions.Center);
            remTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

            Button leaveRemBtn = CreateStyledButton("WaitingLeaveBtn", remCardRt, "LEAVE", _amberHatchedBtnSprite, Color.white, 22f, Color.white, out GameObject leaveRemGo);
            leaveRemGo.AddComponent<LayoutElement>().preferredHeight = 64f;
            leaveRemBtn.onClick.AddListener(() => _authority?.LeaveMatch());

            _rematchWaitRoot.SetActive(false);

            // 4. Error / Abort Notice Overlay
            _noticeRoot = CreateStyledPanel("NetNoticePanel", safeRt, _modalCardSprite, Color.white, out RectTransform noticeRt);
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

            Button okBtn = CreateStyledButton("NoticeOkBtn", noticeRt, "OK", _slateBtnSprite, Color.white, 18f, Color.white, out GameObject okGo);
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
            rt.anchoredPosition = new Vector2(18f, 0f);
            rt.sizeDelta = new Vector2(30f, 30f);
            var img = iconGo.GetComponent<Image>();
            img.sprite = iconSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            Transform textChild = btn.transform.Find(btn.name + "_Text");
            if (textChild is RectTransform trt)
            {
                trt.offsetMin = new Vector2(36f, trt.offsetMin.y);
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

            TMP_Text caption = CreateText("SessionCodeCaption", go.transform, captionText, 13f, FontStyles.Normal, MutedSlate, TextAlignmentOptions.Left);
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

            TMP_Text ph = CreateText("Placeholder", areaRt, placeholderText, 19f, FontStyles.Italic, MutedSlate, TextAlignmentOptions.Left);
            Stretch(ph.rectTransform, 0f, 0f, 1f, 1f);

            TMP_Text val = CreateText("Text", areaRt, string.Empty, 19f, FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
            Stretch(val.rectTransform, 0f, 0f, 1f, 1f);
            val.enableAutoSizing = false;

            var input = go.AddComponent<TMP_InputField>();
            input.targetGraphic = img;
            input.textViewport = areaRt;
            input.textComponent = val;
            input.placeholder = ph;
            if (_font != null) input.fontAsset = _font;
            input.pointSize = 19f;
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
