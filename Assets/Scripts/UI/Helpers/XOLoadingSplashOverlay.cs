using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Full-screen minimalist white myG loading splash shown briefly on native mobile (Android/iOS)
    /// and Editor PlayMode startup before entering the Lobby, matched 1:1 to the WebGL HTML preloader.
    /// </summary>
    public sealed class XOLoadingSplashOverlay : MonoBehaviour
    {
        private CanvasGroup _canvasGroup;
        private RectTransform _fillRT;
        private Text _pctText;

        public static void ShowIfNeeded(Transform canvasTransform, Font font)
        {
#if !UNITY_WEBGL
            if (!Application.isPlaying || canvasTransform == null) return;

            GameObject rootObj = XOUIBuilder.CreateUIObject("InitialLoadingSplash", canvasTransform);
            rootObj.transform.SetAsLastSibling();
            XOLoadingSplashOverlay overlay = rootObj.AddComponent<XOLoadingSplashOverlay>();
            overlay.Build(font);
#endif
        }

        private void Start()
        {
            StartCoroutine(RunSplashRoutine());
        }

        private void Build(Font font)
        {
            Canvas overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 999;
            gameObject.AddComponent<GraphicRaycaster>();

            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;

            RectTransform rootRT = GetComponent<RectTransform>();

            Image bgWhite = XOUIBuilder.CreateUIObject("SplashBg", rootRT).AddComponent<Image>();
            bgWhite.color = Color.white;
            bgWhite.raycastTarget = true;

            // Centered minimalist myG stack matching WebGL .myg-loader-stack proportions (1080x1920 reference)
            GameObject centerObj = XOUIBuilder.CreateUIObject("SplashCenter", rootRT);
            RectTransform centerRT = centerObj.GetComponent<RectTransform>();
            centerRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            centerRT.anchoredPosition = Vector2.zero;
            centerRT.sizeDelta = new Vector2(680f, 320f);

            Sprite mygSprite = XOProceduralAssets.LogoMyG;
            if (mygSprite != null)
            {
                GameObject logoObj = XOUIBuilder.CreateUIObject("MyGLogo", centerRT);
                RectTransform logoRT = logoObj.GetComponent<RectTransform>();
                logoRT.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
                logoRT.anchoredPosition = new Vector2(0f, -68f);
                logoRT.sizeDelta = new Vector2(454f, 136f);
                Image logoImg = logoObj.AddComponent<Image>();
                logoImg.sprite = mygSprite;
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;
            }
            else
            {
                Text fallback = XOUIBuilder.CreateText(centerRT, font, "myG", 88, FontStyle.Bold, TextAnchor.MiddleCenter);
                fallback.color = XOProceduralAssets.Hex("#4FA638");
                fallback.rectTransform.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
                fallback.rectTransform.anchoredPosition = new Vector2(0f, -68f);
                fallback.rectTransform.sizeDelta = new Vector2(454f, 136f);
            }

            // Slender rounded progress bar track (#EAECEF) matching WebGL 56vw width
            GameObject track = XOUIBuilder.CreateUIObject("ProgressTrack", centerRT);
            RectTransform trackRT = track.GetComponent<RectTransform>();
            trackRT.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            trackRT.anchoredPosition = new Vector2(0f, -204f);
            trackRT.sizeDelta = new Vector2(605f, 24f);
            Image trackBg = track.AddComponent<Image>();
            trackBg.sprite = XOProceduralAssets.PillSprite;
            trackBg.type = Image.Type.Sliced;
            trackBg.color = XOProceduralAssets.Hex("#EAECEF");
            trackBg.raycastTarget = false;

            GameObject fill = XOUIBuilder.CreateUIObject("ProgressFill", trackRT);
            _fillRT = fill.GetComponent<RectTransform>();
            _fillRT.anchorMin = new Vector2(0f, 0f);
            _fillRT.anchorMax = new Vector2(0.04f, 1f);
            _fillRT.offsetMin = Vector2.zero;
            _fillRT.offsetMax = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = XOProceduralAssets.PillSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = XOProceduralAssets.Hex("#55B540");
            fillImg.raycastTarget = false;

            _pctText = XOUIBuilder.CreateText(centerRT, font, "0%", 36, FontStyle.Normal, TextAnchor.MiddleCenter);
            _pctText.color = XOProceduralAssets.Hex("#4FA638");
            _pctText.rectTransform.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            _pctText.rectTransform.anchoredPosition = new Vector2(0f, -262f);
            _pctText.rectTransform.sizeDelta = new Vector2(240f, 44f);
        }

        private IEnumerator RunSplashRoutine()
        {
            // Wait two frames so Android cold-start SurfaceView & first-frame spike settle at 0%.
            yield return null;
            yield return null;

            const float loadDuration = 0.95f;
            float elapsed = 0f;
            while (elapsed < loadDuration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / loadDuration);
                float eased = 1f - Mathf.Pow(1f - t, 2.2f);
                if (_fillRT != null)
                {
                    _fillRT.anchorMax = new Vector2(Mathf.Lerp(0.04f, 1f, eased), 1f);
                }
                if (_pctText != null)
                {
                    int pct = Mathf.RoundToInt(eased * 100f);
                    _pctText.text = $"{pct}%";
                }
                yield return null;
            }

            if (_fillRT != null) _fillRT.anchorMax = new Vector2(1f, 1f);
            if (_pctText != null) _pctText.text = "100%";

            const float holdDuration = 0.10f;
            elapsed = 0f;
            while (elapsed < holdDuration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                yield return null;
            }

            const float fadeDuration = 0.15f;
            elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (_canvasGroup != null)
                {
                    _canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeDuration);
                }
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
