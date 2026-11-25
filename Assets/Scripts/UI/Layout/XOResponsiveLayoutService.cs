using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Ads;

namespace XOPlayable.UI
{
    /// <summary>
    /// Computes portrait vs landscape canvas reference resolution and responsively positions
    /// header, lobby, battle board, action deck, and active modal cards across device aspect ratios.
    /// </summary>
    public sealed class XOResponsiveLayoutService
    {
        private readonly CanvasScaler _canvasScaler;
        private readonly XOLobbyPresenter _lobby;
        private readonly XOBattlePresenter _battle;
        private readonly RectTransform _sharedHeaderRT;

        private RectTransform[] _modalCardRTs = new RectTransform[0];
        private Vector2[] _modalLandscapeSizes = new Vector2[0];
        private Vector2[] _modalPortraitSizes = new Vector2[0];

        private Vector2Int _lastScreenSize = new Vector2Int(-1, -1);
        private ScreenState _lastScreenState = (ScreenState)(-1);
        private Vector4 _lastSafeInsets = new Vector4(-1f, -1f, -1f, -1f);

        public XOResponsiveLayoutService(
            CanvasScaler canvasScaler,
            RectTransform sharedHeaderRT,
            XOLobbyPresenter lobby,
            XOBattlePresenter battle)
        {
            _canvasScaler = canvasScaler;
            _sharedHeaderRT = sharedHeaderRT;
            _lobby = lobby;
            _battle = battle;
        }

        /// <summary>Registers modal card RectTransforms with distinct Landscape and Mobile Portrait target dimensions.</summary>
        public void RegisterModalCards(params (RectTransform rt, Vector2 landscapeSize, Vector2 portraitSize)[] modals)
        {
            _modalCardRTs = new RectTransform[modals.Length];
            _modalLandscapeSizes = new Vector2[modals.Length];
            _modalPortraitSizes = new Vector2[modals.Length];
            for (int i = 0; i < modals.Length; i++)
            {
                _modalCardRTs[i] = modals[i].rt;
                _modalLandscapeSizes[i] = modals[i].landscapeSize;
                _modalPortraitSizes[i] = modals[i].portraitSize;
            }
        }

        /// <summary>Updates a registered modal card's target dimensions (e.g. compact 2-button vs 4-button Result modal) and re-applies responsive fit immediately.</summary>
        public void UpdateModalTargetSize(RectTransform targetRT, Vector2 landscapeSize, Vector2 portraitSize)
        {
            if (targetRT == null) return;
            for (int i = 0; i < _modalCardRTs.Length; i++)
            {
                if (_modalCardRTs[i] == targetRT)
                {
                    _modalLandscapeSizes[i] = landscapeSize;
                    _modalPortraitSizes[i] = portraitSize;
                    if (_lastScreenSize.x > 0 && _lastScreenSize.y > 0)
                    {
                        LayoutModalsForCurrentViewport();
                    }
                    else
                    {
                        targetRT.sizeDelta = portraitSize;
                    }
                    return;
                }
            }
        }

        private float _cachedRefW = 1080f;
        private float _cachedRefH = 1920f;
        private bool _cachedIsLandscape;
        private float _cachedSafeL;
        private float _cachedSafeR;
        private float _cachedSafeT;
        private float _cachedSafeB;

        private void LayoutModalsForCurrentViewport()
        {
            LayoutModals(_cachedRefW, _cachedRefH, _cachedIsLandscape, _cachedSafeL, _cachedSafeR, _cachedSafeT, _cachedSafeB);
        }

