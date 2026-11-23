using System.Collections;
using UnityEngine;

namespace XOPlayable.UI
{
    /// <summary>Plays a short springy scale-in every time the object becomes active (e.g. a result-screen hero icon).</summary>
    public sealed class XOPopOnEnable : MonoBehaviour
    {
        public float duration = 0.45f;
        public float delay = 0.12f;

        private void OnEnable()
        {
            transform.localScale = Vector3.zero;
            StartCoroutine(Pop());
        }

        private void OnDisable()
        {
            transform.localScale = Vector3.one;
        }

        private IEnumerator Pop()
        {
            float wait = 0f;
            while (wait < delay) { wait += Time.unscaledDeltaTime; yield return null; }

            float elapsed = 0f;
            float dur = Mathf.Max(0.05f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float x = Mathf.Clamp01(elapsed / dur) - 1f;
                const float c1 = 2.2f;
                const float c3 = c1 + 1f;
                transform.localScale = Vector3.one * (1f + c3 * x * x * x + c1 * x * x);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }
    }

    /// <summary>Gentle cartoon breathing / tilt animation for CTA icons and ready badges so active buttons feel alive.</summary>
    public sealed class XOPulseAnim : MonoBehaviour
    {
        public float scaleAmount = 0.08f;
        public float tiltDegrees = 6f;
        public float speed = 3.8f;

        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            transform.localScale = _baseScale;
            transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            float s = Mathf.Sin(Time.unscaledTime * speed);
            float scale = 1f + scaleAmount * (0.5f + 0.5f * s);
            transform.localScale = _baseScale * scale;
            if (tiltDegrees > 0.01f || tiltDegrees < -0.01f)
            {
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * speed * 0.5f) * tiltDegrees);
            }
        }
    }

    /// <summary>Triggers a brief elastic punch-pop on demand (e.g., Coin counter &amp; icon when coins are awarded).</summary>
    public sealed class XOScalePopper : MonoBehaviour
    {
        private Vector3 _baseScale = Vector3.one;
        private bool _capturedBase;
        private Coroutine _routine;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _capturedBase = true;
        }

        private void OnDisable()
        {
            _routine = null;
            if (_capturedBase) transform.localScale = _baseScale;
        }

        public void TriggerPop(float peakScale = 1.24f, float duration = 0.28f)
        {
            if (!isActiveAndEnabled) return;
            if (!_capturedBase)
            {
                _baseScale = transform.localScale;
                _capturedBase = true;
            }
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(PopRoutine(peakScale, duration));
        }

        private IEnumerator PopRoutine(float peakScale, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float bump = Mathf.Sin(t * Mathf.PI) * (peakScale - 1f) * (1f - t * 0.25f);
                transform.localScale = _baseScale * (1f + bump);
                yield return null;
            }
            transform.localScale = _baseScale;
            _routine = null;
        }
    }
}
