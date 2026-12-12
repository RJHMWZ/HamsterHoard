using UnityEngine;
using UnityEngine.UI;
using static HamsterHoard.HoardMenuStyle;
using static HamsterHoard.HoardView;

namespace HamsterHoard
{
    // Landscape HUD shares the portrait board, input surface and save state.
    internal sealed class HoardTable
    {
        readonly HoardView view;
        readonly HoardGame game;
        readonly HoardMenuStyle style;
        readonly RawImage background;
        readonly Texture2D welcome, table;
        readonly RectTransform left, right, frame;
        readonly Text phase, count, infoTitle, info, detail, speedText, movesTitle;
        readonly Image preview, portrait;
        readonly Button speed;
        readonly RectTransform[] arrows = new RectTransform[8];
        readonly Sprite[,] guests = new Sprite[3,3];
        readonly RectTransform[] controls;
        readonly Vector2[] origins;
        readonly Text result;
        readonly Image cursor, destination, guideFrom, guideTo;
        readonly RectTransform guideArrow;
        static readonly string[] Species = { "小鼠", "松鼠", "乌龟", "浣熊" };
        int remaining = -1, hover = -2;
        float side, resultStart;
        bool desktop;
        HoardPhase previous;
        internal bool Desktop => desktop;

        internal HoardTable(HoardView view, HoardGame game)
        {
            this.view = view;
            this.game = game;
            style = view.MenuStyle;
            var sheet = Resources.Load<Texture2D>("PantryGuests");
            // Equal frame sizes per row keep feet stable throughout the walk.
            int[] x = { 215, 624, 1033 }, y = { 389, 793, 1230 };
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                float unit = sheet.width / 1254f;
                var bounds = new Rect((x[col]-144)*unit, (1254-y[row])*unit, 288*unit, 380*unit);
                guests[row,col] = Sprite.Create(sheet, bounds, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            }
            welcome = Resources.Load<Texture2D>("PantryWelcome");
            table = Resources.Load<Texture2D>("PantryTable");
            background = HoardMenuStyle.Rect(view.Backdrop.transform.parent, "Bakery", new Rect()).gameObject.AddComponent<RawImage>();
            background.raycastTarget = false;
            background.transform.SetSiblingIndex(view.Backdrop.transform.GetSiblingIndex());
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;

            frame = HoardMenuStyle.Rect(view.BoardRoot, "Cookie tray", new Rect(-17,-15,586,717));
            frame.SetAsFirstSibling();
            style.Surface(frame, "Shadow", new Rect(-3,9,592,722), Shade);
            style.Surface(frame, "Crust", new Rect(0,0,586,717), Ink);
            style.Surface(frame, "Caramel", new Rect(4,4,578,708), Toast);
            style.Surface(frame, "Honey", new Rect(7,6,572,697), Honey);
            style.Surface(frame, "Velvet", new Rect(14,13,558,683), Hex(0x873843));
            style.Surface(frame, "Runway", new Rect(19,535,548,156), Hex(0xB94D47));
            for (int lane = 0; lane < 8; lane++)
            {
                float cx = Center(lane,0).x;
                if (lane > 0) style.Surface(frame, "Stitch", new Rect(cx + 258,555,2,129), Shade);
                var arrow = HoardMenuStyle.Rect(view.BoardRoot, "Incoming", new Rect(0,0,38,24));
                DrawArrow(arrow);
                arrows[lane] = arrow;
            }

            left = Card("Day", 460);
            right = Card("Field notes", 460);
            style.Surface(left,"Day ribbon",new Rect(20,24,288,72),Forest);
            style.Text(left,"城堡生命",new Rect(0,112,328,38),24,Ink,bold:true);
            style.Surface(left,"Rule",new Rect(38,220,252,3),Honey);
            movesTitle = style.Text(left,"剩余步数",new Rect(0,243,328,40),24,Ink,bold:true);
            phase = style.Text(left,"",new Rect(0,389,328,43),25,Forest,bold:true);
            style.Surface(right,"Wave ribbon",new Rect(20,24,288,72),Forest);
            count = style.Text(right,"",new Rect(22,24,284,72),28,Foam,bold:true);
            preview = Art(right,"Subject",new Rect(104,111,120,103),view.Art.Seed.Snack);
            infoTitle = style.Text(right,"",new Rect(14,218,300,45),26,Ink,bold:true);
            info = style.Text(right,"",new Rect(28,265,272,92),21,Dark);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            style.Surface(right,"Note",new Rect(24,370,280,60),Hex(0xF8D89C));
            detail = style.Text(right,"",new Rect(26,370,276,60),20,Ink,bold:true);
            speed = style.Action(right,"加速",new Rect(24,490,280,62),Honey,game.ToggleSpeed);
            speedText = speed.GetComponentInChildren<Text>();
            portrait = Art(left,"Defender",new Rect(115,285,98,96),view.Art.HamsterIdle);
            var hud = view.Hud.transform;
            left.SetAsFirstSibling();
            right.SetAsFirstSibling();
            controls = new[] {view.BoardRoot, (RectTransform)view.Hearts[0].transform.parent,
                (RectTransform)view.Swaps.transform.parent, view.Panels.DayLabel.rectTransform,
                (RectTransform)view.Pause.transform, (RectTransform)view.Panels.OpenCatalogue.transform,
                (RectTransform)view.Skip.transform};
            origins = System.Array.ConvertAll(controls, c => c.anchoredPosition);
            cursor = Highlight("Selected", Honey);
            destination = Highlight("Swap", Foam);
            guideFrom = Highlight("Drag from here", Hex(0xFFCA31));
            guideTo = Highlight("Move here", Color.white);
            guideArrow = HoardMenuStyle.Rect(view.BoardRoot,"Guide direction",new Rect(0,0,38,24));
            DrawArrow(guideArrow);
            result = style.Text(hud,"",new Rect(-20,413,640,104),48,Hex(0xFFE58D),bold:true);
            var outline = result.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(3,-3);
            result.enabled = false;
        }

