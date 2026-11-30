using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace XOPlayable.UI
{
    /// <summary>
    /// Captures touch/pointer drag-to-aim gestures across the board grid and resolves hovered cell coordinates.
    /// </summary>
    public class XOBoardDragAimHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform _gridRT;
        private GridLayoutGroup _gridLayout;
        private Func<int> _getBoardSize;
        private Action<int, int, Vector2> _onDragCell;
        private Action _onDragEnded;

        public float LastDragEndTime { get; private set; } = -10f;

        public void Initialize(
            RectTransform gridRT,
            GridLayoutGroup gridLayout,
            Func<int> getBoardSize,
            Action<int, int, Vector2> onDragCell,
            Action onDragEnded)
        {
            _gridRT = gridRT;
            _gridLayout = gridLayout;
            _getBoardSize = getBoardSize;
            _onDragCell = onDragCell;
            _onDragEnded = onDragEnded;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            DispatchDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            DispatchDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            LastDragEndTime = Time.unscaledTime;
            _onDragEnded?.Invoke();
        }

        private void DispatchDrag(PointerEventData eventData)
        {
            if (_gridRT == null || _gridLayout == null || _getBoardSize == null || eventData == null) return;
            int size = _getBoardSize();
            if (size <= 0) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_gridRT, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
                return;

            float cell = _gridLayout.cellSize.x;
            float gap = _gridLayout.spacing.x;
            float step = cell + gap;
            if (step <= 0.01f) return;

            float totalSpan = size * cell + (size - 1) * gap;
            int col = Mathf.FloorToInt((localPt.x + totalSpan * 0.5f) / step);
            int row = Mathf.FloorToInt((totalSpan * 0.5f - localPt.y) / step);

            if (row >= 0 && row < size && col >= 0 && col < size)
            {
                _onDragCell?.Invoke(row, col, eventData.position);
            }
        }
    }
}
