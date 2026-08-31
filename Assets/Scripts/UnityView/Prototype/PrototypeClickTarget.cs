using System;
using System.Collections;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class PrototypeClickTarget : MonoBehaviour
    {
        private Action _onClick;
        private Transform _squashRoot;
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _squashMask = Vector3.one;
        private Coroutine _squashRoutine;

        public void Initialize(Action onClick, bool pressSquash = false)
        {
            Initialize(onClick, pressSquash, Vector3.one);
        }

        public void Initialize(Action onClick, bool pressSquash, Vector3 squashMask)
        {
            Initialize(onClick, pressSquash, squashMask, null);
        }

        public void Initialize(Action onClick, bool pressSquash, Vector3 squashMask, Transform squashRoot)
        {
            _onClick = onClick;
            if (pressSquash)
            {
                _squashRoot = squashRoot != null ? squashRoot : transform;
                _baseScale = _squashRoot.localScale;
                _squashMask = squashMask;
            }
        }

        public void InvokeClick()
        {
            if (_squashRoot != null && isActiveAndEnabled)
            {
                if (_squashRoutine != null)
                {
                    StopCoroutine(_squashRoutine);
                    _squashRoot.localScale = _baseScale;
                }

                _squashRoutine = StartCoroutine(PlayPressSquash());
            }

            _onClick?.Invoke();
        }

        private IEnumerator PlayPressSquash()
        {
            var pressed = MixScale(PrototypeVisualMetrics.ButtonPressSquash);
            var overshoot = MixScale(PrototypeVisualMetrics.ButtonPressOvershoot);
            var elapsed = 0f;
            const float pressDuration = 0.05f;
            const float releaseDuration = 0.14f;
            while (elapsed < pressDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / pressDuration);
                _squashRoot.localScale = Vector3.LerpUnclamped(_baseScale, pressed, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < releaseDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / releaseDuration);
                var eased = 1f - Mathf.Pow(1f - t, 3f);
                var peak = t < 0.55f
                    ? Vector3.LerpUnclamped(pressed, overshoot, t / 0.55f)
                    : Vector3.LerpUnclamped(overshoot, _baseScale, (t - 0.55f) / 0.45f);
                _squashRoot.localScale = Vector3.LerpUnclamped(_squashRoot.localScale, peak, eased);
                yield return null;
            }

            _squashRoot.localScale = _baseScale;
            _squashRoutine = null;
        }

        private Vector3 MixScale(float amount)
        {
            var target = _baseScale * amount;
            return new Vector3(
                Mathf.LerpUnclamped(_baseScale.x, target.x, _squashMask.x),
                Mathf.LerpUnclamped(_baseScale.y, target.y, _squashMask.y),
                Mathf.LerpUnclamped(_baseScale.z, target.z, _squashMask.z));
        }
    }
}
