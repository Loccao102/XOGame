using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    public class XOCellView : MonoBehaviour
    {
        public int Row { get; private set; }
        public int Col { get; private set; }

        private Button _button;
        private Image _bgImage;
        private Image _specialTileImage;
        private Image _pieceImage;
        private Image _previewPieceImage;
        private Image _previewRingImage;
        private Image _hintOverlayImage;
        private Image _shapeHintOverlayImage;
        private Image _lastMoveDotImage;
        private Image _freezeIconImage;
        private Text _freezeText;
        private Image _bossCoreRingImage;
        private Image _bossIntentRingImage;

        private CellPiece _currentPiece = CellPiece.Empty;
        private SpecialTileType _specialTile = SpecialTileType.None;
        private int _frozenTurns = 0;
        private bool _isLastMove;
        private bool _isWinningCell;
        private bool _isHintCell;
        private bool _isShapeHint;
        private bool _isBombTargetMode;
        private bool _isSwapTargetMode;
        private bool _isVanishingNext;
        private int _gobbleSize;
        private bool _isBossCore;
        private BossIntentType _bossIntent = BossIntentType.None;
        private bool _isPendingPreview;
        private bool _isCrosshairAxis;
        private CellPiece _previewPiece = CellPiece.Empty;
        private XOThemePalette _theme;
        private XOPieceSkin _pieceSkin;

        private Coroutine _animCoroutine;

        public void Initialize(int row, int col, Font font, Action<int, int> onCellClicked)
        {
            Row = row;
            Col = col;

            _bgImage = gameObject.GetComponent<Image>();
            _button = gameObject.GetComponent<Button>();

            // Special Tile Icon (Gold Coin, Extra-Turn Lightning, or Rock Obstacle)
            GameObject specialObj = new GameObject("SpecialTileIcon", typeof(RectTransform), typeof(Image));
            specialObj.transform.SetParent(transform, false);
            RectTransform specRT = specialObj.GetComponent<RectTransform>();
            specRT.anchorMin = new Vector2(0.16f, 0.16f);
            specRT.anchorMax = new Vector2(0.84f, 0.84f);
            specRT.offsetMin = Vector2.zero;
            specRT.offsetMax = Vector2.zero;
            _specialTileImage = specialObj.GetComponent<Image>();
            _specialTileImage.preserveAspect = true;
            _specialTileImage.raycastTarget = false;
            _specialTileImage.enabled = false;

            // Piece Sprite Icon (Supports both Neon X/O and Custom Illustrated Piece Skins!)
            GameObject pieceObj = new GameObject("PieceIcon", typeof(RectTransform), typeof(Image));
            pieceObj.transform.SetParent(transform, false);
            RectTransform pieceRT = pieceObj.GetComponent<RectTransform>();
            pieceRT.anchorMin = new Vector2(0.11f, 0.11f);
            pieceRT.anchorMax = new Vector2(0.89f, 0.89f);
            pieceRT.offsetMin = Vector2.zero;
            pieceRT.offsetMax = Vector2.zero;
            _pieceImage = pieceObj.GetComponent<Image>();
            _pieceImage.raycastTarget = false;
            _pieceImage.enabled = false;

            // Ghost Preview Piece & Target Ring (tap-to-confirm / drag-aim ergonomics)
            GameObject previewPieceObj = new GameObject("PreviewPiece", typeof(RectTransform), typeof(Image));
            previewPieceObj.transform.SetParent(transform, false);
            RectTransform ppRT = previewPieceObj.GetComponent<RectTransform>();
            ppRT.anchorMin = new Vector2(0.11f, 0.11f);
            ppRT.anchorMax = new Vector2(0.89f, 0.89f);
            ppRT.offsetMin = Vector2.zero;
            ppRT.offsetMax = Vector2.zero;
            _previewPieceImage = previewPieceObj.GetComponent<Image>();
            _previewPieceImage.raycastTarget = false;
            _previewPieceImage.enabled = false;

            GameObject previewRingObj = new GameObject("PreviewRing", typeof(RectTransform), typeof(Image));
            previewRingObj.transform.SetParent(transform, false);
            RectTransform prRT = previewRingObj.GetComponent<RectTransform>();
            prRT.anchorMin = new Vector2(0.04f, 0.04f);
            prRT.anchorMax = new Vector2(0.96f, 0.96f);
            prRT.offsetMin = Vector2.zero;
            prRT.offsetMax = Vector2.zero;
            _previewRingImage = previewRingObj.GetComponent<Image>();
            _previewRingImage.sprite = XOProceduralAssets.HintTargetSprite;
            _previewRingImage.raycastTarget = false;
            _previewRingImage.enabled = false;

            // Freeze Snowflake Icon
            GameObject freezeIconObj = new GameObject("FreezeIcon", typeof(RectTransform), typeof(Image));
            freezeIconObj.transform.SetParent(transform, false);
            RectTransform fiRT = freezeIconObj.GetComponent<RectTransform>();
            fiRT.anchorMin = new Vector2(0.14f, 0.14f);
            fiRT.anchorMax = new Vector2(0.86f, 0.86f);
            fiRT.offsetMin = Vector2.zero;
            fiRT.offsetMax = Vector2.zero;
            _freezeIconImage = freezeIconObj.GetComponent<Image>();
            _freezeIconImage.sprite = XOProceduralAssets.IconFreeze;
            _freezeIconImage.raycastTarget = false;
            _freezeIconImage.enabled = false;

            // Freeze Turn Counter / Gobblet LV / Infinite FADE Text
            GameObject freezeObj = new GameObject("FreezeLabel", typeof(RectTransform), typeof(Text), typeof(Outline));
            freezeObj.transform.SetParent(transform, false);
            RectTransform freezeRT = freezeObj.GetComponent<RectTransform>();
            freezeRT.anchorMin = new Vector2(0.08f, 0.04f);
            freezeRT.anchorMax = new Vector2(0.94f, 0.42f);
            freezeRT.offsetMin = Vector2.zero;
            freezeRT.offsetMax = Vector2.zero;
            _freezeText = freezeObj.GetComponent<Text>();
            _freezeText.font = font;
            _freezeText.fontSize = 20;
            _freezeText.fontStyle = FontStyle.Normal;
            _freezeText.alignment = TextAnchor.LowerRight;
            _freezeText.resizeTextForBestFit = true;
            _freezeText.resizeTextMinSize = 12;
            _freezeText.resizeTextMaxSize = 22;
            _freezeText.color = Color.black;
            _freezeText.raycastTarget = false;
            _freezeText.enabled = false;

            Outline freezeOutline = freezeObj.GetComponent<Outline>();
            freezeOutline.effectColor = new Color(1f, 1f, 1f, 0.85f);
            freezeOutline.effectDistance = new Vector2(1.2f, -1.2f);

            // Hint Target Ring
            GameObject hintObj = new GameObject("HintRing", typeof(RectTransform), typeof(Image));
            hintObj.transform.SetParent(transform, false);
            RectTransform hintRT = hintObj.GetComponent<RectTransform>();
            hintRT.anchorMin = new Vector2(0.06f, 0.06f);
            hintRT.anchorMax = new Vector2(0.94f, 0.94f);
            hintRT.offsetMin = Vector2.zero;
            hintRT.offsetMax = Vector2.zero;
            _hintOverlayImage = hintObj.GetComponent<Image>();
            _hintOverlayImage.sprite = XOProceduralAssets.HintTargetSprite;
            _hintOverlayImage.raycastTarget = false;
            _hintOverlayImage.enabled = false;

            // Tower 2.0 Subtle Shape-Completion Hint Ring
            GameObject shapeHintObj = new GameObject("ShapeHintRing", typeof(RectTransform), typeof(Image));
            shapeHintObj.transform.SetParent(transform, false);
            RectTransform shapeHintRT = shapeHintObj.GetComponent<RectTransform>();
            shapeHintRT.anchorMin = new Vector2(0.08f, 0.08f);
            shapeHintRT.anchorMax = new Vector2(0.92f, 0.92f);
            shapeHintRT.offsetMin = Vector2.zero;
            shapeHintRT.offsetMax = Vector2.zero;
            _shapeHintOverlayImage = shapeHintObj.GetComponent<Image>();
            _shapeHintOverlayImage.sprite = XOProceduralAssets.HintTargetSprite;
            _shapeHintOverlayImage.color = new Color(XOUIColors.Amber400.r, XOUIColors.Amber400.g, XOUIColors.Amber400.b, 0.72f);
            _shapeHintOverlayImage.raycastTarget = false;
            _shapeHintOverlayImage.enabled = false;

            // Last Move Corner Dot
            GameObject dotObj = new GameObject("LastMoveDot", typeof(RectTransform), typeof(Image));
            dotObj.transform.SetParent(transform, false);
            RectTransform dotRT = dotObj.GetComponent<RectTransform>();
            dotRT.anchorMin = new Vector2(0.73f, 0.73f);
            dotRT.anchorMax = new Vector2(0.91f, 0.91f);
            dotRT.offsetMin = Vector2.zero;
            dotRT.offsetMax = Vector2.zero;
            _lastMoveDotImage = dotObj.GetComponent<Image>();
            _lastMoveDotImage.sprite = XOProceduralAssets.CircleSprite;
            _lastMoveDotImage.raycastTarget = false;
            _lastMoveDotImage.enabled = false;

            // Boss Core Weakpoint Halo (Caro x Go surround target)
            GameObject coreObj = new GameObject("BossCoreRing", typeof(RectTransform), typeof(Image));
            coreObj.transform.SetParent(transform, false);
            RectTransform coreRT = coreObj.GetComponent<RectTransform>();
            coreRT.anchorMin = new Vector2(0.03f, 0.03f);
            coreRT.anchorMax = new Vector2(0.97f, 0.97f);
            coreRT.offsetMin = Vector2.zero;
            coreRT.offsetMax = Vector2.zero;
            _bossCoreRingImage = coreObj.GetComponent<Image>();
            _bossCoreRingImage.sprite = XOProceduralAssets.HintTargetSprite;
            _bossCoreRingImage.color = XOUIColors.Violet600;
            _bossCoreRingImage.raycastTarget = false;
            _bossCoreRingImage.enabled = false;

            // 1-Turn Boss Intent Telegraph Crosshair
            GameObject intentObj = new GameObject("BossIntentRing", typeof(RectTransform), typeof(Image));
            intentObj.transform.SetParent(transform, false);
            RectTransform intentRT = intentObj.GetComponent<RectTransform>();
            intentRT.anchorMin = new Vector2(0.04f, 0.04f);
            intentRT.anchorMax = new Vector2(0.96f, 0.96f);
            intentRT.offsetMin = Vector2.zero;
            intentRT.offsetMax = Vector2.zero;
            _bossIntentRingImage = intentObj.GetComponent<Image>();
            _bossIntentRingImage.sprite = XOProceduralAssets.HintTargetSprite;
            _bossIntentRingImage.color = XOUIColors.Red500;
            _bossIntentRingImage.raycastTarget = false;
            _bossIntentRingImage.enabled = false;

            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => onCellClicked?.Invoke(Row, Col));
        }

        public void SetState(
            CellPiece piece,
            SpecialTileType specialTile,
            int frozenTurns,
            XOThemePalette theme,
            XOPieceSkin pieceSkin,
            bool isLastMove,
            bool isWinCell,
            bool isHint,
            bool isBombTargetMode,
            bool isSwapTargetMode,
            bool isVanishingNext = false,
            int gobbleSize = 0,
            bool animatePop = false,
            bool isBossCore = false,
            BossIntentType bossIntent = BossIntentType.None,
            bool isPendingPreview = false,
            bool isCrosshairAxis = false,
            CellPiece previewPiece = CellPiece.Empty)
        {
            _currentPiece = piece;
            _specialTile = specialTile;
            _frozenTurns = frozenTurns;
            _theme = theme;
            _pieceSkin = pieceSkin;
            _isLastMove = isLastMove;
            _isWinningCell = isWinCell;
            _isHintCell = isHint;
            _isShapeHint = false;
            _isBombTargetMode = isBombTargetMode;
            _isSwapTargetMode = isSwapTargetMode;
            _isVanishingNext = isVanishingNext;
            _gobbleSize = gobbleSize;
            _isBossCore = isBossCore;
            _bossIntent = bossIntent;
            _isPendingPreview = isPendingPreview;
            _isCrosshairAxis = isCrosshairAxis;
            _previewPiece = previewPiece;

            RefreshVisuals();

            float baseScale = (_gobbleSize >= 1)
                ? (_gobbleSize == 1 ? 0.72f : (_gobbleSize == 2 ? 0.88f : 1.05f))
                : 1.0f;

            if (animatePop && piece != CellPiece.Empty && gameObject.activeInHierarchy)
            {
                if (_animCoroutine != null) StopCoroutine(_animCoroutine);
                _animCoroutine = StartCoroutine(PopInAnimation(baseScale));
            }
            else if (_pieceImage != null)
            {
                _pieceImage.rectTransform.localScale = new Vector3(baseScale, baseScale, 1f);
            }
        }

        public void RefreshVisuals()
        {
            if (_theme == null || _bgImage == null) return;

            bool isAlt = ((Row + Col) % 2 == 1);
            Color baseCellColor = (isAlt ? _theme.cellAlternateColor : _theme.cellNormalColor).ToUnityColor();

            if (_isWinningCell)
            {
                _bgImage.color = _theme.cellWinHighlightColor.ToUnityColor();
            }
            else if (_isBossCore && _currentPiece == CellPiece.O)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOUIColors.Violet600, 0.48f);
            }
            else if (_bossIntent != BossIntentType.None)
            {
                Color intentTint = _bossIntent == BossIntentType.FreezeCell
                    ? XOUIColors.Sky400
                    : (_bossIntent == BossIntentType.FlameBomb ? XOUIColors.Red500 : XOUIColors.Amber500);
                _bgImage.color = Color.Lerp(baseCellColor, intentTint, 0.38f);
            }
            else if (_specialTile == SpecialTileType.RockObstacle && _currentPiece == CellPiece.Empty)
            {
                _bgImage.color = XOUIColors.Slate800;
            }
            else if (_frozenTurns > 0)
            {
                _bgImage.color = XOUIColors.Sky600;
            }
            else if (_isBombTargetMode && _currentPiece != CellPiece.Empty)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOUIColors.Red500, 0.50f);
            }
            else if (_isSwapTargetMode && _currentPiece != CellPiece.Empty)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOUIColors.Purple500, 0.55f);
            }
            else if (_isVanishingNext && _currentPiece != CellPiece.Empty)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOUIColors.Orange500, 0.36f);
            }
            else if (_isPendingPreview)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOProceduralAssets.ColMint, 0.36f);
            }
            else if (_isLastMove)
            {
                _bgImage.color = _theme.cellLastMoveColor.ToUnityColor();
            }
            else if (_isHintCell)
            {
                _bgImage.color = Color.Lerp(baseCellColor, _theme.goldAdColor.ToUnityColor(), 0.35f);
            }
            else if (_isCrosshairAxis && _currentPiece == CellPiece.Empty && _frozenTurns <= 0 && _specialTile != SpecialTileType.RockObstacle)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOUIColors.Sky400, 0.14f);
            }
            else if (_currentPiece == CellPiece.Empty && _specialTile == SpecialTileType.ExtraTurnLightning)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOUIColors.Amber500, 0.25f);
            }
            else if (_currentPiece == CellPiece.Empty && _specialTile == SpecialTileType.GoldBonus)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOUIColors.Amber400, 0.18f);
            }
            else if (_currentPiece == CellPiece.Empty && _specialTile == SpecialTileType.HiddenMine)
            {
                bool revealMine = XORoguelikeRunManager.HasRelic(CaroRelicType.Telescope) || _isHintCell;
                _bgImage.color = revealMine ? Color.Lerp(baseCellColor, XOUIColors.Red500, 0.22f) : baseCellColor;
            }
            else if (_currentPiece == CellPiece.Empty && _specialTile == SpecialTileType.WarpPortal)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOUIColors.Purple500, 0.26f);
            }
            else if (_isShapeHint && _currentPiece == CellPiece.Empty && _frozenTurns <= 0)
            {
                _bgImage.color = Color.Lerp(baseCellColor, XOUIColors.Amber400, 0.20f);
            }
            else
            {
                _bgImage.color = baseCellColor;
            }

            // Special Tile Icon Rendering (only when cell is Empty and not Frozen)
            if (_specialTileImage != null)
            {
                bool isRevealedMine = (_specialTile == SpecialTileType.HiddenMine) && (XORoguelikeRunManager.HasRelic(CaroRelicType.Telescope) || _isHintCell);
                bool showSpecial = (_currentPiece == CellPiece.Empty && _frozenTurns <= 0 && _specialTile != SpecialTileType.None && (_specialTile != SpecialTileType.HiddenMine || isRevealedMine));
                _specialTileImage.enabled = showSpecial;
                if (showSpecial)
                {
                    _specialTileImage.sprite = _specialTile switch
                    {
                        SpecialTileType.GoldBonus          => XOProceduralAssets.IconCoin,
                        SpecialTileType.ExtraTurnLightning => XOProceduralAssets.IconLightning,
                        SpecialTileType.RockObstacle       => XOProceduralAssets.IconRock,
                        SpecialTileType.HiddenMine         => XOProceduralAssets.IconBomb,
                        SpecialTileType.WarpPortal         => XOProceduralAssets.IconSwap,
                        _                                  => null
                    };
                    _specialTileImage.color = (_specialTile == SpecialTileType.RockObstacle)
                        ? new Color(1f, 1f, 1f, 0.95f)
                        : new Color(1f, 1f, 1f, 0.88f);
                }
            }

            // Freeze Status or Infinite3x3 Vanishing-Next Warning Badge
            bool showFreeze = (_frozenTurns > 0 && _currentPiece == CellPiece.Empty);
            if (_freezeIconImage != null) _freezeIconImage.enabled = showFreeze;
            if (_freezeText != null)
            {
                if (showFreeze)
                {
                    _freezeText.enabled = true;
                    _freezeText.text = _frozenTurns.ToString();
                    _freezeText.color = Color.white;
                }
                else if (_isVanishingNext && _currentPiece != CellPiece.Empty)
                {
                    _freezeText.enabled = true;
                    _freezeText.text = "FADE";
                    _freezeText.color = Color.black;
                }
                else if (_gobbleSize >= 1 && _currentPiece != CellPiece.Empty)
                {
                    _freezeText.enabled = true;
                    _freezeText.text = (_gobbleSize >= 3) ? "LV.3*" : $"LV.{_gobbleSize}";
                    _freezeText.color = Color.black;
                }
                else if (_isBossCore && _currentPiece == CellPiece.O)
                {
                    _freezeText.enabled = true;
                    _freezeText.text = "CORE";
                    _freezeText.color = XOUIColors.Violet800;
                }
                else if (_bossIntent != BossIntentType.None)
                {
                    _freezeText.enabled = true;
                    _freezeText.text = _bossIntent == BossIntentType.FreezeCell ? "ICE 1"
                        : (_bossIntent == BossIntentType.FlameBomb ? "BOMB 1" : "ROCK 1");
                    _freezeText.color = _bossIntent == BossIntentType.FreezeCell ? XOUIColors.Sky600 : XOUIColors.Red600;
                }
                else
                {
                    _freezeText.enabled = false;
                }
            }

            // Boss Core & Boss Intent Rings
            if (_bossCoreRingImage != null)
            {
                _bossCoreRingImage.enabled = _isBossCore && _currentPiece == CellPiece.O;
                if (_bossCoreRingImage.enabled) _bossCoreRingImage.color = XOUIColors.Violet600;
            }
            if (_bossIntentRingImage != null)
            {
                _bossIntentRingImage.enabled = _bossIntent != BossIntentType.None;
                if (_bossIntentRingImage.enabled)
                {
                    _bossIntentRingImage.color = _bossIntent == BossIntentType.FreezeCell
                        ? XOUIColors.Sky500
                        : (_bossIntent == BossIntentType.FlameBomb ? XOUIColors.Red500 : XOUIColors.Amber500);
                }
            }

            // Piece Rendering (Classic X/O or Custom Illustrated Piece Skin)
            if (_currentPiece == CellPiece.Empty)
            {
                _pieceImage.enabled = false;
            }
            else
            {
                _pieceImage.enabled = true;
                string skinId = (_pieceSkin != null) ? _pieceSkin.id : "classic_xo";
                bool isX = (_currentPiece == CellPiece.X);
                _pieceImage.sprite = XOProceduralAssets.GetPieceSkinSprite(skinId, isX);

                // Both theme-styled 3D classic X/O sprites and custom sticker skins are rendered in full vivid color.
                _pieceImage.color = Color.white;
            }

            string previewSkinId = (_pieceSkin != null) ? _pieceSkin.id : "classic_xo";
            bool showPreview = _isPendingPreview && _previewPiece != CellPiece.Empty;
            if (_previewPieceImage != null)
            {
                _previewPieceImage.enabled = showPreview;
                if (showPreview)
                {
                    _previewPieceImage.sprite = XOProceduralAssets.GetPieceSkinSprite(previewSkinId, _previewPiece == CellPiece.X);
                    _previewPieceImage.color = new Color(1f, 1f, 1f, 0.58f);
                }
            }
            if (_previewRingImage != null)
            {
                _previewRingImage.enabled = showPreview;
                if (showPreview)
                {
                    _previewRingImage.color = XOProceduralAssets.ColMint;
                    _previewRingImage.rectTransform.localScale = Vector3.one;
                }
            }

            // Last Move Dot
            _lastMoveDotImage.enabled = _isLastMove && !_isWinningCell && _currentPiece != CellPiece.Empty;
            if (_lastMoveDotImage.enabled)
            {
                _lastMoveDotImage.color = (_currentPiece == CellPiece.X ? _theme.xColor : _theme.oColor).ToUnityColor();
            }

            // Hint Ring
            _hintOverlayImage.enabled = _isHintCell && _currentPiece == CellPiece.Empty && _frozenTurns <= 0;
            if (_hintOverlayImage.enabled)
            {
                _hintOverlayImage.color = _theme.goldAdColor.ToUnityColor();
            }

            // Tower 2.0 Subtle Shape-Completion Ring
            UpdateShapeHintOverlay();
        }

        /// <summary>Toggles the subtle golden/amber Tower 2.0 shape-completion highlight on an empty playable cell.</summary>
        public void SetShapeHint(bool active)
        {
            if (_isShapeHint == active) return;
            _isShapeHint = active;
            RefreshVisuals();
        }

        private void UpdateShapeHintOverlay()
        {
            if (_shapeHintOverlayImage == null) return;
            bool show = _isShapeHint && _currentPiece == CellPiece.Empty && _frozenTurns <= 0 && !_isHintCell && _bossIntent == BossIntentType.None;
            _shapeHintOverlayImage.enabled = show;
            if (show)
            {
                _shapeHintOverlayImage.color = new Color(XOUIColors.Amber400.r, XOUIColors.Amber400.g, XOUIColors.Amber400.b, 0.72f);
                _shapeHintOverlayImage.rectTransform.localScale = Vector3.one;
            }
        }

        private void Update()
        {
            if (_isPendingPreview && _previewRingImage != null && _previewRingImage.enabled)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
                float pulse = 0.92f + 0.12f * wave;
                _previewRingImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                if (_previewPieceImage != null && _previewPieceImage.enabled)
                    _previewPieceImage.color = new Color(1f, 1f, 1f, 0.48f + 0.20f * wave);
            }
            if (_isShapeHint && _shapeHintOverlayImage != null && _shapeHintOverlayImage.enabled)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f + (Row + Col) * 0.4f);
                float pulse = 0.90f + 0.10f * wave;
                _shapeHintOverlayImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                _shapeHintOverlayImage.color = new Color(XOUIColors.Amber400.r, XOUIColors.Amber400.g, XOUIColors.Amber400.b, 0.42f + 0.36f * wave);
            }
            if (_isBossCore && _bossCoreRingImage != null && _bossCoreRingImage.enabled)
            {
                float pulse = 0.90f + 0.14f * Mathf.Sin(Time.unscaledTime * 5.5f);
                _bossCoreRingImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                _bossCoreRingImage.rectTransform.Rotate(0f, 0f, 38f * Time.unscaledDeltaTime);
            }
            if (_bossIntent != BossIntentType.None && _bossIntentRingImage != null && _bossIntentRingImage.enabled)
            {
                float pulse = 0.86f + 0.18f * Mathf.Sin(Time.unscaledTime * 9f);
                _bossIntentRingImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                _bossIntentRingImage.rectTransform.Rotate(0f, 0f, -65f * Time.unscaledDeltaTime);
            }
            if (_isHintCell && _hintOverlayImage != null && _hintOverlayImage.enabled)
            {
                float pulse = 0.88f + 0.16f * Mathf.Sin(Time.unscaledTime * 7f);
                _hintOverlayImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                _hintOverlayImage.rectTransform.Rotate(0f, 0f, -45f * Time.unscaledDeltaTime);
            }
            else if ((_isBombTargetMode || _isSwapTargetMode) && _currentPiece != CellPiece.Empty && _pieceImage != null)
            {
                float pulse = 0.94f + 0.15f * Mathf.Sin(Time.unscaledTime * 10f);
                _pieceImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }
            else if (_isWinningCell && _pieceImage != null)
            {
                float pulse = 1.0f + 0.12f * Mathf.Sin(Time.unscaledTime * 8f + (Row + Col) * 0.5f);
                _pieceImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }
            else if (_isVanishingNext && _currentPiece != CellPiece.Empty && _pieceImage != null)
            {
                float pulse = 0.82f + 0.14f * Mathf.Sin(Time.unscaledTime * 8f);
                _pieceImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }
            else if (_currentPiece == CellPiece.Empty && (_specialTile == SpecialTileType.ExtraTurnLightning || _specialTile == SpecialTileType.WarpPortal) && _specialTileImage != null && _specialTileImage.enabled)
            {
                float pulse = 0.90f + 0.14f * Mathf.Sin(Time.unscaledTime * 6f + Row);
                _specialTileImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        private IEnumerator PopInAnimation(float targetScale = 1.0f)
        {
            float duration = 0.18f;
            float t = 0f;

            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / duration);
                float scale = (p < 0.65f)
                    ? Mathf.Lerp(0.15f, targetScale * 1.22f, p / 0.65f)
                    : Mathf.Lerp(targetScale * 1.22f, targetScale, (p - 0.65f) / 0.35f);
                if (_pieceImage != null) _pieceImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            if (_pieceImage != null) _pieceImage.rectTransform.localScale = new Vector3(targetScale, targetScale, 1f);
        }
    }
}