        void DrawArrow(RectTransform arrow)
        {
            for (int i = 0; i < 2; i++)
                style.Surface(arrow,"Edge",new Rect(i*14-2,7,28,14),Ink).rectTransform.localEulerAngles =
                    Vector3.forward * (i == 0 ? 39 : -39);
            for (int i = 0; i < 2; i++)
                style.Surface(arrow,"Chevron",new Rect(i*14,8,24,9),Hex(0xFFE476)).rectTransform.localEulerAngles =
                    Vector3.forward * (i == 0 ? 39 : -39);
        }

        Image Highlight(string name, Color color)
        {
            var image = Art(view.BoardRoot, name, new Rect(0,0,78,78), view.MergeRing);
            image.color = color;
            image.enabled = false;
            return image;
        }

        RectTransform Card(string title, float height)
        {
            var card = (RectTransform)style.Panel(view.Hud.transform,title,328,height).transform;
            return card;
        }

        internal Sprite Enemy(Neighbor kind, int step) => kind == Neighbor.Mouse ? view.Art.Enemy(step) :
            guests[(int)kind-1, (step & 1) == 0 ? 0 : 1 + (step >> 1 & 1)];

        internal void Dispose()
        {
            foreach (Sprite frameSprite in guests) Object.Destroy(frameSprite);
        }

        internal void Layout(float ratio)
        {
            float width = Height * ratio;
            desktop = width >= 1480;
            background.gameObject.SetActive(desktop);
            view.Backdrop.enabled = !desktop;
            view.MainMenu.Layout(desktop, width);
            view.Panels.LayoutDesktop(desktop);
            frame.gameObject.SetActive(desktop);
            left.gameObject.SetActive(desktop);
            right.gameObject.SetActive(desktop);
            side = Mathf.Clamp(width * .319f, 565, 662);
            left.anchoredPosition = new Vector2(-side,36);
            right.anchoredPosition = new Vector2(side,36);
            void Place(int i, float x, float y, float scale)
            {
                controls[i].anchoredPosition = desktop ? new Vector2(x,y) : origins[i];
                controls[i].localScale = Vector3.one * (desktop ? scale : 1);
            }
            Place(0,0,6,1.245f);
            Place(1,-side,82,1.52f);
            Place(2,-side,-66,1.32f);
            Place(3,-side,206,1.32f);
            Place(4,-side-94,-256,1.4f);
            Place(5,-side+44,-256,1.4f);
            Place(6,side,355,1.32f);
            controls[2].gameObject.SetActive(!desktop || game.Phase != HoardPhase.Battle);
            view.Panels.DayLabel.GetComponent<Outline>().enabled = !desktop;
            if (game.Board != null) Draw();
        }

