using UnityEngine;
using UnityEngine.UI;
using static HamsterHoard.HoardView;
using static HamsterHoard.HoardMenuStyle;

namespace HamsterHoard
{
    // Coordinates here are in the same safe-area stage as the board. All decoration
    // ignores raycasts, including the forecast and the selection under a held finger.
    internal sealed class HarborHud
    {
        readonly HoardView view;
        readonly Image[] threats = new Image[HoardBoard.Cols];
        readonly Text[] counts = new Text[HoardBoard.Cols];
        readonly Image[] paths = new Image[HoardBoard.Cols];
        readonly int[] arrivals = new int[HoardBoard.Cols];
        readonly Neighbor[] first = new Neighbor[HoardBoard.Cols];
        readonly Text heading, detail, counter;
        readonly RectTransform selection, destination;
        readonly Image badge;
        int lanes, lastRemaining = -1;
        bool fighting;

        internal HarborHud(HoardView view)
        {
            this.view = view;
            var style = view.MenuStyle;
            var hud = view.Hud.transform;
            var board = view.BoardRoot;
            Image Under(Transform parent, string name, Rect r, Color color)
            {
                var surface = style.Surface(parent, name, r, color);
                surface.transform.SetAsFirstSibling();
                return surface;
            }

            var frame = new Rect(-12, -8, BoardWidth + 24, BoardHeight + 15);
            Under(board, "Hull", frame, Ink);
            var rail = Art(board, "Timber rail", frame, view.Art.Rail);
            rail.preserveAspect = false;
            rail.transform.SetSiblingIndex(view.FieldMat.transform.GetSiblingIndex() + 1);
            for (int i = 0; i < threats.Length; i++)
            {
                var column = CellRect(new Cell(0, i));
                float x = column.center.x;
                var tab = view.EntryTabs[i].rectTransform;
                tab.sizeDelta = EntryTabSize;
                var row = tab.parent;
                paths[i] = style.Surface(row, "Approach", new Rect(x - 26, BoardHeight + 17, 52, 90),
                    new Color(1, .71f, .17f, .19f));
                threats[i] = Art(row, "Scout", new Rect(x - 26, BoardHeight + 21, 52, 49), null);
                counts[i] = style.Text(row, "", new Rect(x - 35, BoardHeight + 62, 70, 32), 21, Foam, bold: true);
                Stroke(counts[i], 1.8f);
            }
            selection = Marker("Selected", Honey);
            destination = Marker("Destination", Mint);

            Under(hud, "Day", new Rect(24, 23, 166, 66), Ink);
            var hearts = (RectTransform)view.Hearts[0].transform.parent;
            PlaceUiRect(hearts, new Rect(202, 23, 204, 66));
            Under(hearts, "Beacon integrity", new Rect(0, 0, 204, 66), Ink);
            for (int i = 0; i < view.Hearts.Length; i++)
                PlaceUiRect(view.Hearts[i].rectTransform, new Rect(12 + 37 * i, 16, 33, 33));
            PlaceUiRect((RectTransform)view.Pause.transform, new Rect(514, 23, 62, 66));
            var pause = view.Pause.GetComponentInChildren<Text>();
            pause.enabled = false;
            for (int i = 0; i < 2; i++)
            {
                var bar = HoardMenuStyle.Rect(view.Pause.transform, "Pause bar", new Rect(20 + i * 15, 20, 8, 26))
                    .gameObject.AddComponent<Image>();
                bar.color = Foam;
                bar.raycastTarget = false;
            }

            PlaceUiRect((RectTransform)view.Skip.transform, new Rect(467, 101, 107, 53));
            view.Skip.image.sprite = HoardPanels.PanelShape;
            view.Skip.image.type = Image.Type.Sliced;
            view.Skip.image.color = Ink;
            var skip = view.Skip.GetComponentInChildren<Text>();
            skip.text = "跳过教学";
            skip.fontSize = 20;
            skip.color = Foam;
            skip.horizontalOverflow = HorizontalWrapMode.Overflow;
            skip.verticalOverflow = VerticalWrapMode.Overflow;
            // The tutorial shares the status line instead of covering playable cells.
            view.TipBox.SetParent(hud, false);
            var bubble = view.TipBox.GetComponent<Image>();
            bubble.sprite = HoardPanels.PanelShape;
            bubble.type = Image.Type.Sliced;
            bubble.color = Color.clear;
            bubble.raycastTarget = false;
            view.TipLabel.fontSize = 23;
            view.TipLabel.fontStyle = FontStyle.Normal;
            view.TipLabel.color = Foam;
            view.TipLabel.alignment = TextAnchor.MiddleLeft;
            view.TipArrow.fontSize = 43;
            view.TipArrow.color = Foam;
            view.TipArrow.fontStyle = FontStyle.Bold;
            view.TipArrow.horizontalOverflow = HorizontalWrapMode.Overflow;
            view.TipArrow.verticalOverflow = VerticalWrapMode.Overflow;
            Stroke(view.TipArrow, 2.5f);

            Under(hud, "Deck", new Rect(21, 983, 558, 112), Ink);
            badge = view.Swaps.transform.parent.GetComponent<Image>();
            PlaceUiRect(badge.rectTransform, new Rect(32, 993, 124, 92));
            badge.sprite = HoardPanels.PanelShape;
            badge.type = Image.Type.Sliced;
            badge.preserveAspect = false;
            badge.color = Honey;
            counter = style.Text(badge.transform, "剩余步数", new Rect(0, 5, 124, 30), 18, Ink, bold: true);
            PlaceUiRect(view.Swaps.rectTransform, new Rect(6, 28, 112, 59));
            view.Swaps.fontSize = 43;
            view.Swaps.color = Ink;
            view.Swaps.fontStyle = FontStyle.Normal;
            heading = style.Text(hud, "", new Rect(179, 992, 385, 46), 28, Honey, TextAnchor.MiddleLeft, true);
            detail = style.Text(hud, "", new Rect(179, 1037, 385, 43), 21, Foam, TextAnchor.MiddleLeft);
        }

