using System.Text;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Hold-to-inspect spell detail popup displayed above the bottom thumb zone.
    /// Surfaces effective Master Spec costs, cooldowns, shields, DEF-ignore, self-damage, and status effects.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpellTooltipPanel : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup = null;
        [Min(0f)] [SerializeField] private float fadeDurationSeconds = CanvasGroupFader.DefaultFadeDurationSeconds;
        [SerializeField] private Image elementAccentBar = null;
        [SerializeField] private Image spellIconImage = null;
        [SerializeField] private TMP_Text spellNameText = null;
        [SerializeField] private TMP_Text statsLineText = null;
        [SerializeField] private TMP_Text costStatText = null;
        [SerializeField] private TMP_Text cooldownStatText = null;
        [SerializeField] private TMP_Text powerStatText = null;
        [SerializeField] private TMP_Text statusLineText = null;
        [SerializeField] private TMP_Text descriptionText = null;

        private readonly StringBuilder _sb = new StringBuilder(160);
        private CanvasGroupFader _fader;

        private void Awake()
        {
            if (canvasGroup == null)
            {
                TryGetComponent(out canvasGroup);
            }
            HideImmediate();
        }

        private void Update()
        {
            _fader.Tick(gameObject, canvasGroup, Time.unscaledDeltaTime);
        }

        public void Show(SpellSO spell, int remainingCooldownTurns = 0, int currentEnergy = int.MaxValue)
        {
            Show(
                spell,
                remainingCooldownTurns,
                spell != null ? spell.EnergyCost : 0,
                spell != null ? spell.CooldownTurns : 0,
                currentEnergy);
        }

        public void Show(
            SpellSO spell,
            int remainingCooldownTurns,
            int effectiveEnergyCost,
            int effectiveMaxCooldownTurns,
            int currentEnergy = int.MaxValue)
        {
            if (spell == null)
            {
                Hide();
                return;
            }

            _fader.BeginFadeIn(gameObject, canvasGroup, fadeDurationSeconds, blocksRaycasts: false, interactable: false);

            if (elementAccentBar != null)
            {
                elementAccentBar.color = spell.AccentColor;
            }

            if (spellIconImage != null)
            {
                spellIconImage.sprite = spell.Icon;
                spellIconImage.preserveAspect = true;
                spellIconImage.enabled = spell.Icon != null;
            }

            if (spellNameText != null)
            {
                string dual = spell.HasSecondaryElement
                    ? $"{spell.PrimaryElement}/{spell.SecondaryElement}"
                    : spell.PrimaryElement.ToString();
                spellNameText.text = $"{spell.DisplayName}  [{dual}]";
            }

            if (costStatText != null)
            {
                _sb.Clear();
                _sb.Append("Cost: ").Append(effectiveEnergyCost).Append(" EN");
                if (currentEnergy < effectiveEnergyCost)
                {
                    _sb.Append(" (LOW)");
                }
                costStatText.text = _sb.ToString();
            }

            if (cooldownStatText != null)
            {
                _sb.Clear();
                if (remainingCooldownTurns > 0)
                {
                    _sb.Append("Cooldown: ").Append(remainingCooldownTurns).Append("t left");
                }
                else
                {
                    _sb.Append("Cooldown: ").Append(effectiveMaxCooldownTurns).Append('t');
                }
                cooldownStatText.text = _sb.ToString();
            }

            if (powerStatText != null)
            {
                _sb.Clear();
                if (spell.BaseDamage > 0) _sb.Append("Power: ").Append(spell.BaseDamage).Append(" DMG");
                else if (spell.BaseHeal > 0) _sb.Append("Heal: ").Append(spell.BaseHeal).Append(" HP");
                else if (spell.BaseShield > 0) _sb.Append("Shield: ").Append(spell.BaseShield).Append(" SHD");
                else _sb.Append("Utility Effect");
                powerStatText.text = _sb.ToString();
            }

            if (statsLineText != null)
            {
                _sb.Clear();
                string costMod = effectiveEnergyCost < spell.EnergyCost ? $" ({spell.EnergyCost})" : string.Empty;
                string energyFlag = currentEnergy < effectiveEnergyCost ? " LOW" : string.Empty;
                _sb.Append("Cost: ").Append(effectiveEnergyCost).Append(" EN").Append(costMod).Append(energyFlag);

                if (remainingCooldownTurns > 0)
                {
                    _sb.Append(" | CD: ").Append(remainingCooldownTurns).Append("t left");
                }
                else
                {
                    _sb.Append(" | CD: ").Append(effectiveMaxCooldownTurns).Append('t');
                }

                if (spell.BaseDamage > 0) _sb.Append(" | DMG: ").Append(spell.BaseDamage);
                if (spell.BaseHeal > 0) _sb.Append(" | Heal: ").Append(spell.BaseHeal);
                if (spell.BaseShield > 0) _sb.Append(" | Shield: ").Append(spell.BaseShield);
                if (spell.SelfDamage > 0) _sb.Append(" | Self: -").Append(spell.SelfDamage).Append(" HP");
                if (spell.DefenseIgnoreRatio > 0f)
                {
                    _sb.Append(" | Pen ").Append(Mathf.RoundToInt(spell.DefenseIgnoreRatio * 100f)).Append("% DEF");
                }
                if (spell.SpeedPriorityBonus > 0)
                {
                    _sb.Append(" | +").Append(spell.SpeedPriorityBonus).Append(" SPD");
                }

                statsLineText.text = _sb.ToString();
            }

            if (statusLineText != null)
            {
                _sb.Clear();
                if (spell.AppliedStatusEffect != null)
                {
                    int pct = Mathf.RoundToInt(spell.StatusApplyChance * 100f);
                    string stacks = spell.StatusStacksToApply > 1 ? $" x{spell.StatusStacksToApply}" : string.Empty;
                    _sb.Append(spell.AppliedStatusEffect.DisplayName).Append(stacks)
                       .Append(" (").Append(pct).Append("%, ").Append(spell.AppliedStatusEffect.BaseDurationTurns).Append("t -> ")
                       .Append(spell.StatusTarget).Append(')');
                }

                if (spell.SecondaryStatusEffect != null)
                {
                    if (_sb.Length > 0) _sb.Append("  +  ");
                    int pct2 = Mathf.RoundToInt(spell.SecondaryStatusApplyChance * 100f);
                    _sb.Append(spell.SecondaryStatusEffect.DisplayName)
                       .Append(" (").Append(pct2).Append("%, ").Append(spell.SecondaryStatusEffect.BaseDurationTurns).Append("t)");
                }

                if (spell.CleansesBurnOnCaster)
                {
                    if (_sb.Length > 0) _sb.Append(" | ");
                    _sb.Append("Cleanses Burn");
                }

                if (spell.StripEnemyBuffCount > 0)
                {
                    if (_sb.Length > 0) _sb.Append(" | ");
                    _sb.Append("Strips ").Append(spell.StripEnemyBuffCount).Append(" Buff");
                }

                if (_sb.Length > 0)
                {
                    statusLineText.gameObject.SetActive(true);
                    statusLineText.text = _sb.ToString();
                }
                else
                {
                    statusLineText.gameObject.SetActive(false);
                }
            }

            if (descriptionText != null)
            {
                descriptionText.text = spell.Description;
            }
        }

        public void Hide()
        {
            HideImmediate();
        }

        public void HideAnimated()
        {
            _fader.BeginFadeOut(gameObject, canvasGroup, fadeDurationSeconds);
        }

        public void StepTransition(float deltaTime)
        {
            _fader.Tick(gameObject, canvasGroup, deltaTime);
        }

        private void HideImmediate()
        {
            _fader.HideImmediate(gameObject, canvasGroup);
        }
    }
}