        internal void Draw()
        {
            bool battle = game.Phase == HoardPhase.Battle;
            bool prepare = game.Phase == HoardPhase.Prepare;
            bool guide = game.CanInteract && (game.Guide == 1 || game.Guide == 2);
            guideFrom.enabled = guideTo.enabled = guide;
            guideArrow.gameObject.SetActive(guide);
            if (guide)
            {
                var from = game.Guide == 1 ? HoardBoard.GuideSource : HoardBoard.GuideTarget;
                var to = game.Guide == 1 ? HoardBoard.GuideTarget : HoardBoard.GuideMove;
                guideFrom.rectTransform.anchoredPosition = Center(from.Col,from.Row);
                guideTo.rectTransform.anchoredPosition = Center(to.Col,to.Row);
                guideArrow.localEulerAngles = Vector3.forward * (game.Guide == 1 ? 0 : -90);
            }
            if (game.Phase == HoardPhase.Results && previous == HoardPhase.Battle)
            {
                result.text = HoardPanels.FormatDay(game.WaveIndex+1) + "  守住了！";
                resultStart = view.Clock;
                result.enabled = true;
            }
            else if (game.Phase != HoardPhase.Results) result.enabled = false;
            previous = game.Phase;
            hover = -2;
            remaining = -1;
            for (int lane = 0; lane < 8; lane++)
                arrows[lane].gameObject.SetActive(prepare && view.EntryTabs[lane].color == Color.white);
            if (!desktop) return;
            bool home = game.Phase == HoardPhase.Home;
            background.texture = home ? welcome : table;
            float aspect = (float)Screen.width / Screen.height;
            float ratio = aspect * background.texture.height / background.texture.width;
            float w = Mathf.Min(1,ratio), h = Mathf.Min(1,1/ratio);
            background.uvRect = new Rect((1-w)*.5f,(1-h)*.5f,w,h);
            if (home) return;
            int total = 0;
            foreach (var arrival in game.Wave.Arrivals) total += arrival.Count;
            count.text = $"来敌  {total} 只";
            controls[2].gameObject.SetActive(!battle);
            portrait.gameObject.SetActive(battle);
            movesTitle.text = battle ? "自动防守中" : "剩余步数";
            phase.text = battle ? "点击曲奇切换朝向" : game.Swaps == 1 ? "最后一步" : "步数用完后开战";
            speed.gameObject.SetActive(battle);
            speedText.text = game.FastBattle ? "速度  ×2    [F]" : "速度  ×1    [F]";
            if (battle) UpdateCount();
            Inspect(-1);
        }

        void UpdateCount()
        {
            int n = game.Battle.Pending + game.Battle.Guests.Count;
            if (remaining == n) return;
            remaining = n;
            count.text = $"剩余  {n} 只";
            movesTitle.text = game.FastBattle ? "双倍速度" : "正常速度";
        }

