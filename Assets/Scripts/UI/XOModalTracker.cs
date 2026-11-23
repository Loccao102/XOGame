using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace XOPlayable.UI
{
    /// <summary>Counts how many modals are currently visible, so gameplay code can ask once instead of polling every modal root each frame.</summary>
    public sealed class XOModalState
    {
        public int OpenCount { get; internal set; }
        public bool IsAnyOpen => OpenCount > 0;
    }

    /// <summary>
    /// Added to every modal root by the controller. Counts itself into <see cref="XOModalState"/> whenever the modal
    /// becomes active and out again when it is hidden or destroyed, so call sites keep using plain SetActive.
    /// Plays the shared puzzle-style open animation (scrim fade, bouncy slide-up card pop respecting responsive scale,
    /// header icon wiggle, and staggered list-card cascade on open &amp; tab switch).
    /// </summary>
    public sealed class XOModalTracker : MonoBehaviour
    {
        private const string FallbackCardName = "Card";
        private const float OpenDuration = 0.26f;
        private const float StartScaleRatio = 0.82f;
        private const float SlideOffsetY = -52f;

        private XOModalState _state;
        private bool _counted;
        private RectTransform _card;
        private CanvasGroup _group;
        private Vector3 _targetScale = Vector3.one;
        private Vector2 _targetPos = Vector2.zero;
        private bool _hasResponsiveTarget;
        private Coroutine _openCoroutine;
        private Coroutine _cascadeCoroutine;
        private readonly List<RectTransform> _activeCascadeItems = new List<RectTransform>();

        /// <summary>Tells the tracker which child to animate. Called by <see cref="XOUIBuilder.CreateModalBackdrop"/> right after the card exists.</summary>
        public void SetCard(RectTransform card) => _card = card;

        /// <summary>Records the responsive scale and center offset computed by <see cref="XOResponsiveLayoutService"/> so open animations never clobber it.</summary>
        public void SetResponsiveTarget(Vector3 scale, Vector2 anchoredPos)
        {
            _targetScale = scale;
            _targetPos = anchoredPos;
            _hasResponsiveTarget = true;
        }

        public void Bind(XOModalState state)
        {
            _state = state;
            if (isActiveAndEnabled) Count();
        }

        private void OnEnable()
        {
            Count();
            PlayOpenAnimation();
        }

        private void OnDisable()
        {
            Uncount();
            _openCoroutine = null;
            _cascadeCoroutine = null;
            ResetActiveCascadeItems();
            if (_card != null)
            {
                _card.localScale = _hasResponsiveTarget ? _targetScale : Vector3.one;
                if (_hasResponsiveTarget) _card.anchoredPosition = _targetPos;
            }
            if (_group != null) _group.alpha = 1f;
        }

        private void Count()
        {
            if (_state == null || _counted) return;
            _counted = true;
            _state.OpenCount++;
        }

        private void Uncount()
        {
            if (_state == null || !_counted) return;
            _counted = false;
            _state.OpenCount--;
        }

        private void PlayOpenAnimation()
        {
            if (_card == null)
            {
                Transform t = transform.Find(FallbackCardName);
                if (t != null) _card = t as RectTransform;
            }
            if (_card == null) return;

            if (!_hasResponsiveTarget)
            {
                _targetScale = _card.localScale;
                _targetPos = _card.anchoredPosition;
            }

            if (_group == null)
            {
                _group = GetComponent<CanvasGroup>();
                if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            }

            if (_openCoroutine != null) StopCoroutine(_openCoroutine);
            _openCoroutine = StartCoroutine(OpenRoutine());
            ReplayListCascade(initialDelay: 0.05f);
        }

        /// <summary>Plays a crisp staggered pop-in cascade across the visible items of active lists/grids in this modal.</summary>
        public void ReplayListCascade(float initialDelay = 0.0f)
        {
            if (!isActiveAndEnabled || _card == null) return;
            if (_cascadeCoroutine != null)
            {
                StopCoroutine(_cascadeCoroutine);
                ResetActiveCascadeItems();
            }
            _cascadeCoroutine = StartCoroutine(CascadeVisibleListsRoutine(initialDelay));
        }

        private void ResetActiveCascadeItems()
        {
            for (int i = 0; i < _activeCascadeItems.Count; i++)
            {
                RectTransform item = _activeCascadeItems[i];
                if (item == null) continue;
                item.localScale = Vector3.one;
                CanvasGroup cg = item.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
            }
            _activeCascadeItems.Clear();
        }

        private IEnumerator OpenRoutine()
        {
            Vector3 endScale = _targetScale;
            Vector3 startScale = endScale * StartScaleRatio;
            Vector2 endPos = _targetPos;
            Vector2 startPos = endPos + new Vector2(0f, SlideOffsetY);

            _card.localScale = startScale;
            _card.anchoredPosition = startPos;
            _group.alpha = 0f;

            RectTransform headerIcon = FindHeaderIcon(_card);

            float elapsed = 0f;
            while (elapsed < OpenDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(elapsed / OpenDuration);
                float ease = EaseOutBack(k, 2.0f);
                endScale = _targetScale;
                endPos = _targetPos;
                _card.localScale = Vector3.LerpUnclamped(endScale * StartScaleRatio, endScale, ease);
                _card.anchoredPosition = Vector2.LerpUnclamped(endPos + new Vector2(0f, SlideOffsetY), endPos, EaseOutCubic(k));
                _group.alpha = Mathf.Clamp01(k * 2.6f);
                yield return null;
            }

            _card.localScale = _targetScale;
            _card.anchoredPosition = _targetPos;
            _group.alpha = 1f;

            // Playful header sticker icon wiggle right as the card lands.
            if (headerIcon != null)
            {
                float wElapsed = 0f;
                const float wDur = 0.36f;
                while (wElapsed < wDur && headerIcon != null)
                {
                    wElapsed += Time.unscaledDeltaTime;
                    float p = Mathf.Clamp01(wElapsed / wDur);
                    float damp = 1f - p;
                    float angle = Mathf.Sin(p * Mathf.PI * 3.0f) * 14f * damp;
                    float bump = 1f + Mathf.Sin(p * Mathf.PI) * 0.16f;
                    headerIcon.localRotation = Quaternion.Euler(0f, 0f, angle);
                    headerIcon.localScale = Vector3.one * bump;
                    yield return null;
                }
                if (headerIcon != null)
                {
                    headerIcon.localRotation = Quaternion.identity;
                    headerIcon.localScale = Vector3.one;
                }
            }

            _openCoroutine = null;
        }

        private IEnumerator CascadeVisibleListsRoutine(float initialDelay)
        {
            // Wait 1 frame so dynamic Refresh()/SelectTab() row instantiation finishes first.
            yield return null;
            if (initialDelay > 0f)
            {
                float w = 0f;
                while (w < initialDelay) { w += Time.unscaledDeltaTime; yield return null; }
            }

            List<RectTransform> items = CollectAnimatableItems(out bool isGridModal);
            if (items.Count == 0)
            {
                _cascadeCoroutine = null;
                yield break;
            }

            _activeCascadeItems.Clear();
            int maxAnimate = Mathf.Min(items.Count, isGridModal ? 14 : 8);
            var groups = new CanvasGroup[maxAnimate];
            for (int i = 0; i < maxAnimate; i++)
            {
                RectTransform item = items[i];
                if (item == null) continue;
                _activeCascadeItems.Add(item);
                CanvasGroup cg = item.GetComponent<CanvasGroup>();
                if (cg == null) cg = item.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                item.localScale = new Vector3(0.84f, 0.84f, 1f);
                groups[i] = cg;
            }
            // Any items beyond the animated batch appear immediately without holding opacity at 0.
            for (int i = maxAnimate; i < items.Count; i++)
            {
                if (items[i] == null) continue;
                CanvasGroup cg = items[i].GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
                items[i].localScale = Vector3.one;
            }

            float stagger = isGridModal ? 0.024f : 0.032f;
            const float itemDur = 0.21f;
            float totalDur = (maxAnimate - 1) * stagger + itemDur;
            float elapsed = 0f;

            while (elapsed < totalDur)
            {
                elapsed += Time.unscaledDeltaTime;
                for (int i = 0; i < maxAnimate; i++)
                {
                    RectTransform item = items[i];
                    if (item == null) continue;
                    float localT = Mathf.Clamp01((elapsed - i * stagger) / itemDur);
                    if (localT <= 0f) continue;
                    float sc = Mathf.LerpUnclamped(0.84f, 1f, EaseOutBack(localT, 1.95f));
                    item.localScale = new Vector3(sc, sc, 1f);
                    if (groups[i] != null) groups[i].alpha = Mathf.Clamp01(localT * 1.9f);
                }
                yield return null;
            }

            ResetActiveCascadeItems();
            _cascadeCoroutine = null;
        }

        private List<RectTransform> CollectAnimatableItems(out bool isGridModal)
        {
            var result = new List<RectTransform>();
            isGridModal = false;
            if (_card == null) return result;

            ScrollRect[] scrolls = _card.GetComponentsInChildren<ScrollRect>(includeInactive: false);
            for (int s = 0; s < scrolls.Length; s++)
            {
                RectTransform content = scrolls[s].content;
                if (content == null || !content.gameObject.activeInHierarchy) continue;
                for (int i = 0; i < content.childCount; i++)
                {
                    Transform ch = content.GetChild(i);
                    if (ch.gameObject.activeSelf && ch is RectTransform crt)
                        result.Add(crt);
                }
            }

            // Also animate Daily Login cards & Wheel prize tiles in LuckyWheelModal.
            if (result.Count == 0)
            {
                Transform streakRow = _card.Find("LoginStreakBox/LoginDaysRow");
                if (streakRow != null && streakRow.gameObject.activeInHierarchy)
                {
                    isGridModal = true;
                    for (int i = 0; i < streakRow.childCount; i++)
                    {
                        if (streakRow.GetChild(i) is RectTransform drt) result.Add(drt);
                    }
                }

                Transform wheelStage = _card.Find("WheelStage");
                if (wheelStage != null && wheelStage.gameObject.activeInHierarchy && wheelStage is RectTransform wrt)
                {
                    isGridModal = true;
                    result.Add(wrt);
                }
            }

            return result;
        }

        private static RectTransform FindHeaderIcon(RectTransform card)
        {
            if (card == null) return null;
            Transform crest = card.Find("HeroCrestBadge");
            if (crest is RectTransform cRT) return cRT;
            Transform header = card.Find("ModalHeader");
            if (header == null) return null;
            Transform badge = header.Find("HeaderIconBadge");
            if (badge is RectTransform bRT) return bRT;
            Transform ico = header.Find("Icon");
            return ico as RectTransform;
        }

        private static float EaseOutCubic(float k)
        {
            float x = 1f - k;
            return 1f - x * x * x;
        }

        private static float EaseOutBack(float k, float c1 = 1.70158f)
        {
            float c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}