        /// <summary>Applies responsive layout adjustments whenever viewport size or active screen changes.</summary>
        public void UpdateLayout(ScreenState currentScreen, Vector2Int screenOverride, int boardSize, bool force = false)
        {
            int w = (screenOverride.x > 0) ? screenOverride.x : Mathf.Max(320, Screen.width);
            int h = (screenOverride.y > 0) ? screenOverride.y : Mathf.Max(320, Screen.height);
            Vector4 safeNorm = (XOPlayableAdsBridge.Instance != null)
                ? XOPlayableAdsBridge.Instance.GetSafeAreaInsetsNormalized()
                : Vector4.zero;

            bool sameSafe = (safeNorm - _lastSafeInsets).sqrMagnitude < 0.000001f;
            if (!force && _lastScreenSize.x == w && _lastScreenSize.y == h && _lastScreenState == currentScreen && sameSafe)
                return;

            _lastScreenSize = new Vector2Int(w, h);
            _lastScreenState = currentScreen;
            _lastSafeInsets = safeNorm;

            bool isLandscape = w >= h * 1.05f;
            float aspect = w / (float)h;

            if (_canvasScaler != null)
            {
                if (isLandscape)
                {
                    _canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
                    _canvasScaler.matchWidthOrHeight = 1f;
                }
                else
                {
                    _canvasScaler.referenceResolution = new Vector2(1080f, 1920f);
                    // Match full width on all portrait phones (even with browser address bars) so the board uses 100% phone width.
                    _canvasScaler.matchWidthOrHeight = (aspect <= 0.68f) ? 0f : 1f;
                }
            }

            float refW;
            float refH;
            if (isLandscape)
            {
                refW = 1080f * Mathf.Clamp(aspect, 1.05f, 2.2f);
                refH = 1080f;
            }
            else if (aspect <= 0.68f)
            {
                refW = 1080f;
                refH = 1080f / Mathf.Max(0.38f, aspect);
            }
            else
            {
                refW = 1920f * aspect;
                refH = 1920f;
            }

            float safeL = safeNorm.x * refW;
            float safeR = safeNorm.y * refW;
            float safeT = safeNorm.z * refH;
            float safeB = safeNorm.w * refH;

            _cachedRefW = refW;
            _cachedRefH = refH;
            _cachedIsLandscape = isLandscape;
            _cachedSafeL = safeL;
            _cachedSafeR = safeR;
            _cachedSafeT = safeT;
            _cachedSafeB = safeB;

            LayoutHeader(refW, isLandscape, safeL, safeR, safeT);
            _lobby?.ApplyResponsiveLayout(refW, refH, isLandscape, safeL, safeR, safeT, safeB);
            _battle?.ApplyResponsiveLayout(refW, refH, isLandscape, boardSize, safeL, safeR, safeT, safeB);
            LayoutModals(refW, refH, isLandscape, safeL, safeR, safeT, safeB);
        }

        private void LayoutHeader(float refW, bool isLandscape, float safeL, float safeR, float safeT)
        {
            if (_sharedHeaderRT == null) return;
            // Generous mobile-scale top HUD chips with full safe-area awareness, aligned edge-to-edge with content below.
            float safeAreaW = Mathf.Max(320f, refW - safeL - safeR);
            float headerW = isLandscape ? Mathf.Min(1920f, safeAreaW) : Mathf.Min(1080f, safeAreaW);
            _sharedHeaderRT.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            _sharedHeaderRT.anchoredPosition = new Vector2((safeL - safeR) * 0.5f, -safeT - 16f);
            _sharedHeaderRT.sizeDelta = new Vector2(headerW, isLandscape ? 92f : 104f);

            float sideInset = isLandscape ? (headerW >= 1860f ? 90f : 22f) : 14f;
            _lobby?.ApplyHeaderLayout(sideInset, isLandscape);
        }

        private void LayoutModals(float refW, float refH, bool isLandscape, float safeL, float safeR, float safeT, float safeB)
        {
            // Clean floating margins so ambient drop shadow & scrim breathe nicely on BOTH PC & Mobile.
            float marginW = isLandscape ? 72f : 40f;
            float marginH = isLandscape ? 52f : 150f;
            float maxW = Mathf.Max(320f, refW - marginW - safeL - safeR);
            float maxH = Mathf.Max(420f, refH - marginH - safeT - safeB);
            Vector2 centerOffset = new Vector2((safeL - safeR) * 0.5f, (safeB - safeT) * 0.5f);

            for (int i = 0; i < _modalCardRTs.Length; i++)
            {
                RectTransform rt = _modalCardRTs[i];
                if (rt == null) continue;
                Vector2 target = isLandscape ? _modalLandscapeSizes[i] : _modalPortraitSizes[i];

                // Tall Hub sheets stretch gently to available portrait height; compact Dialog cards keep their snug target height!
                bool isTallSheet = target.y >= 1100f;
                float cardW = target.x;
                float cardH = (isLandscape || !isTallSheet)
                    ? target.y
                    : Mathf.Min(target.y, Mathf.Max(target.y * 0.72f, maxH));
                rt.anchoredPosition = centerOffset;
                rt.sizeDelta = new Vector2(cardW, cardH);

                float scale = Mathf.Clamp(
                    Mathf.Min(maxW / Mathf.Max(1f, cardW), maxH / Mathf.Max(1f, cardH)),
                    0.50f,
                    1.0f);
                Vector3 scaleVec = new Vector3(scale, scale, 1f);
                rt.localScale = scaleVec;
                XOModalTracker tracker = rt.parent != null ? rt.parent.GetComponent<XOModalTracker>() : null;
                tracker?.SetResponsiveTarget(scaleVec, centerOffset);
            }
        }
    }
}

