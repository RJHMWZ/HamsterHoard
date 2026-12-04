using UnityEngine;
using UnityEngine.EventSystems;

namespace HamsterHoard
{
    public class HoardPointer : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IDragHandler
    {
        public HoardGame Game;
        RectTransform area;
        int? owner;
        Vector2 origin;
        Cell source;
        const float DragDistance = .24f;

        void Awake() => area = (RectTransform)transform;

        public void ResetGesture() => owner = null;

        public void OnPointerDown(PointerEventData input)
        {
            if (owner.HasValue || !Game.CanInteract || input.button != PointerEventData.InputButton.Left) return;
            if (!Local(input, out origin)) return;
            source = At(origin);
            if (!source.Valid) return;
            owner = input.pointerId;
        }

        public void OnInitializePotentialDrag(PointerEventData input) => input.useDragThreshold = false;

        public void OnDrag(PointerEventData input)
        {
            if (owner != input.pointerId || !Local(input, out Vector2 local)) return;
            Cell dragTarget = Destination(local);
            Game.ShowDrag(source, dragTarget);
        }

        public void OnPointerUp(PointerEventData input)
        {
            if (owner != input.pointerId) return;
            owner = null;
            Game.ShowDrag(null, null);
            if (!Game.CanInteract || Canceled(input.pointerId) || !Local(input, out Vector2 local)) return;
            Cell target = Destination(local);
            if (!At(local).Valid || !target.Valid) return;
            if (source.Equals(target)) Game.Tap(source);
            else Game.Swap(source, target);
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
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, input.position, input.pressEventCamera, out local);

        Cell At(Vector2 local)
        {
            Rect rect = area.rect;
            if (!rect.Contains(local)) return new Cell(-1, -1);
            return new Cell(Mathf.FloorToInt((rect.yMax - local.y) / (rect.height / HoardBoard.Rows)),
                            Mathf.FloorToInt((local.x - rect.xMin) / (rect.width / HoardBoard.Cols)));
        }

        Cell Destination(Vector2 local)
        {
            Vector2 delta = local - origin;
            if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) < area.rect.width / HoardBoard.Cols * DragDistance)
                return source;
            return Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
                ? new Cell(source.Row, source.Col + (delta.x > 0 ? 1 : -1))
                : new Cell(source.Row + (delta.y > 0 ? -1 : 1), source.Col);
        }
    }
}
