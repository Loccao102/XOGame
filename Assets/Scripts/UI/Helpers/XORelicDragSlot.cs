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
        private int _slotIndex;
        private int _refundCoins;
        private RectTransform _dragParent;
        private RectTransform _equippedTray;
        private RectTransform _sellDropZone;
        private Image _sellZoneImg;
        private Text _sellZoneText;
        private Font _font;
        private Action<CaroRelic> _onInspect;
        private Action<CaroRelic> _onSell;
        private Action<int, int> _onReorder;

        private GameObject _ghostObj;
        private RectTransform _ghostRT;
        private CanvasGroup _slotCanvasGroup;
        private bool _dragging;

        public void Configure(
            CaroRelic relic,
            int slotIndex,
            int refundCoins,
            RectTransform dragParent,
            RectTransform equippedTray,
            RectTransform sellDropZone,
            Image sellZoneImg,
            Text sellZoneText,
            Font font,
            Action<CaroRelic> onInspect,
            Action<CaroRelic> onSell,
            Action<int, int> onReorder = null)
        {
            _relic = relic;
            _slotIndex = slotIndex;
            _refundCoins = refundCoins;
            _dragParent = dragParent;
            _equippedTray = equippedTray;
            _sellDropZone = sellDropZone;
            _sellZoneImg = sellZoneImg;
            _sellZoneText = sellZoneText;
            _font = font;
            _onInspect = onInspect;
            _onSell = onSell;
            _onReorder = onReorder;
            _slotCanvasGroup = GetComponent<CanvasGroup>();
            if (_slotCanvasGroup == null) _slotCanvasGroup = gameObject.AddComponent<CanvasGroup>();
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
            int targetSlot = shouldSell ? -1 : FindTrayDropIndex(eventData);
            CleanupDragVisuals();

            if (shouldSell && _relic != null)
            {
                _onSell?.Invoke(_relic);
            }
            else if (targetSlot >= 0 && targetSlot != _slotIndex)
            {
                _onReorder?.Invoke(_slotIndex, targetSlot);
            }
        }

        private int FindTrayDropIndex(PointerEventData eventData)
        {
            if (_equippedTray == null || _equippedTray.childCount == 0) return -1;
            int closestIdx = -1;
            float bestDist = float.MaxValue;
            int maxValid = Mathf.Max(0, XORoguelikeRunManager.EquippedRelics.Count - 1);

            for (int i = 0; i <= maxValid && i < _equippedTray.childCount; i++)
            {
                RectTransform childRT = _equippedTray.GetChild(i) as RectTransform;
                if (childRT == null) continue;
                Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, childRT.position);
                float dist = Mathf.Abs(eventData.position.x - screenPos.x);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    closestIdx = i;
                }
            }
            return closestIdx;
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
            string ghostLabel = _onSell != null ? $"{_relic.name}\n+{_refundCoins}c" : _relic.name;
            Text lbl = XOUIBuilder.CreateText(_ghostRT, _font, ghostLabel, 13, FontStyle.Bold, TextAnchor.LowerCenter);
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
            if (_onSell == null)
            {
                return false;
            }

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
                    : $"Drag left/right in tray to reorder · Drag here to sell (+{_refundCoins}c)";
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

