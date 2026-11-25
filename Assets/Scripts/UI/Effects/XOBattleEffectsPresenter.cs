using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Handles in-battle UI effects: Bot Chat Bubble, Tactical Callout Banners, Cell VFX Bursts,
    /// Victory Confetti, Board Shake, and Win Strike Line overlay.
    /// </summary>
    public sealed class XOBattleEffectsPresenter
    {
        private readonly MonoBehaviour _host;
        private readonly Font _font;
        private readonly RectTransform _fxOverlayRT;
        private readonly Func<int, int, XOCellView> _getCellView;
        private readonly Action<string> _playSfx;

        private RectTransform _boardOuterFrameRT;
        private RectTransform _boardGridRT;
        private Image _winStrikeLineImg;
        private Vector2 _shakeOrigin;
        private bool _isShaking;
        private readonly Vector3[] _corners = new Vector3[4];

        public GameObject BotChatBubbleObj { get; private set; }
        private Text _botChatText;
        private Coroutine _botChatCoroutine;

        private readonly List<GameObject> _activeTransientFx = new List<GameObject>();
        private Func<CaroRelicType, RectTransform> _getRelicChipRT;
        private Func<RectTransform> _getCoinChipRT;
        private Coroutine _hitStopCoroutine;
        private GameObject _activeTopBannerObj;
        private Coroutine _activeTopBannerCoroutine;
        private CanvasGroup _botChatCanvasGroup;
        private Image _botChatAccentImg;

        public XOBattleEffectsPresenter(
            MonoBehaviour host,
            Font font,
            RectTransform fxOverlayRT,
            Func<int, int, XOCellView> getCellView,
            Action<string> playSfx)
        {
            _host = host;
            _font = font;
            _fxOverlayRT = fxOverlayRT;
            _getCellView = getCellView;
            _playSfx = playSfx;
        }

        /// <summary>Binds live HUD anchor lookups so Relic Beams launch from equipped Relic chips and Coins fly to the top-left Coin chip.</summary>
        public void BindHudAnchors(Func<CaroRelicType, RectTransform> getRelicChipRT, Func<RectTransform> getCoinChipRT)
        {
            _getRelicChipRT = getRelicChipRT;
            _getCoinChipRT = getCoinChipRT;
        }

        /// <summary>Attaches board transform references and builds overlay visuals (win strike line &amp; bot chat bubble).</summary>
        public void BindBoardVisuals(RectTransform boardOuterFrameRT, RectTransform boardGridRT)
        {
            _boardOuterFrameRT = boardOuterFrameRT;
            _boardGridRT = boardGridRT;

            if (_winStrikeLineImg == null && boardGridRT != null)
            {
                GameObject strikeObj = XOUIBuilder.CreateUIObject("WinStrikeLine", boardGridRT);
                RectTransform sRT = strikeObj.GetComponent<RectTransform>();
                sRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                _winStrikeLineImg = strikeObj.AddComponent<Image>();
                _winStrikeLineImg.sprite = XOProceduralAssets.PillSprite;
                _winStrikeLineImg.type = Image.Type.Sliced;
                _winStrikeLineImg.color = XOUIColors.Amber400;
                _winStrikeLineImg.raycastTarget = false;
                // The grid layout group would otherwise treat the line as one more cell and reposition it.
                strikeObj.AddComponent<LayoutElement>().ignoreLayout = true;
                strikeObj.SetActive(false);
            }

            if (BotChatBubbleObj == null && _fxOverlayRT != null)
            {
                BotChatBubbleObj = XOUIBuilder.CreateUIObject("BotChatBubble", _fxOverlayRT);
                RectTransform bRT = BotChatBubbleObj.GetComponent<RectTransform>();
                bRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                bRT.anchoredPosition = new Vector2(0f, -158f);
                bRT.sizeDelta = new Vector2(960f, 84f);

                _botChatCanvasGroup = BotChatBubbleObj.AddComponent<CanvasGroup>();
                _botChatCanvasGroup.blocksRaycasts = false;
                _botChatCanvasGroup.interactable = false;

                Image borderBg = BotChatBubbleObj.AddComponent<Image>();
                borderBg.sprite = XOProceduralAssets.ModalCardSprite;
                borderBg.type = Image.Type.Sliced;
                borderBg.color = XOProceduralAssets.WithAlpha(XOUIColors.Slate600, 0.94f);
                borderBg.raycastTarget = false;

                Shadow cardShadow = BotChatBubbleObj.AddComponent<Shadow>();
                cardShadow.effectColor = new Color(0.05f, 0.08f, 0.16f, 0.24f);
                cardShadow.effectDistance = new Vector2(0f, -4f);

                GameObject innerObj = XOUIBuilder.CreateUIObject("InnerCard", bRT);
                RectTransform innerRT = innerObj.GetComponent<RectTransform>();
                innerRT.anchorMin = Vector2.zero;
                innerRT.anchorMax = Vector2.one;
                innerRT.offsetMin = new Vector2(3f, 3f);
                innerRT.offsetMax = new Vector2(-3f, -3f);

                Image innerBg = innerObj.AddComponent<Image>();
                innerBg.sprite = XOProceduralAssets.ModalCardSprite;
                innerBg.type = Image.Type.Sliced;
                innerBg.color = new Color(0.995f, 0.992f, 0.98f, 0.99f);
                innerBg.raycastTarget = false;

                GameObject barObj = XOUIBuilder.CreateUIObject("AccentBar", innerRT);
                RectTransform barRT = barObj.GetComponent<RectTransform>();
                barRT.anchorMin = new Vector2(0f, 0f);
                barRT.anchorMax = new Vector2(0f, 1f);
                barRT.offsetMin = new Vector2(12f, 14f);
                barRT.offsetMax = new Vector2(20f, -14f);
                _botChatAccentImg = barObj.AddComponent<Image>();
                _botChatAccentImg.color = XOProceduralAssets.ColCoral;
                _botChatAccentImg.raycastTarget = false;

                _botChatText = XOUIBuilder.CreateText(innerRT, _font, "", 38, FontStyle.Normal, TextAnchor.MiddleLeft);
                _botChatText.color = XOProceduralAssets.ColInk;
                _botChatText.supportRichText = true;
                _botChatText.resizeTextForBestFit = true;
                _botChatText.resizeTextMinSize = 26;
                _botChatText.resizeTextMaxSize = 38;
                _botChatText.horizontalOverflow = HorizontalWrapMode.Wrap;
                _botChatText.verticalOverflow = VerticalWrapMode.Truncate;
                _botChatText.rectTransform.offsetMin = new Vector2(36f, 6f);
                _botChatText.rectTransform.offsetMax = new Vector2(-22f, -6f);
                BotChatBubbleObj.SetActive(false);
            }
        }

        public void HideWinStrikeLine()
        {
            if (_winStrikeLineImg != null) _winStrikeLineImg.gameObject.SetActive(false);
        }

        public void HideBotChatBubble()
        {
            if (BotChatBubbleObj != null) BotChatBubbleObj.SetActive(false);
        }

        /// <summary>Clears any transient confetti/banners/particles and stops active effect coroutines cleanly.</summary>
        public void ClearTransientEffects()
        {
            if (_hitStopCoroutine != null)
            {
                _host.StopCoroutine(_hitStopCoroutine);
                _hitStopCoroutine = null;
            }
            if (_activeTopBannerCoroutine != null)
            {
                _host.StopCoroutine(_activeTopBannerCoroutine);
                _activeTopBannerCoroutine = null;
            }
            _activeTopBannerObj = null;
            if (_botChatCoroutine != null)
            {
                _host.StopCoroutine(_botChatCoroutine);
                _botChatCoroutine = null;
            }
            HideBotChatBubble();
            Time.timeScale = 1f;
            HideWinStrikeLine();
            for (int i = _activeTransientFx.Count - 1; i >= 0; i--)
            {
                if (_activeTransientFx[i] != null) UnityEngine.Object.Destroy(_activeTransientFx[i]);
            }
            _activeTransientFx.Clear();
            StopShake();
        }

        private void DismissActiveTopBanner()
        {
            if (_activeTopBannerCoroutine != null)
            {
                if (_host != null) _host.StopCoroutine(_activeTopBannerCoroutine);
                _activeTopBannerCoroutine = null;
            }
            if (_activeTopBannerObj != null)
            {
                _activeTransientFx.Remove(_activeTopBannerObj);
                UnityEngine.Object.Destroy(_activeTopBannerObj);
                _activeTopBannerObj = null;
            }
        }

        private float GetBoardScale()
        {
            return (_boardOuterFrameRT != null && _boardOuterFrameRT.parent != null)
                ? Mathf.Clamp(Mathf.Abs(_boardOuterFrameRT.parent.localScale.x), 0.55f, 1.05f)
                : 1f;
        }

        private bool IsLandscapeOverlay()
        {
            return _fxOverlayRT != null && _fxOverlayRT.rect.width > _fxOverlayRT.rect.height;
        }

        private Vector2 PositionTopToastBanner(RectTransform rt, float width, float height)
        {
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.sizeDelta = new Vector2(width, height);
            float s = GetBoardScale();
            rt.localScale = new Vector3(s, s, 1f);

            float halfOverlayH = _fxOverlayRT.rect.height * 0.5f;
            float halfScaledH = height * 0.5f * s;

            if (IsLandscapeOverlay())
            {
                float y = halfOverlayH - halfScaledH - 12f;
                rt.anchoredPosition = new Vector2(0f, y);
            }
            else
            {
                Vector3 localTop = _fxOverlayRT.InverseTransformPoint(BoardAnchorWorld(1));
                float targetY = localTop.y + halfScaledH + 10f * s;
                float maxY = halfOverlayH - halfScaledH - 116f;
                float minY = -halfOverlayH + halfScaledH + 20f;
                rt.anchoredPosition = new Vector2(localTop.x, Mathf.Clamp(targetY, minY, maxY));
            }
            return rt.anchoredPosition;
        }

        private void StopShake()
        {
            if (_isShaking && _boardOuterFrameRT != null) _boardOuterFrameRT.anchoredPosition = _shakeOrigin;
            _isShaking = false;
        }

        /// <summary>World position of the board's top-centre, bottom-centre or centre. Effects anchor to the board, so they follow it in any layout.</summary>
        private Vector3 BoardAnchorWorld(int edge)
        {
            if (_boardOuterFrameRT == null) return _fxOverlayRT != null ? _fxOverlayRT.position : Vector3.zero;
            _boardOuterFrameRT.GetWorldCorners(_corners); // 0 BL, 1 TL, 2 TR, 3 BR
            switch (edge)
            {
                case 1: return (_corners[1] + _corners[2]) * 0.5f;
                case -1: return (_corners[0] + _corners[3]) * 0.5f;
                default: return (_corners[0] + _corners[2]) * 0.5f;
            }
        }

        /// <summary>Displays a timed AI/Boss speech bubble cleanly outside the playable board.</summary>
        public void ShowBotReactionBubble(string message)
        {
            if (BotChatBubbleObj == null || _botChatText == null || _fxOverlayRT == null || string.IsNullOrEmpty(message)) return;

            string formatted = message;
            if (message.IndexOf('<') < 0)
            {
                int sep = message.IndexOf(": ", StringComparison.Ordinal);
                if (sep > 0 && sep + 2 < message.Length)
                {
                    formatted = $"<color=#BE123C>{message.Substring(0, sep + 1)}</color> {message.Substring(sep + 2)}";
                }
            }
            _botChatText.text = formatted;
            if (_botChatAccentImg != null) _botChatAccentImg.color = XOProceduralAssets.ColCoral;
            if (_botChatCanvasGroup != null) _botChatCanvasGroup.alpha = 1f;

            BotChatBubbleObj.transform.SetAsLastSibling();
            BotChatBubbleObj.SetActive(true);
            RectTransform bRT = BotChatBubbleObj.GetComponent<RectTransform>();
            float s = GetBoardScale();
            bRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            bRT.localScale = new Vector3(s, s, 1f);

            float halfH = _fxOverlayRT.rect.height * 0.5f;
            bool isLandscape = IsLandscapeOverlay();
            if (_botChatText != null)
            {
                int chatFont = isLandscape ? 26 : 38;
                _botChatText.fontSize = chatFont;
                _botChatText.resizeTextMinSize = isLandscape ? 19 : 26;
                _botChatText.resizeTextMaxSize = chatFont;
            }
            if (isLandscape)
            {
                bRT.sizeDelta = new Vector2(780f, 84f);
                float halfScaledH = 84f * 0.5f * s;
                if (_boardOuterFrameRT != null && _boardOuterFrameRT.parent != null)
                {
                    Vector3 localPos = _fxOverlayRT.InverseTransformPoint(_boardOuterFrameRT.parent.TransformPoint(new Vector3(475f, -492f, 0f)));
                    localPos.y = Mathf.Clamp(localPos.y, -halfH + halfScaledH + 10f, halfH - halfScaledH - 10f);
                    bRT.anchoredPosition = new Vector2(localPos.x, localPos.y);
                }
                else
                {
                    bRT.anchoredPosition = new Vector2(_fxOverlayRT.rect.width * 0.24f, -halfH + halfScaledH + 14f);
                }
            }
            else
            {
                bRT.sizeDelta = new Vector2(1052f, 108f);
                Vector3 localBot = _fxOverlayRT.InverseTransformPoint(BoardAnchorWorld(-1));
                float halfScaledH = 108f * 0.5f * s;
                float targetY = localBot.y - halfScaledH - 14f * s;
                float minY = -halfH + halfScaledH + 14f;
                bRT.anchoredPosition = new Vector2(localBot.x, Mathf.Max(targetY, minY));
            }

            _playSfx?.Invoke("bot_chat");
            if (_botChatCoroutine != null) _host.StopCoroutine(_botChatCoroutine);
            _botChatCoroutine = _host.StartCoroutine(AnimateAndHideBubbleRoutine(bRT, bRT.localScale, 3.6f));
        }

        /// <summary>Spawns an animated high-contrast callout banner cleanly above the board without covering playable cells.</summary>
        public void SpawnTacticalCalloutBanner(string title, string subtitle, Color accentColor)
        {
            if (_fxOverlayRT == null) return;
            DismissActiveTopBanner();

            bool isLandscape = IsLandscapeOverlay();
            float w = isLandscape ? 880f : 1040f;
            float h = isLandscape ? 108f : 134f;

            GameObject bannerObj = XOUIBuilder.CreateUIObject("CalloutBanner", _fxOverlayRT);
            _activeTransientFx.Add(bannerObj);
            _activeTopBannerObj = bannerObj;
            RectTransform rt = bannerObj.GetComponent<RectTransform>();
            PositionTopToastBanner(rt, w, h);

            CanvasGroup cg = bannerObj.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            Image borderBg = bannerObj.AddComponent<Image>();
            borderBg.sprite = XOProceduralAssets.ModalCardSprite;
            borderBg.type = Image.Type.Sliced;
            borderBg.color = Color.Lerp(accentColor, Color.white, 0.12f);
            borderBg.raycastTarget = false;

            Shadow cardShadow = bannerObj.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0.05f, 0.08f, 0.16f, 0.30f);
            cardShadow.effectDistance = new Vector2(0f, -5f);

            GameObject innerObj = XOUIBuilder.CreateUIObject("InnerCard", rt);
            RectTransform innerRT = innerObj.GetComponent<RectTransform>();
            innerRT.anchorMin = Vector2.zero;
            innerRT.anchorMax = Vector2.one;
            innerRT.offsetMin = new Vector2(3.5f, 3.5f);
            innerRT.offsetMax = new Vector2(-3.5f, -3.5f);

            Image innerBg = innerObj.AddComponent<Image>();
            innerBg.sprite = XOProceduralAssets.ModalCardSprite;
            innerBg.type = Image.Type.Sliced;
            innerBg.color = Color.Lerp(new Color(0.09f, 0.13f, 0.22f, 0.97f), accentColor, 0.14f);
            innerBg.raycastTarget = false;

            GameObject barObj = XOUIBuilder.CreateUIObject("AccentBar", innerRT);
            RectTransform barRT = barObj.GetComponent<RectTransform>();
            barRT.anchorMin = new Vector2(0f, 0f);
            barRT.anchorMax = new Vector2(0f, 1f);
            barRT.offsetMin = new Vector2(12f, 14f);
            barRT.offsetMax = new Vector2(20f, -14f);
            Image barImg = barObj.AddComponent<Image>();
            barImg.color = Color.Lerp(accentColor, Color.white, 0.18f);
            barImg.raycastTarget = false;

            int titleFont = isLandscape ? 30 : 40;
            Text tTitle = XOUIBuilder.CreateText(innerRT, _font, title, titleFont, FontStyle.Normal, TextAnchor.MiddleCenter);
            tTitle.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            tTitle.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            tTitle.rectTransform.offsetMin = new Vector2(34f, 0f);
            tTitle.rectTransform.offsetMax = new Vector2(-26f, 0f);
            tTitle.resizeTextForBestFit = true;
            tTitle.resizeTextMinSize = isLandscape ? 21 : 28;
            tTitle.resizeTextMaxSize = titleFont;
            tTitle.color = Color.Lerp(accentColor, Color.white, 0.65f);
            tTitle.raycastTarget = false;
            Shadow titleSh = tTitle.gameObject.AddComponent<Shadow>();
            titleSh.effectColor = new Color(0.04f, 0.06f, 0.12f, 0.45f);
            titleSh.effectDistance = new Vector2(0f, -1.5f);

            int subFont = isLandscape ? 23 : 32;
            Text tSub = XOUIBuilder.CreateText(innerRT, _font, subtitle, subFont, FontStyle.Normal, TextAnchor.MiddleCenter);
            tSub.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            tSub.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            tSub.rectTransform.offsetMin = new Vector2(34f, 0f);
            tSub.rectTransform.offsetMax = new Vector2(-26f, 0f);
            tSub.resizeTextForBestFit = true;
            tSub.resizeTextMinSize = isLandscape ? 17 : 22;
            tSub.resizeTextMaxSize = subFont;
            tSub.color = XOUIColors.Slate100;
            tSub.raycastTarget = false;

            _activeTopBannerCoroutine = _host.StartCoroutine(AnimateTopBannerRoutine(bannerObj, rt, cg, rt.localScale, 1.85f));
        }

        /// <summary>Spawns an expanding shockwave ring + radial spark burst when a piece is placed on a cell.</summary>
        public void SpawnMoveImpactRipple(int row, int col, CellPiece piece, bool isBigImpact = false)
        {
            if (_fxOverlayRT == null || _getCellView == null) return;
            XOCellView cellView = _getCellView(row, col);
            if (cellView == null) return;

            Color primary = isBigImpact
                ? XOUIColors.Amber400
                : (piece == CellPiece.X ? XOUIColors.Sky400 : XOUIColors.Rose400);

            Vector3 worldPos = cellView.transform.position;
            RectTransform cellRT = cellView.GetComponent<RectTransform>();
            float baseSize = (cellRT != null && cellRT.rect.width > 10f) ? cellRT.rect.width : 64f;

            GameObject ring = XOUIBuilder.CreateUIObject("ImpactRing", _fxOverlayRT);
            _activeTransientFx.Add(ring);
            RectTransform rRT = ring.GetComponent<RectTransform>();
            rRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rRT.position = worldPos;
            rRT.sizeDelta = new Vector2(baseSize, baseSize);

            Image rImg = ring.AddComponent<Image>();
            rImg.sprite = XOProceduralAssets.HintTargetSprite;
            rImg.color = primary;
            rImg.raycastTarget = false;

            _host.StartCoroutine(AnimateRippleRingRoutine(ring, rRT, rImg, isBigImpact ? 2.1f : 1.65f, isBigImpact ? 0.42f : 0.30f));
            SpawnCellVFXBurst(row, col, primary, Color.white, isBigImpact ? 14 : 8);
        }

        /// <summary>Spawns a floating score/bonus text popup rising from a specific board cell.</summary>
        public void SpawnFloatingCellText(int row, int col, string text, Color color)
        {
            if (_fxOverlayRT == null || _getCellView == null || string.IsNullOrEmpty(text)) return;
            XOCellView cellView = _getCellView(row, col);
            if (cellView == null) return;

            GameObject popObj = XOUIBuilder.CreateUIObject("FloatingCellPopup", _fxOverlayRT);
            _activeTransientFx.Add(popObj);
            RectTransform rt = popObj.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.position = cellView.transform.position;
            rt.sizeDelta = new Vector2(220f, 44f);

            CanvasGroup cg = popObj.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            Image pillBg = popObj.AddComponent<Image>();
            pillBg.sprite = XOProceduralAssets.PillSprite;
            pillBg.type = Image.Type.Sliced;
            pillBg.color = color;
            pillBg.raycastTarget = false;

            Text lbl = XOUIBuilder.CreateText(rt, _font, text, 19, FontStyle.Normal, TextAnchor.MiddleCenter);
            lbl.color = Color.white;
            lbl.raycastTarget = false;

            _host.StartCoroutine(AnimateBannerRoutine(popObj, rt, pillBg, 0.95f));
        }

        /// <summary>Spawns radial UGUI particle dots centered on a specific grid cell.</summary>
        public void SpawnCellVFXBurst(int row, int col, Color primary, Color secondary, int particleCount = 14)
        {
            if (_fxOverlayRT == null || _getCellView == null) return;
            XOCellView cellView = _getCellView(row, col);
            if (cellView == null) return;

            Vector3 worldPos = cellView.transform.position;
            for (int i = 0; i < particleCount; i++)
            {
                GameObject dot = XOUIBuilder.CreateUIObject("FxDot", _fxOverlayRT);
                _activeTransientFx.Add(dot);
                RectTransform dRT = dot.GetComponent<RectTransform>();
                dRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                dRT.position = worldPos;
                float size = UnityEngine.Random.Range(10f, 20f);
                dRT.sizeDelta = new Vector2(size, size);

                Image img = dot.AddComponent<Image>();
                img.sprite = XOProceduralAssets.CircleSprite;
                img.color = (i % 2 == 0) ? primary : secondary;
                img.raycastTarget = false;

                float angle = (i / (float)Mathf.Max(1, particleCount)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.25f, 0.25f);
                float speed = UnityEngine.Random.Range(110f, 260f);
                Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                _host.StartCoroutine(AnimateParticleRoutine(dot, dRT, img, velocity, 0.55f, hasGravity: false));
            }
        }

        /// <summary>Launches multi-color victory confetti particles across the play area.</summary>
        public void SpawnVictoryConfettiBurst()
        {
            if (_fxOverlayRT == null) return;

            Color[] palette =
            {
                XOProceduralAssets.ColMint,
                XOProceduralAssets.ColSky,
                XOProceduralAssets.ColSun,
                XOProceduralAssets.ColCoral,
                XOProceduralAssets.ColLilac
            };

            for (int i = 0; i < 40; i++)
            {
                GameObject piece = XOUIBuilder.CreateUIObject("Confetti", _fxOverlayRT);
                _activeTransientFx.Add(piece);
                RectTransform pRT = piece.GetComponent<RectTransform>();
                pRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                pRT.position = BoardAnchorWorld(0);
                pRT.anchoredPosition += new Vector2(UnityEngine.Random.Range(-240f, 240f), UnityEngine.Random.Range(-60f, 160f));
                pRT.sizeDelta = new Vector2(UnityEngine.Random.Range(12f, 20f), UnityEngine.Random.Range(8f, 14f));
                pRT.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

                Image img = piece.AddComponent<Image>();
                img.sprite = XOProceduralAssets.RoundedRectSprite;
                img.color = palette[i % palette.Length];
                img.raycastTarget = false;

                Vector2 velocity = new Vector2(UnityEngine.Random.Range(-320f, 320f), UnityEngine.Random.Range(180f, 460f));
                _host.StartCoroutine(AnimateParticleRoutine(piece, pRT, img, velocity, 1.35f, hasGravity: true));
            }
        }

        /// <summary>Starts a damped board-frame shake coroutine.</summary>
        public void ShakeBoard(float duration = 0.32f, float magnitude = 10f)
        {
            if (_boardOuterFrameRT != null)
            {
                _host.StartCoroutine(ShakeBoardRoutine(duration, magnitude));
            }
        }

        /// <summary>Draws the golden strike-through line across the engine's winning sequence if at least 2 cells exist.</summary>
        public void DrawWinStrikeLineIfApplicable(XOCaroEngine engine)
        {
            if (_winStrikeLineImg == null || engine == null || engine.WinningCells == null || engine.WinningCells.Count < 2)
            {
                HideWinStrikeLine();
                return;
            }

            XOCellPos startPos = engine.WinningCells[0];
            XOCellPos endPos = engine.WinningCells[engine.WinningCells.Count - 1];
            XOCellView startView = _getCellView?.Invoke(startPos.x, startPos.y);
            XOCellView endView = _getCellView?.Invoke(endPos.x, endPos.y);
            if (startView == null || endView == null) return;

            Canvas.ForceUpdateCanvases();
            RectTransform startRT = startView.GetComponent<RectTransform>();
            RectTransform endRT = endView.GetComponent<RectTransform>();

            // Cells are placed by a layout group (top-left anchored), so measure in the grid's own local space via world positions.
            Vector2 a = _boardGridRT.InverseTransformPoint(startRT.position);
            Vector2 b = _boardGridRT.InverseTransformPoint(endRT.position);
            Vector2 delta = b - a;
            float thickness = Mathf.Clamp(startRT.rect.width * 0.2f, 8f, 22f);
            float dist = delta.magnitude + startRT.rect.width * 0.6f;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            RectTransform sRT = _winStrikeLineImg.rectTransform;
            sRT.anchoredPosition = (a + b) * 0.5f;
            sRT.sizeDelta = new Vector2(dist, thickness);
            sRT.localRotation = Quaternion.Euler(0f, 0f, angle);
            _winStrikeLineImg.color = (engine.State == MatchState.XWon)
                ? XOUIColors.Sky400
                : XOUIColors.Rose400;
            _winStrikeLineImg.transform.SetAsLastSibling();
            _winStrikeLineImg.gameObject.SetActive(true);
            _host.StartCoroutine(AnimateWinLineSweepRoutine(sRT, dist, thickness, engine.WinningCells, _winStrikeLineImg.color));
        }

        // ==================== EXPLOSIVE RELIC & BOSS CINEMATIC VFX ====================

        /// <summary>Balatro-style Relic activation: pops the Relic chip on the bar, launches a glowing Energy Beam to (row,col), and detonates impact FX!</summary>
        public void SpawnRelicActivationChain(CaroRelicType relic, int row, int col, string badgeText, Color accent, int comboIndex = 0)
        {
            if (_fxOverlayRT == null) return;
            int pingIdx = Mathf.Clamp(comboIndex + 1, 1, 4);
            _playSfx?.Invoke($"relic_ping_{pingIdx}");

            RectTransform chipRT = _getRelicChipRT?.Invoke(relic);
            if (chipRT != null && chipRT.gameObject.activeInHierarchy)
            {
                _host.StartCoroutine(PopRelicChipRoutine(chipRT));
                if (!string.IsNullOrEmpty(badgeText))
                    SpawnFloatingWorldText(chipRT.position + new Vector3(0f, 34f, 0f), badgeText, accent);
            }

            XOCellView targetCell = _getCellView?.Invoke(row, col);
            Vector3 startWorld = (chipRT != null && chipRT.gameObject.activeInHierarchy) ? chipRT.position : BoardAnchorWorld(1);
            Vector3 endWorld = (targetCell != null) ? targetCell.transform.position : BoardAnchorWorld(0);

            _playSfx?.Invoke("beam_whoosh");
            SpawnEnergyBeam(startWorld, endWorld, accent, () =>
            {
                if (targetCell != null)
                {
                    SpawnMoveImpactRipple(row, col, CellPiece.X, isBigImpact: true);
                    SpawnCellVFXBurst(row, col, accent, Color.white, 18);
                }
            });
        }

        /// <summary>Fires a glowing curved comet projectile with trail sparks from startWorld to endWorld.</summary>
        public void SpawnEnergyBeam(Vector3 startWorld, Vector3 endWorld, Color color, Action onArrive = null)
        {
            if (_fxOverlayRT == null) { onArrive?.Invoke(); return; }

            GameObject orb = XOUIBuilder.CreateUIObject("RelicEnergyOrb", _fxOverlayRT);
            _activeTransientFx.Add(orb);
            RectTransform rt = orb.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.position = startWorld;
            rt.sizeDelta = new Vector2(36f, 36f);

            Image img = orb.AddComponent<Image>();
            img.sprite = XOProceduralAssets.CircleSprite;
            img.color = color;
            img.raycastTarget = false;

            GameObject core = XOUIBuilder.CreateUIObject("Core", rt);
            RectTransform cRT = core.GetComponent<RectTransform>();
            cRT.SetAnchor(new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f));
            cRT.offsetMin = Vector2.zero; cRT.offsetMax = Vector2.zero;
            Image cImg = core.AddComponent<Image>();
            cImg.sprite = XOProceduralAssets.CircleSprite;
            cImg.color = Color.white;
            cImg.raycastTarget = false;

            _host.StartCoroutine(AnimateEnergyBeamRoutine(orb, rt, startWorld, endWorld, color, onArrive));
        }

        /// <summary>Launches 3D coin sprites arcing from a board cell straight into the live top-left Coin HUD chip!</summary>
        public void SpawnCoinShower(int row, int col, int visualCoins = 5)
        {
            if (_fxOverlayRT == null) return;
            XOCellView cellView = _getCellView?.Invoke(row, col);
            Vector3 origin = cellView != null ? cellView.transform.position : BoardAnchorWorld(0);
            RectTransform coinHudRT = _getCoinChipRT?.Invoke();
            Vector3 target = (coinHudRT != null && coinHudRT.gameObject.activeInHierarchy)
                ? coinHudRT.position
                : BoardAnchorWorld(1) + new Vector3(-240f, 120f, 0f);

            int count = Mathf.Clamp(visualCoins, 2, 10);
            for (int i = 0; i < count; i++)
            {
                _host.StartCoroutine(SpawnSingleFlyingCoinRoutine(origin, target, i * 0.055f, i == count - 1 ? coinHudRT : null));
            }
        }

        /// <summary>Brief unscaled hit-stop impact freeze (45-65ms) that makes Relic detonations and Boss Core shatters feel weighty.</summary>
        public void SpawnHitStop(float unscaledSeconds = 0.048f)
        {
            if (_host == null || !_host.gameObject.activeInHierarchy) return;
            if (_hitStopCoroutine != null) _host.StopCoroutine(_hitStopCoroutine);
            _hitStopCoroutine = _host.StartCoroutine(HitStopRoutine(Mathf.Clamp(unscaledSeconds, 0.02f, 0.09f)));
        }

        /// <summary>Full-screen translucent elemental flash overlay (gold, crimson, frost cyan, violet).</summary>
        public void SpawnScreenFlash(Color tint, float duration = 0.24f)
        {
            if (_fxOverlayRT == null) return;
            GameObject flash = XOUIBuilder.CreateUIObject("ScreenFlash", _fxOverlayRT);
            _activeTransientFx.Add(flash);
            RectTransform rt = flash.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = flash.AddComponent<Image>();
            img.color = XOProceduralAssets.WithAlpha(tint, 0.42f);
            img.raycastTarget = false;
            _host.StartCoroutine(AnimateFadeDestroyRoutine(flash, img, duration));
        }

        /// <summary>Elemental Lightning Bolt slashing down from sky onto (row, col) with jagged zig-zag segments &amp; thunder SFX.</summary>
        public void SpawnLightningBolt(int row, int col)
        {
            if (_fxOverlayRT == null || _getCellView == null) return;
            XOCellView cell = _getCellView(row, col);
            if (cell == null) return;

            _playSfx?.Invoke("thunder_crack");
            SpawnScreenFlash(XOUIColors.Amber300, 0.22f);
            ShakeBoard(0.30f, 12f);

            Vector2 localEnd = _fxOverlayRT.InverseTransformPoint(cell.transform.position);
            Vector2 localStart = localEnd + new Vector2(UnityEngine.Random.Range(-70f, 70f), 460f);

            const int segments = 5;
            Vector2 prev = localStart;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector2 next = Vector2.Lerp(localStart, localEnd, t);
                if (i < segments) next.x += UnityEngine.Random.Range(-36f, 36f);
                SpawnLineSegmentFx(prev, next, 12f, i % 2 == 0 ? Color.white : XOUIColors.Amber300, 0.30f);
                prev = next;
            }
            SpawnMoveImpactRipple(row, col, CellPiece.X, isBigImpact: true);
            SpawnCellVFXBurst(row, col, XOUIColors.Amber400, Color.white, 20);
        }

        /// <summary>Boss Flame Blade Meteor Strike plunging diagonally into (row, col) with explosive ember burst.</summary>
        public void SpawnMeteorStrike(int row, int col)
        {
            if (_fxOverlayRT == null || _getCellView == null) return;
            XOCellView cell = _getCellView(row, col);
            if (cell == null) return;

            Vector3 endWorld = cell.transform.position;
            Vector3 startWorld = endWorld + new Vector3(260f, 380f, 0f);
            _playSfx?.Invoke("beam_whoosh");
            SpawnEnergyBeam(startWorld, endWorld, XOUIColors.Red500, () =>
            {
                _playSfx?.Invoke("bomb");
                SpawnHitStop(0.05f);
                SpawnScreenFlash(XOUIColors.Red500, 0.26f);
                ShakeBoard(0.36f, 15f);
                SpawnMoveImpactRipple(row, col, CellPiece.O, isBigImpact: true);
                SpawnCellVFXBurst(row, col, XOUIColors.Red500, XOUIColors.Amber400, 26);
            });
        }

        /// <summary>Boss Frost Staff Icicle Slam dropping from above with crisp frost shatter &amp; cyan flash.</summary>
        public void SpawnIcicleSlam(int row, int col)
        {
            if (_fxOverlayRT == null || _getCellView == null) return;
            XOCellView cell = _getCellView(row, col);
            if (cell == null) return;

            Vector3 endWorld = cell.transform.position;
            Vector3 startWorld = endWorld + new Vector3(0f, 340f, 0f);
            SpawnEnergyBeam(startWorld, endWorld, XOUIColors.Sky400, () =>
            {
                _playSfx?.Invoke("shatter_crunch");
                SpawnScreenFlash(XOUIColors.Sky400, 0.22f);
                ShakeBoard(0.24f, 9f);
                SpawnMoveImpactRipple(row, col, CellPiece.X, isBigImpact: true);
                SpawnCellVFXBurst(row, col, XOUIColors.Sky400, Color.white, 22);
            });
        }

        /// <summary>Sequentially ignites &amp; burns a list of cells (used for Red Talisman &amp; Phoenix Sigil revives).</summary>
        public void SpawnSequentialLineBurn(IReadOnlyList<XOCellPos> cells, Color flameColor)
        {
            if (_fxOverlayRT == null || cells == null || cells.Count == 0) return;
            _host.StartCoroutine(SequentialLineBurnRoutine(new List<XOCellPos>(cells), flameColor));
        }

        /// <summary>Spawns a compact, high-contrast Boss Cut-In banner cleanly above the board (non-blocking).</summary>
        public void SpawnBossCutIn(string bossName, string subtitle, Sprite emblem, Color elementalColor)
        {
            if (_fxOverlayRT == null) return;
            DismissActiveTopBanner();
            _playSfx?.Invoke("boss_horn");
            SpawnScreenFlash(elementalColor, 0.18f);

            bool isLandscape = IsLandscapeOverlay();
            float w = isLandscape ? 920f : 1040f;
            float h = isLandscape ? 118f : 144f;

            GameObject cutIn = XOUIBuilder.CreateUIObject("BossCutIn", _fxOverlayRT);
            _activeTransientFx.Add(cutIn);
            _activeTopBannerObj = cutIn;
            RectTransform rt = cutIn.GetComponent<RectTransform>();
            PositionTopToastBanner(rt, w, h);

            CanvasGroup cg = cutIn.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            Image borderBg = cutIn.AddComponent<Image>();
            borderBg.sprite = XOProceduralAssets.ModalCardSprite;
            borderBg.type = Image.Type.Sliced;
            borderBg.color = Color.Lerp(elementalColor, Color.white, 0.15f);
            borderBg.raycastTarget = false;

            Shadow cardShadow = cutIn.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0.05f, 0.08f, 0.16f, 0.34f);
            cardShadow.effectDistance = new Vector2(0f, -5f);

            GameObject innerObj = XOUIBuilder.CreateUIObject("InnerCard", rt);
            RectTransform innerRT = innerObj.GetComponent<RectTransform>();
            innerRT.anchorMin = Vector2.zero;
            innerRT.anchorMax = Vector2.one;
            innerRT.offsetMin = new Vector2(4f, 4f);
            innerRT.offsetMax = new Vector2(-4f, -4f);

            Image innerBg = innerObj.AddComponent<Image>();
            innerBg.sprite = XOProceduralAssets.ModalCardSprite;
            innerBg.type = Image.Type.Sliced;
            innerBg.color = Color.Lerp(new Color(0.08f, 0.12f, 0.22f, 0.97f), elementalColor, 0.16f);
            innerBg.raycastTarget = false;

            GameObject barObj = XOUIBuilder.CreateUIObject("AccentBar", innerRT);
            RectTransform barRT = barObj.GetComponent<RectTransform>();
            barRT.anchorMin = new Vector2(0f, 0f);
            barRT.anchorMax = new Vector2(0f, 1f);
            barRT.offsetMin = new Vector2(12f, 14f);
            barRT.offsetMax = new Vector2(20f, -14f);
            Image barImg = barObj.AddComponent<Image>();
            barImg.color = Color.Lerp(elementalColor, Color.white, 0.22f);
            barImg.raycastTarget = false;

            if (emblem != null)
            {
                GameObject badgeObj = XOUIBuilder.CreateUIObject("EmblemBadge", innerRT);
                RectTransform mRT = badgeObj.GetComponent<RectTransform>();
                mRT.anchorMin = new Vector2(0f, 0.5f);
                mRT.anchorMax = new Vector2(0f, 0.5f);
                mRT.pivot = new Vector2(0.5f, 0.5f);
                float badgeDim = isLandscape ? 76f : 90f;
                mRT.anchoredPosition = new Vector2(isLandscape ? 72f : 80f, 0f);
                mRT.sizeDelta = new Vector2(badgeDim, badgeDim);
                Image mImg = badgeObj.AddComponent<Image>();
                mImg.sprite = XOProceduralAssets.CircleSprite;
                mImg.color = Color.Lerp(elementalColor, Color.white, 0.24f);
                mImg.raycastTarget = false;

                GameObject iconObj = XOUIBuilder.CreateUIObject("Emblem", mRT);
                RectTransform iRT = iconObj.GetComponent<RectTransform>();
                iRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                iRT.anchoredPosition = Vector2.zero;
                float iconDim = isLandscape ? 54f : 64f;
                iRT.sizeDelta = new Vector2(iconDim, iconDim);
                Image iImg = iconObj.AddComponent<Image>();
                iImg.sprite = emblem;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
            }

            float leftPad = emblem != null ? (isLandscape ? 128f : 144f) : 38f;
            int titleFont = isLandscape ? 31 : 42;
            Text tTitle = XOUIBuilder.CreateText(innerRT, _font, bossName, titleFont, FontStyle.Normal, TextAnchor.LowerLeft);
            tTitle.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            tTitle.rectTransform.anchorMax = new Vector2(1f, 0.93f);
            tTitle.rectTransform.offsetMin = new Vector2(leftPad, 0f);
            tTitle.rectTransform.offsetMax = new Vector2(-26f, 0f);
            tTitle.color = Color.white;
            tTitle.resizeTextForBestFit = true; tTitle.resizeTextMinSize = isLandscape ? 22 : 28; tTitle.resizeTextMaxSize = titleFont;
            Shadow titleSh = tTitle.gameObject.AddComponent<Shadow>();
            titleSh.effectColor = new Color(0.04f, 0.06f, 0.12f, 0.45f);
            titleSh.effectDistance = new Vector2(0f, -1.5f);

            int subFont = isLandscape ? 23 : 32;
            Text tSub = XOUIBuilder.CreateText(innerRT, _font, subtitle, subFont, FontStyle.Normal, TextAnchor.UpperLeft);
            tSub.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            tSub.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            tSub.rectTransform.offsetMin = new Vector2(leftPad, 0f);
            tSub.rectTransform.offsetMax = new Vector2(-26f, 0f);
            tSub.color = XOUIColors.Amber100;
            tSub.resizeTextForBestFit = true; tSub.resizeTextMinSize = isLandscape ? 17 : 22; tSub.resizeTextMaxSize = subFont;

            _activeTopBannerCoroutine = _host.StartCoroutine(AnimateTopBannerRoutine(cutIn, rt, cg, rt.localScale, 1.50f));
        }

        /// <summary>Spawns a bold RPG floating damage/combo popup rising from (row, col) for Tower 2.0 strikes.</summary>
        public void SpawnDamageNumber(int row, int col, string mainText, string subText, Color accent, bool isCrit = false)
        {
            if (_fxOverlayRT == null || string.IsNullOrEmpty(mainText)) return;
            XOCellView cellView = _getCellView?.Invoke(row, col);
            Vector3 worldPos = cellView != null ? cellView.transform.position : BoardAnchorWorld(0);

            GameObject popObj = XOUIBuilder.CreateUIObject("Tower2DamagePop", _fxOverlayRT);
            _activeTransientFx.Add(popObj);
            RectTransform rt = popObj.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.position = worldPos + new Vector3(0f, 18f, 0f);
            rt.sizeDelta = new Vector2(isCrit ? 340f : 270f, string.IsNullOrEmpty(subText) ? 56f : 80f);

            CanvasGroup cg = popObj.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            Image bg = popObj.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.Button3DSprite;
            bg.type = Image.Type.Sliced;
            bg.color = accent;
            bg.raycastTarget = false;

            Text tMain = XOUIBuilder.CreateText(rt, _font, mainText, isCrit ? 30 : 25, FontStyle.Normal, TextAnchor.MiddleCenter);
            tMain.color = Color.white;
            tMain.resizeTextForBestFit = true; tMain.resizeTextMinSize = 18; tMain.resizeTextMaxSize = isCrit ? 30 : 25;
            tMain.raycastTarget = false;
            Shadow sh = tMain.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.06f, 0.08f, 0.16f, 0.72f);
            sh.effectDistance = new Vector2(0f, -2f);

            if (!string.IsNullOrEmpty(subText))
            {
                tMain.rectTransform.anchorMin = new Vector2(0f, 0.44f);
                tMain.rectTransform.anchorMax = new Vector2(1f, 0.96f);
                tMain.rectTransform.offsetMin = new Vector2(10f, 0f);
                tMain.rectTransform.offsetMax = new Vector2(-10f, 0f);

                Text tSub = XOUIBuilder.CreateText(rt, _font, subText, 18, FontStyle.Normal, TextAnchor.MiddleCenter);
                tSub.color = new Color(1f, 0.96f, 0.82f, 0.98f);
                tSub.resizeTextForBestFit = true; tSub.resizeTextMinSize = 12; tSub.resizeTextMaxSize = 18;
                tSub.raycastTarget = false;
                tSub.rectTransform.anchorMin = new Vector2(0f, 0.06f);
                tSub.rectTransform.anchorMax = new Vector2(1f, 0.46f);
                tSub.rectTransform.offsetMin = new Vector2(10f, 0f);
                tSub.rectTransform.offsetMax = new Vector2(-10f, 0f);
            }

            _host.StartCoroutine(AnimateBannerRoutine(popObj, rt, bg, isCrit ? 1.35f : 1.05f));
        }

        /// <summary>Pulses an energetic halo around the outer board frame (used when extra turns / overclocks trigger).</summary>
        public void SpawnBoardEdgePulse(Color glowColor)
        {
            if (_boardOuterFrameRT == null || _fxOverlayRT == null) return;
            GameObject halo = XOUIBuilder.CreateUIObject("BoardEdgePulse", _fxOverlayRT);
            _activeTransientFx.Add(halo);
            RectTransform rt = halo.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.position = BoardAnchorWorld(0);
            Vector2 boardSize = _boardOuterFrameRT.rect.size;
            if (_boardOuterFrameRT.parent != null)
                boardSize *= Mathf.Abs(_boardOuterFrameRT.parent.localScale.x);
            rt.sizeDelta = boardSize + new Vector2(36f, 36f);

            Image img = halo.AddComponent<Image>();
            img.sprite = XOProceduralAssets.ModalCardSprite;
            img.type = Image.Type.Sliced;
            img.color = XOProceduralAssets.WithAlpha(glowColor, 0.65f);
            img.raycastTarget = false;
            _host.StartCoroutine(AnimateRippleRingRoutine(halo, rt, img, 1.09f, 0.36f));
        }

        private void SpawnFloatingWorldText(Vector3 worldPos, string text, Color color)
        {
            GameObject popObj = XOUIBuilder.CreateUIObject("RelicChipBadge", _fxOverlayRT);
            _activeTransientFx.Add(popObj);
            RectTransform rt = popObj.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.position = worldPos;
            rt.sizeDelta = new Vector2(210f, 38f);

            CanvasGroup cg = popObj.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            Image pillBg = popObj.AddComponent<Image>();
            pillBg.sprite = XOProceduralAssets.PillSprite;
            pillBg.type = Image.Type.Sliced;
            pillBg.color = color;
            pillBg.raycastTarget = false;

            Text lbl = XOUIBuilder.CreateText(rt, _font, text, 17, FontStyle.Normal, TextAnchor.MiddleCenter);
            lbl.color = Color.white;
            lbl.raycastTarget = false;
            _host.StartCoroutine(AnimateBannerRoutine(popObj, rt, pillBg, 0.85f));
        }

        private void SpawnLineSegmentFx(Vector2 localA, Vector2 localB, float thickness, Color color, float duration)
        {
            GameObject seg = XOUIBuilder.CreateUIObject("BoltSegment", _fxOverlayRT);
            _activeTransientFx.Add(seg);
            RectTransform rt = seg.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            Vector2 d = localB - localA;
            rt.anchoredPosition = (localA + localB) * 0.5f;
            rt.sizeDelta = new Vector2(d.magnitude + thickness, thickness);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);

            Image img = seg.AddComponent<Image>();
            img.sprite = XOProceduralAssets.PillSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            _host.StartCoroutine(AnimateFadeDestroyRoutine(seg, img, duration));
        }

        private IEnumerator PopRelicChipRoutine(RectTransform chipRT)
        {
            float elapsed = 0f;
            const float dur = 0.28f;
            while (elapsed < dur && chipRT != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float scale = (t < 0.4f)
                    ? Mathf.Lerp(1f, 1.45f, t / 0.4f)
                    : Mathf.Lerp(1.45f, 1f, (t - 0.4f) / 0.6f);
                chipRT.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            if (chipRT != null) chipRT.localScale = Vector3.one;
        }

        private IEnumerator AnimateEnergyBeamRoutine(GameObject orb, RectTransform rt, Vector3 startWorld, Vector3 endWorld, Color color, Action onArrive)
        {
            Vector3 mid = (startWorld + endWorld) * 0.5f + new Vector3(UnityEngine.Random.Range(-70f, 70f), 90f, 0f);
            float elapsed = 0f;
            const float dur = 0.24f;
            float nextTrail = 0f;

            while (elapsed < dur && orb != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float inv = 1f - t;
                Vector3 pos = inv * inv * startWorld + 2f * inv * t * mid + t * t * endWorld;
                rt.position = pos;
                float s = Mathf.Lerp(0.75f, 1.25f, t);
                rt.localScale = new Vector3(s, s, 1f);

                if (elapsed >= nextTrail)
                {
                    nextTrail += 0.032f;
                    GameObject spark = XOUIBuilder.CreateUIObject("BeamTrail", _fxOverlayRT);
                    _activeTransientFx.Add(spark);
                    RectTransform sRT = spark.GetComponent<RectTransform>();
                    sRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                    sRT.position = pos;
                    sRT.sizeDelta = new Vector2(18f, 18f);
                    Image sImg = spark.AddComponent<Image>();
                    sImg.sprite = XOProceduralAssets.CircleSprite;
                    sImg.color = color;
                    sImg.raycastTarget = false;
                    _host.StartCoroutine(AnimateFadeDestroyRoutine(spark, sImg, 0.16f));
                }
                yield return null;
            }

            _activeTransientFx.Remove(orb);
            if (orb != null) UnityEngine.Object.Destroy(orb);
            onArrive?.Invoke();
        }

        private IEnumerator SpawnSingleFlyingCoinRoutine(Vector3 origin, Vector3 target, float delay, RectTransform pulseTarget)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (_fxOverlayRT == null) yield break;

            GameObject coin = XOUIBuilder.CreateUIObject("FlyingCoin", _fxOverlayRT);
            _activeTransientFx.Add(coin);
            RectTransform rt = coin.GetComponent<RectTransform>();
            rt.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.position = origin + new Vector3(UnityEngine.Random.Range(-28f, 28f), UnityEngine.Random.Range(-18f, 18f), 0f);
            rt.sizeDelta = new Vector2(36f, 36f);

            Image img = coin.AddComponent<Image>();
            img.sprite = XOProceduralAssets.IconCoin;
            img.preserveAspect = true;
            img.raycastTarget = false;

            Vector3 start = rt.position;
            Vector3 ctrl = (start + target) * 0.5f + new Vector3(UnityEngine.Random.Range(-120f, 120f), 140f, 0f);
            float elapsed = 0f;
            const float dur = 0.42f;
            while (elapsed < dur && coin != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = t * t * (3f - 2f * t);
                float inv = 1f - ease;
                rt.position = inv * inv * start + 2f * inv * ease * ctrl + ease * ease * target;
                float s = Mathf.Lerp(1.1f, 0.72f, ease);
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            _playSfx?.Invoke("coin_fly");
            if (pulseTarget != null) _host.StartCoroutine(PopRelicChipRoutine(pulseTarget));
            _activeTransientFx.Remove(coin);
            if (coin != null) UnityEngine.Object.Destroy(coin);
        }

        private IEnumerator HitStopRoutine(float unscaledSeconds)
        {
            Time.timeScale = 0.06f;
            yield return new WaitForSecondsRealtime(unscaledSeconds);
            Time.timeScale = 1f;
            _hitStopCoroutine = null;
        }

        private IEnumerator SequentialLineBurnRoutine(List<XOCellPos> cells, Color flameColor)
        {
            SpawnScreenFlash(flameColor, 0.30f);
            ShakeBoard(0.36f, 13f);
            for (int i = 0; i < cells.Count; i++)
            {
                XOCellPos pos = cells[i];
                _playSfx?.Invoke("bomb");
                SpawnMoveImpactRipple(pos.x, pos.y, CellPiece.O, isBigImpact: true);
                SpawnCellVFXBurst(pos.x, pos.y, flameColor, XOUIColors.Amber300, 18);
                yield return new WaitForSecondsRealtime(0.065f);
            }
        }

        private IEnumerator AnimateTopBannerRoutine(GameObject obj, RectTransform rt, CanvasGroup cg, Vector3 baseScale, float holdSeconds)
        {
            Vector2 targetPos = rt.anchoredPosition;
            Vector2 startPos = targetPos + new Vector2(0f, 18f);

            float tIn = 0f;
            const float durIn = 0.18f;
            while (tIn < durIn && obj != null)
            {
                tIn += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(tIn / durIn);
                float ease = EaseOutBack(k);
                if (cg != null) cg.alpha = k;
                rt.localScale = baseScale * Mathf.LerpUnclamped(0.88f, 1f, ease);
                rt.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, k);
                yield return null;
            }
            if (obj != null)
            {
                if (cg != null) cg.alpha = 1f;
                rt.localScale = baseScale;
                rt.anchoredPosition = targetPos;
            }

            yield return new WaitForSecondsRealtime(holdSeconds);

            float tOut = 0f;
            const float durOut = 0.22f;
            Vector2 exitPos = targetPos + new Vector2(0f, 14f);
            while (tOut < durOut && obj != null)
            {
                tOut += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(tOut / durOut);
                if (cg != null) cg.alpha = 1f - k;
                rt.anchoredPosition = Vector2.Lerp(targetPos, exitPos, k * k);
                yield return null;
            }

            if (_activeTopBannerObj == obj)
            {
                _activeTopBannerObj = null;
                _activeTopBannerCoroutine = null;
            }
            _activeTransientFx.Remove(obj);
            if (obj != null) UnityEngine.Object.Destroy(obj);
        }

        private IEnumerator AnimateFadeDestroyRoutine(GameObject obj, Image img, float duration)
        {
            float elapsed = 0f;
            Color baseCol = img.color;
            while (elapsed < duration && obj != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                img.color = XOProceduralAssets.WithAlpha(baseCol, baseCol.a * (1f - t));
                yield return null;
            }
            _activeTransientFx.Remove(obj);
            if (obj != null) UnityEngine.Object.Destroy(obj);
        }

        private IEnumerator AnimateRippleRingRoutine(GameObject obj, RectTransform rt, Image img, float endScale, float duration)
        {
            float elapsed = 0f;
            Color baseCol = img.color;
            while (elapsed < duration && obj != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float k = 1f - Mathf.Pow(1f - t, 2.2f);
                float s = Mathf.Lerp(0.45f, endScale, k);
                rt.localScale = new Vector3(s, s, 1f);
                img.color = XOProceduralAssets.WithAlpha(baseCol, 1f - t);
                yield return null;
            }
            _activeTransientFx.Remove(obj);
            if (obj != null) UnityEngine.Object.Destroy(obj);
        }

        private IEnumerator AnimateWinLineSweepRoutine(RectTransform lineRT, float targetDist, float thickness, List<XOCellPos> winCells, Color burstCol)
        {
            float duration = 0.28f;
            float elapsed = 0f;
            int burstIdx = 0;
            int count = winCells != null ? winCells.Count : 0;

            while (elapsed < duration && lineRT != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float curDist = Mathf.Lerp(thickness, targetDist, EaseOutBack(t));
                lineRT.sizeDelta = new Vector2(curDist, thickness);

                while (burstIdx < count && t >= (burstIdx / (float)Mathf.Max(1, count)))
                {
                    XOCellPos p = winCells[burstIdx];
                    SpawnCellVFXBurst(p.x, p.y, burstCol, XOUIColors.Amber300, 10);
                    burstIdx++;
                }
                yield return null;
            }
            if (lineRT != null) lineRT.sizeDelta = new Vector2(targetDist, thickness);
        }

        private IEnumerator AnimateAndHideBubbleRoutine(RectTransform bRT, Vector3 targetScale, float delay)
        {
            if (bRT != null)
            {
                float popElapsed = 0f;
                const float popDur = 0.20f;
                while (popElapsed < popDur && bRT != null)
                {
                    popElapsed += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(popElapsed / popDur);
                    bRT.localScale = Vector3.LerpUnclamped(targetScale * 0.86f, targetScale, EaseOutBack(k));
                    if (_botChatCanvasGroup != null) _botChatCanvasGroup.alpha = k;
                    yield return null;
                }
                if (bRT != null) bRT.localScale = targetScale;
                if (_botChatCanvasGroup != null) _botChatCanvasGroup.alpha = 1f;
            }
            yield return new WaitForSeconds(delay);

            float fadeElapsed = 0f;
            const float fadeDur = 0.24f;
            while (fadeElapsed < fadeDur && bRT != null && BotChatBubbleObj != null && BotChatBubbleObj.activeSelf)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(fadeElapsed / fadeDur);
                if (_botChatCanvasGroup != null) _botChatCanvasGroup.alpha = 1f - k;
                yield return null;
            }
            HideBotChatBubble();
            if (_botChatCanvasGroup != null) _botChatCanvasGroup.alpha = 1f;
            _botChatCoroutine = null;
        }

        private IEnumerator ShakeBoardRoutine(float duration, float magnitude)
        {
            if (!_isShaking) _shakeOrigin = _boardOuterFrameRT.anchoredPosition;
            _isShaking = true;
            float elapsed = 0f;
            while (elapsed < duration && _boardOuterFrameRT != null && _isShaking)
            {
                elapsed += Time.deltaTime;
                float damper = 1f - Mathf.Clamp01(elapsed / duration);
                float ox = UnityEngine.Random.Range(-1f, 1f) * magnitude * damper;
                float oy = UnityEngine.Random.Range(-1f, 1f) * magnitude * damper;
                _boardOuterFrameRT.anchoredPosition = _shakeOrigin + new Vector2(ox, oy);
                yield return null;
            }
            StopShake();
        }

        private IEnumerator AnimateBannerRoutine(GameObject obj, RectTransform rt, Image bg, float duration)
        {
            float elapsed = 0f;
            Vector2 startPos = rt.anchoredPosition;
            Vector3 baseScale = rt.localScale;
            CanvasGroup cg = obj != null ? obj.GetComponent<CanvasGroup>() : null;
            while (elapsed < duration && obj != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                rt.anchoredPosition = startPos + new Vector2(0f, t * 44f);
                rt.localScale = baseScale * Mathf.LerpUnclamped(0.84f, 1f, EaseOutBack(Mathf.Clamp01(t / 0.16f)));
                float alpha = (t > 0.72f) ? Mathf.Lerp(1f, 0f, (t - 0.72f) / 0.28f) : 1f;
                if (cg != null)
                {
                    cg.alpha = alpha;
                }
                else
                {
                    Color c = bg.color;
                    c.a = alpha;
                    bg.color = c;
                }
                yield return null;
            }
            _activeTransientFx.Remove(obj);
            if (obj != null) UnityEngine.Object.Destroy(obj);
        }

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private IEnumerator AnimateParticleRoutine(GameObject obj, RectTransform rt, Image img, Vector2 velocity, float lifetime, bool hasGravity)
        {
            float elapsed = 0f;
            Color baseCol = img.color;
            while (elapsed < lifetime && obj != null)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                if (hasGravity) velocity.y -= 580f * dt;
                rt.anchoredPosition += velocity * dt;
                float t = Mathf.Clamp01(elapsed / lifetime);
                img.color = XOProceduralAssets.WithAlpha(baseCol, 1f - t);
                yield return null;
            }
            _activeTransientFx.Remove(obj);
            if (obj != null) UnityEngine.Object.Destroy(obj);
        }
    }
}

