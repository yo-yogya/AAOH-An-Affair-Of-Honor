using AAOH.Core;
using AAOH.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    /// <summary>
    /// Pooled UI badge representing an active status effect on Player or Opponent.
    /// Displays stacks, remaining turns, icon sprite, and badge color.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StatusBadgeItemUI : MonoBehaviour
    {
        [SerializeField] private Image backgroundImage = null;
        [SerializeField] private Image iconImage = null;
        [SerializeField] private TMP_Text labelText = null;
        [SerializeField] private TMP_Text durationText = null;

        public void Bind(ActiveStatusInstance instance)
        {
            if (instance == null || instance.IsExpired)
            {
                gameObject.SetActive(false);
                return;
            }

            StatusEffectSO def = instance.Definition;
            gameObject.SetActive(true);

            if (backgroundImage != null)
            {
                backgroundImage.color = def.BadgeColor;
                backgroundImage.raycastTarget = false;
            }

            if (iconImage != null)
            {
                iconImage.sprite = def.Icon;
                iconImage.preserveAspect = true;
                iconImage.enabled = def.Icon != null;
                iconImage.raycastTarget = false;
            }

            if (labelText != null)
            {
                labelText.raycastTarget = false;
                labelText.text = instance.Stacks > 1
                    ? $"{def.DisplayName} x{instance.Stacks}"
                    : def.DisplayName;
            }

            if (durationText != null)
            {
                durationText.raycastTarget = false;
                durationText.text = instance.RemainingTurns > 0
                    ? $"{instance.RemainingTurns}t"
                    : $"{Mathf.Max(0f, instance.RemainingSeconds):0.0}s";
            }
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