        static void Stroke(Text text, float size)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(size, -size);
            outline.useGraphicAlpha = false;
        }

        RectTransform Marker(string name, Color color)
        {
            var marker = HoardMenuStyle.Rect(view.BoardRoot, name, new Rect(0, 0, BoardWidth, BoardHeight));
            var outline = view.MenuStyle.Surface(marker, "Border", new Rect(0, 0, 66, 66), color);
            outline.fillCenter = false;
            outline.pixelsPerUnitMultiplier = 4;
            outline.rectTransform.anchoredPosition = Vector2.zero;
            marker.gameObject.SetActive(false);
            return marker;
        }

        public void Point(Cell? from, Cell? to = null)
        {
            Show(selection, from);
            Show(destination, to);
            void Show(RectTransform marker, Cell? cell)
            {
                marker.gameObject.SetActive(cell.HasValue);
                if (cell.HasValue) marker.anchoredPosition = Center(cell.Value.Col, cell.Value.Row);
            }
        }

        public void Draw(HoardGame game, int incoming)
        {
            lanes = incoming;
            fighting = game.Phase == HoardPhase.Battle;
            bool planning = game.Phase == HoardPhase.Prepare || game.Phase == HoardPhase.Resolve;
            if (view.FieldMat is HoardGiftBoxTray water) water.ShowLanes(fighting ? lanes : 0);
            System.Array.Clear(arrivals, 0, arrivals.Length);
            int total = 0;
            foreach (Arrival a in game.Wave.Arrivals)
            {
                if (arrivals[a.Lane] == 0) first[a.Lane] = a.Kind;
                arrivals[a.Lane] += a.Count;
                total += a.Count;
            }
            for (int lane = 0; lane < threats.Length; lane++)
            {
                bool visible = planning && arrivals[lane] > 0;
                threats[lane].enabled = paths[lane].enabled = counts[lane].enabled = visible;
                if (!visible) continue;
                threats[lane].sprite = view.Art.Scouts[(int)first[lane]];
                counts[lane].text = "×" + arrivals[lane];
            }

            counter.text = fighting ? "剩余海怪" : "剩余步数";
            badge.color = fighting ? Mint : Honey;
            lastRemaining = -1;
            detail.enabled = !(game.CanInteract && (game.Guide == 1 || game.Guide == 2));
            if (game.Phase == HoardPhase.Lost)
            {
                heading.text = "灯塔失守";
                detail.text = "换个阵型，再试一次";
            }
            else if (fighting)
            {
                heading.text = "守塔中";
                detail.text = "轻点红螺炮，切换左右朝向";
            }
            else if (game.Phase == HoardPhase.Results || game.Phase == HoardPhase.Perk)
            {
                heading.text = "守住了！";
                detail.text = "下一波海怪正在靠近";
            }
            else
            {
                heading.text = "备战   ·   " + total + " 只海怪来袭";
                detail.text = game.Swaps == 1 ? "最后一步，换位后自动开战" : "对准海怪布阵，步数用完开战";
            }
        }

        public void Tick(float clock)
        {
            if (!view.Hud.activeInHierarchy) return;
            float pulse = 1 + .12f * Mathf.Sin(clock * 5);
            for (int i = 0; i < threats.Length; i++)
                if ((lanes & 1 << i) != 0) view.EntryTabs[i].rectTransform.localScale = Vector3.one * pulse;
            if (view.TipArrow.enabled)
            {
                view.TipArrow.transform.localScale = Vector3.one * pulse;
                view.TipArrow.color = Color.Lerp(Honey, Foam, .5f + .5f * Mathf.Sin(clock * 5));
            }
            for (int i = 0; i < threats.Length; i++)
                if (threats[i].enabled) threats[i].rectTransform.localEulerAngles = Vector3.forward * (5 * Mathf.Sin(clock * 4 + i));
        }

        public void Remaining(HoardBattle battle)
        {
            int remaining = battle.Pending + battle.Guests.Count;
            if (!fighting || remaining == lastRemaining) return;
            lastRemaining = remaining;
            view.DrawMoveCount(remaining);
        }
    }
}
