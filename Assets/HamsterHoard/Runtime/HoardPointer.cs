using UnityEngine;
using UnityEngine.EventSystems;

namespace HamsterHoard
{
    public class HoardPointer : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public HoardGame Game;
        int? owner;
        Vector2 origin;
        Cell source;
        const float DragDistance = .24f;

        public void ResetGesture()
        {
            owner = null;
            Game.View.Harbor?.Point(null);
        }

        public void OnDrag(PointerEventData input)
        {
            if (owner != input.pointerId || !Game.CanInteract || !Local(input, out var local)) return;
            Cell target = Destination(local);
            Game.View.Harbor.Point(source, HoardView.CellAt(local).Valid && Game.Board.CanSwap(source, target)
                ? target : (Cell?)null);
        }

        internal bool Dragging(out Cell from, out Cell to)
        {
            from = source;
            to = source;
            if (!owner.HasValue || owner.Value >= 0) return false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Game.View.BoardRoot, Input.mousePosition, null, out var point);
            to = Destination(point);
            return true;
        }

        public void OnPointerDown(PointerEventData input)
        {
            if (owner.HasValue || !Game.CanTapBoard || input.button != PointerEventData.InputButton.Left) return;
            if (!Local(input, out origin)) return;
            source = HoardView.CellAt(origin);
            if (!source.Valid || (!Game.CanUseBoard && !Game.Board[source].IsCookieLauncher)) return;
            owner = input.pointerId;
            Game.View.Harbor.Point(source);
        }

        public void OnPointerUp(PointerEventData input)
        {
            if (owner != input.pointerId) return;
            ResetGesture();
            if (!Game.CanTapBoard || Canceled(input.pointerId) || !Local(input, out Vector2 local)) return;
            Cell target = Destination(local);
            Cell released = HoardView.CellAt(local);
            if (!released.Valid || !target.Valid) return;
            if (!source.Equals(target)) Game.Swap(source, target);
            else if (source.Equals(released)) Game.TapCell(source);
        }

        static bool Canceled(int pointerId)
        {
            if (pointerId < 0) return false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.fingerId == pointerId) return touch.phase == TouchPhase.Canceled;
            }
            return false;
        }

        bool Local(PointerEventData input, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Game.View.BoardRoot, input.position, input.pressEventCamera, out local);

        Cell Destination(Vector2 local)
        {
            Vector2 delta = local - origin;
            Rect cell = HoardView.CellRect(source);
            delta = new Vector2(delta.x / cell.width, delta.y / cell.height);
            if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) < DragDistance)
                return source;
            return Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
                ? new Cell(source.Row, source.Col + (delta.x > 0 ? 1 : -1))
                : new Cell(source.Row + (delta.y > 0 ? -1 : 1), source.Col);
        }
    }
}
