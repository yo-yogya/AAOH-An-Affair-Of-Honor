using UnityEngine;

namespace AAOH.UI
{
    /// <summary>
    /// Zero-allocation, coroutine-free CanvasGroup alpha transition helper driven in Update().
    /// </summary>
    internal struct CanvasGroupFader
    {
        public const float DefaultFadeDurationSeconds = 0.15f;

        private float _startAlpha;
        private float _targetAlpha;
        private float _elapsed;
        private float _duration;
        private bool _isFading;
        private bool _deactivateOnComplete;

        public bool IsFading => _isFading;

        public void BeginFadeIn(
            GameObject owner,
            CanvasGroup group,
            float durationSeconds,
            bool blocksRaycasts,
            bool interactable)
        {
            bool wasActive = owner != null && owner.activeSelf;
            if (owner != null && !wasActive)
            {
                owner.SetActive(true);
            }

            if (group == null)
            {
                _isFading = false;
                _targetAlpha = 1f;
                return;
            }

            group.blocksRaycasts = blocksRaycasts;
            group.interactable = interactable;

            // Keep ongoing fade-in smooth if already fading in while active
            if (wasActive && _isFading && _targetAlpha >= 0.999f)
            {
                return;
            }

            float startAlpha = !wasActive ? 0f : group.alpha;
            if (startAlpha >= 0.999f && !wasActive)
            {
                startAlpha = 0f;
            }

            if (!wasActive || startAlpha <= 0.001f)
            {
                startAlpha = 0f;
                group.alpha = 0f;
            }

            StartTransition(startAlpha, 1f, durationSeconds, deactivateOnComplete: false, owner, group);
        }

        public void BeginFadeOut(GameObject owner, CanvasGroup group, float durationSeconds)
        {
            if (owner == null || !owner.activeSelf)
            {
                HideImmediate(owner, group);
                return;
            }

            if (group == null)
            {
                HideImmediate(owner, null);
                return;
            }

            group.blocksRaycasts = false;
            group.interactable = false;

            if (_isFading && _targetAlpha <= 0.001f && _deactivateOnComplete)
            {
                return;
            }

            StartTransition(group.alpha, 0f, durationSeconds, deactivateOnComplete: true, owner, group);
        }

        public void HideImmediate(GameObject owner, CanvasGroup group)
        {
            _isFading = false;
            _deactivateOnComplete = false;
            _targetAlpha = 0f;

            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }

            if (owner != null && owner.activeSelf)
            {
                owner.SetActive(false);
            }
        }

        public void Tick(GameObject owner, CanvasGroup group, float unscaledDeltaTime)
        {
            if (!_isFading)
            {
                return;
            }

            if (group == null || _duration <= 0.0001f)
            {
                Finish(owner, group);
                return;
            }

            _elapsed += Mathf.Max(0f, unscaledDeltaTime);
            float t = Mathf.Clamp01(_elapsed / _duration);
            float eased = t * t * (3f - 2f * t);
            group.alpha = Mathf.Lerp(_startAlpha, _targetAlpha, eased);

            if (t >= 1f)
            {
                Finish(owner, group);
            }
        }

        private void StartTransition(
            float startAlpha,
            float targetAlpha,
            float durationSeconds,
            bool deactivateOnComplete,
            GameObject owner,
            CanvasGroup group)
        {
            _startAlpha = startAlpha;
            _targetAlpha = targetAlpha;
            _elapsed = 0f;
            _duration = Mathf.Max(0f, durationSeconds);
            _deactivateOnComplete = deactivateOnComplete;

            if (_duration <= 0.0001f || Mathf.Abs(startAlpha - targetAlpha) <= 0.001f)
            {
                Finish(owner, group);
                return;
            }

            group.alpha = startAlpha;
            _isFading = true;
        }

        private void Finish(GameObject owner, CanvasGroup group)
        {
            _isFading = false;
            if (group != null)
            {
                group.alpha = _targetAlpha;
            }

            if (_deactivateOnComplete && owner != null && owner.activeSelf)
            {
                _deactivateOnComplete = false;
                owner.SetActive(false);
            }
        }
    }
}