        void Inspect(int index)
        {
            if (index == hover) return;
            hover = index;
            if (index < 0)
            {
                Neighbor first = game.Wave.Arrivals.Length > 0 ? game.Wave.Arrivals[0].Kind : Neighbor.Mouse;
                preview.sprite = Enemy(first,0);
                bool defending = game.Phase == HoardPhase.Battle;
                infoTitle.text = defending ? "守住饼干城堡" : "首批来敌 · " + Species[(int)first];
                info.text = defending ? "每漏过一只敌人，\n城堡就失去一颗心。" : "金色箭头标出了入口。\n把瓜子连发器放在同列。";
                detail.text = defending ? "按 Esc 暂停" : "悬停查看道具";
                return;
            }
            var cell = Cell.FromIndex(index);
            var tile = game.Board[cell];
            int i = (int)tile.Kind - 1;
            preview.sprite = view.Art.Tile(tile);
            infoTitle.text = tile.Level == 0 ? HoardCatalogue.Tabs[i] : $"{HoardCatalogue.Names[i]}  Lv.{tile.Level}";
            info.text = tile.Level == 0 ? $"横向或纵向连成三个，\n合成{HoardCatalogue.Names[i]}。" : HoardCatalogue.Notes[i];
            if (tile.ChestMoves > 0) detail.text = $"点击领取 {tile.ChestMoves} 步";
            else if (tile.Level == 0) detail.text = "拖动交换相邻格";
            else
            {
                var stats = game.Level.Stats(tile,game.Perks);
                detail.text = tile.Kind switch
                {
                    Snack.Seed => $"伤害 {stats.Damage:0.#}  ·  射程 {stats.Range:g} 格",
                    Snack.Cookie => (tile.FacesLeft ? "向左" : "向右") + $"  ·  伤害 {stats.Damage:0.#}",
                    Snack.Jelly => $"减速 {stats.Slow:0%}  ·  半径 {stats.AreaRadius:g} 格",
                    _ => $"耐久 {(game.Battle?.Durability(cell) ?? stats.Durability):0.#}"
                };
            }
        }

        internal void Tick()
        {
            if (!view.Hud.activeInHierarchy) return;
            if (guideFrom.enabled)
            {
                float pulse = Mathf.Repeat(view.Clock,1);
                guideFrom.rectTransform.localScale = Vector3.one * (1 + .07f*Mathf.Sin(pulse*Mathf.PI*2));
                guideArrow.anchoredPosition = Vector2.Lerp(guideFrom.rectTransform.anchoredPosition,
                    guideTo.rectTransform.anchoredPosition, Mathf.Lerp(.32f,.72f,pulse));
            }
            if (result.enabled)
            {
                float t = Mathf.Clamp01((view.Clock-resultStart)/.85f);
                result.rectTransform.localScale = Vector3.one * (.82f + .18f*Mathf.SmoothStep(0,1,t*4) + .06f*Mathf.Sin(t*Mathf.PI));
                result.canvasRenderer.SetAlpha(Mathf.Clamp01((1-t)*6));
            }
            if (game.Phase == HoardPhase.Prepare)
                for (int lane = 0; lane < arrows.Length; lane++)
                    arrows[lane].anchoredPosition = new Vector2(Center(lane,0).x, -314+5*Mathf.Sin(view.Clock*5));
            if (desktop && game.Phase == HoardPhase.Battle)
            {
                portrait.sprite = view.Hamster.sprite;
                UpdateCount();
            }
            cursor.enabled = destination.enabled = false;
            if (!game.CanTapBoard || !Input.mousePresent || guideFrom.enabled) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view.BoardRoot,Input.mousePosition,null,out var local);
            Cell cell = CellAt(local);
            bool valid = cell.Valid && game.Board[cell].Kind != Snack.Empty &&
                (game.CanUseBoard || !game.Board[cell].Stashes);
            if (desktop) Inspect(valid ? cell.Index : -1);
            if (!game.CanInteract) return;
            if (game.Pointer.Dragging(out Cell from, out Cell to))
            {
                cursor.enabled = true;
                cursor.rectTransform.anchoredPosition = Center(from.Col,from.Row);
                destination.enabled = valid && to.Valid && !from.Equals(to);
                if (!destination.enabled) return;
                destination.rectTransform.anchoredPosition = Center(to.Col,to.Row);
                destination.color = game.AllowsSwap(from,to) ? Foam : Hex(0xFA5936);
            }
            else if (valid && desktop)
            {
                cursor.enabled = true;
                cursor.rectTransform.anchoredPosition = Center(cell.Col,cell.Row);
            }
        }
    }
}
