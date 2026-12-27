using AAOH.AR.Targeting;
using AAOH.Data;
using AAOH.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    public sealed partial class AAOHSetupFantasyBridge
    {
        ArenaShiftEffect _arenaShift;
        Button _previousOpponent, _nextOpponent;
        AudioManager _mixer;
        AudioClip _phaseSound, _gateSound;
        SpriteRenderer _duelist;
        Material _phase, _original;
        float _phaseTime, _gateTime;
        int _pendingStep;
        const float ChargeTime = .145f, DecayTime = .31f, PhaseDuration = .32f;

        void BuildPreviewControls()
        {
            if (setupUI == null || quickPrevGuildButton == null || quickNextGuildButton == null) return;
            _previousOpponent = CreateKey(-1);
            _nextOpponent = CreateKey(1);
            // The menu-wide click hook would double up these four dedicated cues.
            foreach (Button key in new[] { _previousOpponent, _nextOpponent, quickPrevGuildButton, quickNextGuildButton })
            {
                if (!key.TryGetComponent(out AAOHButtonSfxHook hook))
                    hook = key.gameObject.AddComponent<AAOHButtonSfxHook>();
                hook.enabled = false;
            }
            // Extend the small bottom chrome keys into the adjacent empty margin.
            quickPrevGuildButton.targetGraphic.raycastPadding = new Vector4(-16, -6, -8, -6);
            quickNextGuildButton.targetGraphic.raycastPadding = new Vector4(-16, -6, -8, -6);
            _arenaShift = new ArenaShiftEffect();
            _mixer = FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            _phaseSound = Resources.Load<AudioClip>("AAOH/Audio/DuelistShift");
            _gateSound = Resources.Load<AudioClip>("AAOH/Audio/ArenaShift");
            Shader shader = Resources.Load<Shader>("AAOH/DuelistShift");
            if (shader != null) _phase = new Material(shader);
        }

        PreviewDialGraphic CreateGraphic(string label)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(PreviewDialGraphic));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.transform.SetAsFirstSibling();
            return go.GetComponent<PreviewDialGraphic>();
        }

        Button CreateKey(int direction)
        {
            var key = CreateGraphic(direction < 0 ? "PreviousOpponent" : "NextOpponent");
            key.direction = direction;
            key.rectTransform.anchorMin = key.rectTransform.anchorMax = new Vector2(.5f, .59f);
            key.rectTransform.sizeDelta = Vector2.one * 134;
            var btn = key.gameObject.AddComponent<Button>();
            btn.targetGraphic = key;
            var colors = btn.colors;
            colors.pressedColor = new Color(1f,.7f,.36f);
            colors.highlightedColor = new Color(1.2f,1.14f,1.05f);
            colors.fadeDuration = .055f;
            btn.colors = colors;
            btn.onClick.AddListener(() => ChangeOpponent(direction));
            return btn;
        }

        void RefreshArenaStrip(TerrainSO terrain, GuildSO guild)
        {
            if (quickGuildIconImage != null)
            {
                quickGuildIconImage.sprite = terrain != null ? terrain.Thumbnail : null;
                quickGuildIconImage.preserveAspect = true;
                quickGuildIconImage.enabled = quickGuildIconImage.sprite != null;
            }
            Color gold = new Color32(255, 211, 131, 255);
            if (quickGuildNameText != null)
            {
                quickGuildNameText.text = terrain != null ? terrain.DisplayName.ToUpperInvariant() : "NEUTRAL ARENA";
                quickGuildNameText.color = gold;
            }
            if (quickGuildUnderlineImage != null) quickGuildUnderlineImage.color = gold;
            if (quickGuildTraitText == null) return;
            int count = setupUI.Terrains?.Count ?? 0;
            int index = 0;
            for (int i = 0; i < count; i++)
                if (setupUI.Terrains[i] == terrain) index = i + 1;
            int bonus = PreBattleSetupUI.EvaluateGuildTerrainSynergyPercent(guild, terrain);
            string effect = bonus == 0 ? "NEUTRAL" :
                $"<color={(bonus > 0 ? "#62EAC7" : "#FF8476")}>{bonus:+0;-0}%</color>";
            quickGuildTraitText.text = $"ARENA {index:00} / {count:00}   \u2022   {guild?.GuildName.ToUpperInvariant()} {effect}";
        }

        void ChangeOpponent(int direction)
        {
            if (!isActiveAndEnabled || IsInspectorExpanded) return;
            _mixer?.PlayOneShot(_phaseSound, .84f, direction > 0 ? 1.04f : .94f);
            if (_duelist == null)
            {
                var source = FindAnyObjectByType<SpriteOpponentStandInSource>();
                if (source != null) _duelist = source.SpriteRenderer;
            }
            RestoreSprite();
            setupUI.StepOpponent(direction);
            _phaseTime = PhaseDuration;
            if (_duelist != null && _phase != null && _duelist.enabled && !IsArCameraModeActive())
            {
                _original = _duelist.sharedMaterial;
                _phase.SetFloat("_Direction", direction);
                _phase.SetFloat("_Progress", 0);
                _duelist.sharedMaterial = _phase;
            }
        }

        void RestoreSprite()
        {
            if (_duelist != null && _phase != null && _duelist.sharedMaterial == _phase)
                _duelist.sharedMaterial = _original;
            _original = null;
        }

        void RequestArena(int direction)
        {
            if (_arenaShift == null || !isActiveAndEnabled)
            {
                setupUI.CycleTerrain(direction);
                return;
            }
            _mixer?.PlayOneShot(_gateSound, .88f, direction > 0 ? 1f : .93f);
            _pendingStep += direction;
            var destination = setupUI.PreviewTerrain(_pendingStep);
            _arenaShift.Begin(direction, destination != null ? destination.AmbientColor : Color.white);
            // Keep the current displacement on quick reversals. Coalesce taps before impact.
            if (_gateTime <= DecayTime)
                _gateTime = DecayTime + ChargeTime * (1 - _gateTime / DecayTime);
        }

        void CommitArena()
        {
            int step = _pendingStep;
            _pendingStep = 0;
            if (step != 0) setupUI.CycleTerrain(step);
        }

        void LateUpdate()
        {
            if (_arenaShift == null) return;
            // A cold terrain load can stall a frame. Keep the reveal visible after that hitch.
            float dt = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            if (_gateTime > 0)
            {
                _gateTime = Mathf.Max(0, _gateTime - dt);
                if (_gateTime <= DecayTime && _pendingStep != 0)
                {
                    _gateTime = DecayTime;
                    CommitArena();
                }
                float strength = _gateTime > DecayTime
                    ? 1 - (_gateTime - DecayTime) / ChargeTime : _gateTime / DecayTime;
                if (_gateTime == 0) _arenaShift.Stop();
                else _arenaShift.SetProgress(strength, 1 - _gateTime / (ChargeTime + DecayTime));
            }
            _phaseTime = Mathf.Max(0, _phaseTime - dt);
            float t = 1 - _phaseTime / PhaseDuration;
            if (_phaseTime > 0 && _phase != null) _phase.SetFloat("_Progress", t);
            else if (_original != null) RestoreSprite();

            Rect rect = ((RectTransform)transform).rect;
            float gap = Mathf.Min(rect.width * .36f, rect.height * .29f);
            float pulse = Mathf.Sin(t * Mathf.PI) * (1 - t);
            bool show = !IsInspectorExpanded && (centerSpellCardRoot == null || !centerSpellCardRoot.activeSelf);
            Place(_previousOpponent, -1, gap, pulse, show);
            Place(_nextOpponent, 1, gap, pulse, show);
        }

        static void Place(Button key, int direction, float gap, float pulse, bool show)
        {
            if (key.gameObject.activeSelf != show) key.gameObject.SetActive(show);
            var rt = (RectTransform)key.transform;
            var position = new Vector2(direction * (gap + pulse * 32), 0);
            if (rt.anchoredPosition != position) rt.anchoredPosition = position;
            var scale = Vector3.one * (1 + pulse * .18f);
            if (rt.localScale != scale) rt.localScale = scale;
        }

        void ResetTransitions()
        {
            _pendingStep = 0;
            _gateTime = _phaseTime = 0;
            RestoreSprite();
            _arenaShift?.Stop();
        }

        void OnDestroy()
        {
            _arenaShift?.Dispose();
            if (_phase != null) Destroy(_phase);
        }
    }
}
