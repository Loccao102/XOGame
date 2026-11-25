using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Full-screen branded initial loading splash shown briefly in Unity Editor / standalone play mode
    /// while WebGL displays the matching HTML preloader. Displays both the Gomoku Tower emblem and myG logo.
    /// </summary>
    public sealed class XOLoadingSplashOverlay : MonoBehaviour
    {
        private CanvasGroup _canvasGroup;
        private RectTransform _fillRT;
        private Text _pctText;
        private RectTransform _emblemRT;

        public static void ShowIfNeeded(Transform canvasTransform, Font font)
        {
#if UNITY_EDITOR || !UNITY_WEBGL
            if (!Application.isPlaying || canvasTransform == null) return;

            GameObject rootObj = XOUIBuilder.CreateUIObject("InitialLoadingSplash", canvasTransform);
            rootObj.transform.SetAsLastSibling();
            XOLoadingSplashOverlay overlay = rootObj.AddComponent<XOLoadingSplashOverlay>();
            overlay.Build(font);
#endif
        }

        private void Build(Font font)
        {
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;

            RectTransform rootRT = GetComponent<RectTransform>();

            Image bgBottom = XOUIBuilder.CreateUIObject("SplashBg", rootRT).AddComponent<Image>();
            bgBottom.color = XOProceduralAssets.Hex("#DCEEFF");

            Image bgTop = XOUIBuilder.CreateUIObject("SplashTopFade", rootRT).AddComponent<Image>();
            bgTop.sprite = XOProceduralAssets.VerticalFadeSprite;
            bgTop.color = XOProceduralAssets.Hex("#FFFDF6");
            bgTop.raycastTarget = false;

            Image bgGrid = XOUIBuilder.CreateUIObject("SplashGrid", rootRT).AddComponent<Image>();
            bgGrid.sprite = XOProceduralAssets.GridTileSprite;
            bgGrid.type = Image.Type.Tiled;
            bgGrid.color = new Color(0.58f, 0.64f, 0.72f, 0.08f);
            bgGrid.raycastTarget = false;

            // Center hero block
            GameObject centerObj = XOUIBuilder.CreateUIObject("SplashCenter", rootRT);
            RectTransform centerRT = centerObj.GetComponent<RectTransform>();
            centerRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            centerRT.anchoredPosition = new Vector2(0f, 44f);
            centerRT.sizeDelta = new Vector2(680f, 520f);

            GameObject emblemObj = XOUIBuilder.CreateUIObject("GameEmblem", centerRT);
            _emblemRT = emblemObj.GetComponent<RectTransform>();
            _emblemRT.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            _emblemRT.anchoredPosition = new Vector2(0f, -92f);
            _emblemRT.sizeDelta = new Vector2(168f, 168f);
            Image emblemBg = emblemObj.AddComponent<Image>();
            emblemBg.sprite = XOProceduralAssets.CardPanelSprite;
            emblemBg.type = Image.Type.Sliced;
            emblemBg.color = XOProceduralAssets.Hex("#D9A773");
            emblemBg.raycastTarget = false;

            Image crown = XOUIBuilder.CreateIconImage(_emblemRT, XOProceduralAssets.IconCrown, new Vector2(0.5f, 1f), new Vector2(0f, 10f), new Vector2(74f, 74f));
            crown.raycastTarget = false;
            XOUIBuilder.CreateIconImage(_emblemRT, XOProceduralAssets.XPieceSprite, new Vector2(0.5f, 0.5f), new Vector2(-32f, -6f), new Vector2(56f, 56f));
            XOUIBuilder.CreateIconImage(_emblemRT, XOProceduralAssets.OPieceSprite, new Vector2(0.5f, 0.5f), new Vector2(32f, -6f), new Vector2(56f, 56f));

            Text title = XOUIBuilder.CreateText(centerRT, font, "Gomoku Tower", 68, FontStyle.Bold, TextAnchor.MiddleCenter);
            title.color = XOProceduralAssets.ColInk;
            title.rectTransform.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            title.rectTransform.anchoredPosition = new Vector2(0f, -228f);
            title.rectTransform.sizeDelta = new Vector2(640f, 88f);

            GameObject subPill = XOUIBuilder.CreateUIObject("SubtitlePill", centerRT);
            RectTransform subRT = subPill.GetComponent<RectTransform>();
            subRT.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            subRT.anchoredPosition = new Vector2(0f, -298f);
            subRT.sizeDelta = new Vector2(390f, 44f);
            Image subBg = subPill.AddComponent<Image>();
            subBg.sprite = XOProceduralAssets.PillSprite;
            subBg.type = Image.Type.Sliced;
            subBg.color = XOUIColors.Sky100;
            subBg.raycastTarget = false;
            Text subTxt = XOUIBuilder.CreateText(subRT, font, "CARO · ROGUELIKE TOWER", 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            subTxt.color = XOUIColors.Sky600;

            // Progress bar track
            GameObject track = XOUIBuilder.CreateUIObject("ProgressTrack", centerRT);
            RectTransform trackRT = track.GetComponent<RectTransform>();
            trackRT.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            trackRT.anchoredPosition = new Vector2(0f, -384f);
            trackRT.sizeDelta = new Vector2(480f, 28f);
            Image trackBg = track.AddComponent<Image>();
            trackBg.sprite = XOProceduralAssets.PillSprite;
            trackBg.type = Image.Type.Sliced;
            trackBg.color = new Color(1f, 1f, 1f, 0.94f);
            trackBg.raycastTarget = false;

            GameObject fill = XOUIBuilder.CreateUIObject("ProgressFill", trackRT);
            _fillRT = fill.GetComponent<RectTransform>();
            _fillRT.anchorMin = new Vector2(0f, 0f);
            _fillRT.anchorMax = new Vector2(0.08f, 1f);
            _fillRT.offsetMin = new Vector2(5f, 5f);
            _fillRT.offsetMax = new Vector2(-5f, -5f);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = XOProceduralAssets.PillSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = XOProceduralAssets.ColMint;
            fillImg.raycastTarget = false;

            _pctText = XOUIBuilder.CreateText(centerRT, font, "Loading... 0%", 24, FontStyle.Bold, TextAnchor.MiddleCenter);
            _pctText.color = XOUIColors.Slate600;
            _pctText.rectTransform.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            _pctText.rectTransform.anchoredPosition = new Vector2(0f, -430f);
            _pctText.rectTransform.sizeDelta = new Vector2(360f, 36f);

            // Bottom studio branding (myG)
            GameObject footer = XOUIBuilder.CreateUIObject("MyGFooter", rootRT);
            RectTransform fRT = footer.GetComponent<RectTransform>();
            fRT.SetAnchor(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            fRT.anchoredPosition = new Vector2(0f, 88f);
            fRT.sizeDelta = new Vector2(320f, 108f);

            Text presented = XOUIBuilder.CreateText(fRT, font, "POWERED BY", 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            presented.color = XOProceduralAssets.ColMuted;
            presented.rectTransform.SetAnchor(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            presented.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            presented.rectTransform.sizeDelta = new Vector2(240f, 26f);

            GameObject pill = XOUIBuilder.CreateUIObject("MyGPill", fRT);
            RectTransform pillRT = pill.GetComponent<RectTransform>();
            pillRT.SetAnchor(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            pillRT.anchoredPosition = new Vector2(0f, 36f);
            pillRT.sizeDelta = new Vector2(240f, 68f);
            Image pillBg = pill.AddComponent<Image>();
            pillBg.sprite = XOProceduralAssets.PillSprite;
            pillBg.type = Image.Type.Sliced;
            pillBg.color = new Color(1f, 1f, 1f, 0.96f);
            pillBg.raycastTarget = false;

            Sprite mygSprite = XOProceduralAssets.LogoMyG;
            if (mygSprite != null)
            {
                Image logo = XOUIBuilder.CreateUIObject("MyGLogo", pillRT).AddComponent<Image>();
                logo.sprite = mygSprite;
                logo.preserveAspect = true;
                logo.raycastTarget = false;
                RectTransform lRT = logo.rectTransform;
                lRT.anchorMin = new Vector2(0.14f, 0.16f);
                lRT.anchorMax = new Vector2(0.86f, 0.84f);
                lRT.offsetMin = Vector2.zero;
                lRT.offsetMax = Vector2.zero;
            }
            else
            {
                Text fallback = XOUIBuilder.CreateText(pillRT, font, "myG", 34, FontStyle.Bold, TextAnchor.MiddleCenter);
                fallback.color = XOProceduralAssets.Hex("#4FA638");
            }

            StartCoroutine(RunSplashRoutine());
        }

        private IEnumerator RunSplashRoutine()
        {
            const float loadDuration = 0.35f;
            float elapsed = 0f;
            while (elapsed < loadDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / loadDuration);
                float eased = 1f - Mathf.Pow(1f - t, 2.2f);
                if (_fillRT != null)
                {
                    _fillRT.anchorMax = new Vector2(Mathf.Lerp(0.08f, 1f, eased), 1f);
                }
                if (_pctText != null)
                {
                    int pct = Mathf.RoundToInt(eased * 100f);
                    _pctText.text = pct >= 95 ? $"Ready! {pct}%" : $"Loading... {pct}%";
                }
                if (_emblemRT != null)
                {
                    _emblemRT.anchoredPosition = new Vector2(0f, -92f + Mathf.Sin(elapsed * 4.5f) * 6f);
                }
                yield return null;
            }

            const float fadeDuration = 0.15f;
            elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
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
