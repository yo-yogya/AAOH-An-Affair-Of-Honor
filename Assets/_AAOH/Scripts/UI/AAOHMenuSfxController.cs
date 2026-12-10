using System.Collections.Generic;
using AAOH.Data;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AAOH.UI
{
    public enum MenuSfxKind
    {
        Select = 0,
        Confirm = 1,
        Back = 2
    }

    /// <summary>
    /// Attached to menu Buttons by AAOHMenuSfxController so click audio triggers reliably
    /// via IPointerClickHandler even if controllers call onClick.RemoveAllListeners().
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AAOHButtonSfxHook : MonoBehaviour, IPointerClickHandler
    {
        public MenuSfxKind Kind = MenuSfxKind.Select;
        private Button _button;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_button == null)
            {
                _button = GetComponent<Button>();
            }
            if (_button != null && !_button.interactable)
            {
                return;
            }

            AAOHMenuSfxController.PlayGlobal(Kind);
        }
    }

    /// <summary>
    /// Global, preference-aware UI SFX router for all menu buttons across AAOH_MainMenu and AAOH_Battle.
    /// Automatically classifies UI Buttons (excluding in-combat SpellButtonUI cards) into Confirm, Back, or Select chimes
    /// routed through AAOH_AudioMixer's SFX group and scaled by AAOHPlayerPreferences.SfxVolume / SfxMuted.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AAOHMenuSfxController : MonoBehaviour
    {
        private static AAOHMenuSfxController _instance;

        [Header("Mixer & Retro UI SFX Clips")]
        [SerializeField] private AudioMixerGroup sfxMixerGroup = null;
        [SerializeField] private AudioClip selectClip = null;
        [SerializeField] private AudioClip confirmClip = null;
        [SerializeField] private AudioClip backClip = null;
        [Range(0f, 1f)] [SerializeField] private float baseVolume = 0.90f;

        private AudioSource _source;
        private readonly HashSet<Button> _hookedButtons = new HashSet<Button>();
        private float _lastPlayUnscaledTime = -10f;

        public static AAOHMenuSfxController Instance => _instance;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                // Keep newly loaded scene's configured clips if present, or absorb them cleanly
                if (selectClip != null) _instance.selectClip = selectClip;
                if (confirmClip != null) _instance.confirmClip = confirmClip;
                if (backClip != null) _instance.backClip = backClip;
                if (sfxMixerGroup != null) _instance.sfxMixerGroup = sfxMixerGroup;
                _instance.EnsureSource();
                Destroy(this);
                return;
            }

            _instance = this;
            EnsureSource();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            AAOHPlayerPreferences.OnPreferencesChanged += SyncVolume;
            BindAllActiveAndInactiveCanvasButtons();
            SyncVolume();
        }

        private void Start()
        {
            BindAllActiveAndInactiveCanvasButtons();
            SyncVolume();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            AAOHPlayerPreferences.OnPreferencesChanged -= SyncVolume;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public static void PlayGlobal(MenuSfxKind kind)
        {
            if (_instance != null)
            {
                _instance.Play(kind);
            }
        }

        public static void BindHierarchyStatic(Transform root)
        {
            if (_instance != null && root != null)
            {
                _instance.BindHierarchy(root);
            }
        }

        public void BindAllActiveAndInactiveCanvasButtons()
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null)
                {
                    BindHierarchy(canvases[i].transform);
                }
            }
        }

        public void BindHierarchy(Transform root)
        {
            if (root == null) return;
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (btn == null) continue;
                if (btn.GetComponent<SpellButtonUI>() != null || btn.GetComponentInParent<SpellButtonUI>() != null)
                {
                    continue;
                }

                RegisterButton(btn, ClassifyButton(btn.name));
            }
        }

        public void RegisterButton(Button btn, MenuSfxKind kind)
        {
            if (btn == null) return;
            AAOHButtonSfxHook hook = btn.GetComponent<AAOHButtonSfxHook>();
            if (hook == null)
            {
                hook = btn.gameObject.AddComponent<AAOHButtonSfxHook>();
            }
            hook.Kind = kind;
            _hookedButtons.Add(btn);
        }

        public void Play(MenuSfxKind kind)
        {
            if (AAOHPlayerPreferences.SfxMuted || !Application.isPlaying)
            {
                return;
            }

            EnsureSource();
            if (_source == null)
            {
                return;
            }

            // Tiny cooldown prevents duplicate simultaneous frame bursts (e.g. parent + backdrop edge cases)
            float now = Time.unscaledTime;
            if (now - _lastPlayUnscaledTime < 0.025f && kind == MenuSfxKind.Select)
            {
                return;
            }
            _lastPlayUnscaledTime = now;

            AudioClip clip;
            float clipGain;
            switch (kind)
            {
                case MenuSfxKind.Confirm:
                    clip = confirmClip != null ? confirmClip : selectClip;
                    clipGain = 1.0f;
                    break;
                case MenuSfxKind.Back:
                    clip = backClip != null ? backClip : selectClip;
                    clipGain = 0.92f;
                    break;
                default:
                    clip = selectClip;
                    clipGain = 0.85f;
                    break;
            }

            if (clip == null) return;
            float vol = baseVolume * AAOHPlayerPreferences.SfxVolume * clipGain;
            if (vol <= 0.001f) return;

            _source.PlayOneShot(clip, vol);
        }

        public static MenuSfxKind ClassifyButton(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
            {
                return MenuSfxKind.Select;
            }

            string n = rawName.ToLowerInvariant();
            if (n.Contains("confirm") || n.Contains("start") || n.Contains("singleplayer") ||
                n.Contains("multiplayer") || n.Contains("save") || n.Contains("apply") ||
                n.Contains("host") || n.Contains("join") || n.Contains("done") ||
                n.Contains("rematch") || n.Contains("resume"))
            {
                // Check specific cancel/leave overrides first
                if (!n.Contains("cancel") && !n.Contains("leave"))
                {
                    return MenuSfxKind.Confirm;
                }
            }

            if (n.Contains("close") || n.Contains("cancel") || n.Contains("back") ||
                n.Contains("reset") || n.Contains("leave") || n.Contains("mainmenu") ||
                n.Contains("mute") || n.Contains("dismiss") || n.Contains("disconnect"))
            {
                return MenuSfxKind.Back;
            }

            return MenuSfxKind.Select;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _hookedButtons.Clear();
            BindAllActiveAndInactiveCanvasButtons();
            SyncVolume();
        }

        private void SyncVolume()
        {
            if (_source != null)
            {
                _source.volume = AAOHPlayerPreferences.SfxMuted ? 0f : baseVolume * AAOHPlayerPreferences.SfxVolume;
            }
        }

        private void EnsureSource()
        {
            if (_source == null)
            {
                _source = GetComponent<AudioSource>();
                if (_source == null)
                {
                    _source = gameObject.AddComponent<AudioSource>();
                }
                _source.playOnAwake = false;
                _source.loop = false;
                _source.spatialBlend = 0f;
            }

            if (sfxMixerGroup != null)
            {
                _source.outputAudioMixerGroup = sfxMixerGroup;
            }
        }
    }
}
