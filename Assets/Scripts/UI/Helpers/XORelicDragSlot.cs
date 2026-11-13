using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Handles tap-to-inspect and drag-to-sell interaction on an equipped relic slot in the Caravan modal.
    /// Releasing the dragged ghost outside the equipped tray (or onto the sell drop zone) sells the relic.
    /// </summary>
    public sealed class XORelicDragSlot : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private CaroRelic _relic;
        private int _refundCoins;
        private RectTransform _dragParent;
        private RectTransform _equippedTray;
        private RectTransform _sellDropZone;
        private Image _sellZoneImg;
        private Text _sellZoneText;
        private Font _font;
        private Action<CaroRelic> _onInspect;
        private Action<CaroRelic> _onSell;

        private GameObject _ghostObj;
        private RectTransform _ghostRT;
        private CanvasGroup _slotCanvasGroup;
        private bool _dragging;

        public void Configure(
            CaroRelic relic,
            int refundCoins,
            RectTransform dragParent,
            RectTransform equippedTray,
            RectTransform sellDropZone,
            Image sellZoneImg,
            Text sellZoneText,
            Font font,
            Action<CaroRelic> onInspect,
            Action<CaroRelic> onSell)
        {
            _relic = relic;
            _refundCoins = refundCoins;
            _dragParent = dragParent;
            _equippedTray = equippedTray;
            _sellDropZone = sellDropZone;
            _sellZoneImg = sellZoneImg;
            _sellZoneText = sellZoneText;
            _font = font;
            _onInspect = onInspect;
            _onSell = onSell;
            _slotCanvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_dragging || _relic == null) return;
            _onInspect?.Invoke(_relic);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_relic == null || _dragParent == null) return;
            _dragging = true;
            if (_slotCanvasGroup != null) _slotCanvasGroup.alpha = 0.35f;

            CreateGhost();
            UpdateGhostPosition(eventData);

            if (_sellDropZone != null)
            {
                _sellDropZone.gameObject.SetActive(true);
                _sellDropZone.SetAsLastSibling();
            }
            if (_ghostRT != null) _ghostRT.SetAsLastSibling();
            UpdateSellZoneVisual(IsOverSellTarget(eventData));
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            UpdateGhostPosition(eventData);
            UpdateSellZoneVisual(IsOverSellTarget(eventData));
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            bool shouldSell = IsOverSellTarget(eventData);
            CleanupDragVisuals();

            if (shouldSell && _relic != null)
            {
                _onSell?.Invoke(_relic);
            }
        }

        private void OnDisable() => CleanupDragVisuals();

        private void OnDestroy() => CleanupDragVisuals();

        private void CreateGhost()
        {
            _ghostObj = XOUIBuilder.CreateUIObject("RelicDragGhost", _dragParent);
            _ghostRT = _ghostObj.GetComponent<RectTransform>();
            _ghostRT.SetAnchor(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _ghostRT.sizeDelta = new Vector2(180f, 108f);

            CanvasGroup cg = _ghostObj.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0.94f;

            Image bg = _ghostObj.AddComponent<Image>();
            bg.sprite = XOProceduralAssets.Button3DSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.Lerp(_relic.GetRarityColor(), Color.white, 0.58f);
            bg.raycastTarget = false;

            XOUIBuilder.CreateIconImage(_ghostRT, _relic.GetIcon(), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(40f, 40f));
            Text lbl = XOUIBuilder.CreateText(_ghostRT, _font, $"{_relic.name}\n+{_refundCoins}c", 13, FontStyle.Bold, TextAnchor.LowerCenter);
            lbl.rectTransform.offsetMin = new Vector2(6f, 8f);
            lbl.rectTransform.offsetMax = new Vector2(-6f, 0f);
        }

        private void UpdateGhostPosition(PointerEventData eventData)
        {
            if (_ghostRT == null || _dragParent == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_dragParent, eventData.position, eventData.pressEventCamera, out Vector2 localPos))
            {
                _ghostRT.anchoredPosition = localPos;
            }
        }

        private bool IsOverSellTarget(PointerEventData eventData)
        {
            if (_sellDropZone != null && _sellDropZone.gameObject.activeInHierarchy
                && RectTransformUtility.RectangleContainsScreenPoint(_sellDropZone, eventData.position, eventData.pressEventCamera))
            {
                return true;
            }

            if (_equippedTray != null
                && !RectTransformUtility.RectangleContainsScreenPoint(_equippedTray, eventData.position, eventData.pressEventCamera))
            {
                return true;
            }

            return false;
        }

        private void UpdateSellZoneVisual(bool armed)
        {
            if (_sellZoneImg != null)
            {
                _sellZoneImg.color = armed ? XOProceduralAssets.ColCoral : XOUIColors.Amber500;
            }
            if (_sellZoneText != null)
            {
                _sellZoneText.text = armed
                    ? $"Release to sell {_relic.name} (+{_refundCoins} coins)"
                    : $"Drag here or outside tray to sell (+{_refundCoins} coins)";
                _sellZoneText.color = Color.white;
            }
        }

        private void CleanupDragVisuals()
        {
            _dragging = false;
            if (_slotCanvasGroup != null) _slotCanvasGroup.alpha = 1f;
            if (_sellDropZone != null) _sellDropZone.gameObject.SetActive(false);
            if (_ghostObj != null)
            {
                Destroy(_ghostObj);
                _ghostObj = null;
                _ghostRT = null;
            }
        }
    }
}

