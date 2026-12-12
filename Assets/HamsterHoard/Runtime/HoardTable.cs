using UnityEngine;
using UnityEngine.UI;
using static HamsterHoard.HoardMenuStyle;
using static HamsterHoard.HoardView;

namespace HamsterHoard
{
    // Both orientations share one board, roster and set of controls.
    internal sealed class HoardTable
    {
        readonly HoardView view;
        readonly HoardGame game;
        readonly HoardMenuStyle style;
        readonly RawImage background;
        readonly Texture2D welcome, table;
        readonly RectTransform day, dayBand, roster, waveBand, inspector, moves;
        readonly Text waveTitle, infoTitle, detail, speedText;
        readonly Image preview;
        readonly Button speed;
        readonly RectTransform[] arrows = new RectTransform[HoardBoard.Cols];
        readonly Image[] lanes = new Image[HoardBoard.Cols];
        readonly HoardTray[] hatches = new HoardTray[HoardBoard.Cols];
        readonly Sprite[,] guests = new Sprite[3,3];
        const int SpeciesCount = (int)Neighbor.Raccoon + 1;
        readonly int[] counts = new int[SpeciesCount];
        readonly int[] shown = new int[SpeciesCount];
        readonly float[] pulseUntil = new float[SpeciesCount];
        const float PulseDuration = .24f;
        readonly Image[] icons = new Image[SpeciesCount];
        readonly Text[] amounts = new Text[SpeciesCount];
        readonly Text result;
        readonly Image cursor, destination, guideFrom, guideTo;
        readonly RectTransform guideArrow;
        int hover = -1, durability;
        float resultStart;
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
            welcome = Resources.Load<Texture2D>("BakeryLight");
            table = Resources.Load<Texture2D>("PantryTable");
            background = HoardMenuStyle.Rect(view.Backdrop.transform.parent, "Bakery", new Rect()).gameObject.AddComponent<RawImage>();
            background.raycastTarget = false;
            background.transform.SetSiblingIndex(view.Backdrop.transform.GetSiblingIndex());
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;

            view.Backdrop.enabled = false;

            var frame = HoardMenuStyle.Rect(view.BoardRoot, "Cookie tray", new Rect(-17,-15,586,717));
            frame.SetAsFirstSibling();
            style.Surface(frame, "Shadow", new Rect(-3,9,592,722), Shade);
            style.Surface(frame, "Crust", new Rect(0,0,586,717), Ink);
            style.Surface(frame, "Caramel", new Rect(4,4,578,708), Toast);
            style.Surface(frame, "Honey", new Rect(7,6,572,697), Honey);
            style.Surface(frame, "Inset", new Rect(14,13,558,683), Dark);
            style.Surface(frame, "Felt", new Rect(18,535,550,156), Hex(0x245047));
            HoardTray.Attach(view.FieldMat,false);
            for (int lane = 0; lane < arrows.Length; lane++)
            {
                float cx = frame.rect.width / 2 + Center(lane,0).x;
                lanes[lane] = style.Surface(frame, "Lane", new Rect(cx-31,555,62,129), Forest);
                hatches[lane] = HoardTray.Attach(view.EntryTabs[lane],true);
                var arrow = HoardMenuStyle.Rect(view.BoardRoot, "Incoming", new Rect(0,0,38,24));
                DrawArrow(arrow);
                arrows[lane] = arrow;
            }

            var hud = view.Hud.transform;
            day = (RectTransform)style.Panel(hud,"Day",256,216).transform;
            dayBand = style.Surface(day,"Day ribbon",new Rect(),Forest).rectTransform;
            day.SetAsFirstSibling();
            moves = (RectTransform)view.Swaps.transform.parent;
            var notes = HoardMenuStyle.Rect(hud,"Field notes",new Rect(0,0,Width,Height));
            roster = (RectTransform)style.Panel(notes,"Visitors",256,216).transform;
            waveBand = style.Surface(roster,"Wave ribbon",new Rect(),Forest).rectTransform;
            waveTitle = style.Text(roster,"",new Rect(),27,Foam,bold:true);
            for (int i = 0; i < SpeciesCount; i++)
            {
                icons[i] = Art(roster,"Visitor",new Rect(),Enemy((Neighbor)i,0));
                amounts[i] = style.Text(roster,"",new Rect(),24,Ink,bold:true);
            }
            speed = style.Action(notes,"加速",new Rect(0,0,115,56),Honey,game.ToggleSpeed);
            speedText = speed.GetComponentInChildren<Text>();
            speedText.rectTransform.anchoredPosition += Vector2.right * 17;
            for (int i = 0; i < 2; i++)
            {
                var mark = HoardMenuStyle.Rect(speed.transform,"Fast forward",new Rect(10+12*i,14,38,24));
                DrawArrow(mark);
                mark.localScale = Vector3.one * .59f;
                mark.localEulerAngles = Vector3.back * 90;
            }
            inspector = (RectTransform)style.Panel(notes,"Selected device",300,106).transform;
            preview = Art(inspector,"Subject",new Rect(19,23,57,60),view.Art.Seed.Snack);
            infoTitle = style.Text(inspector,"",new Rect(82,20,196,32),21,Ink,TextAnchor.MiddleLeft,true);
            detail = style.Text(inspector,"",new Rect(82,53,196,30),18,Forest,TextAnchor.MiddleLeft);
            inspector.gameObject.SetActive(false);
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
            view.MainMenu.Layout(desktop, width);
            view.Panels.LayoutDesktop(desktop);
            var hearts = (RectTransform)view.Hearts[0].transform.parent;
            var label = view.Panels.DayLabel;
            label.GetComponent<Outline>().enabled = false;
            Rect band;
            if (desktop)
            {
                float side = Mathf.Clamp(width * .305f,550,642);
                day.sizeDelta = roster.sizeDelta = new Vector2(256,216);
                band = new Rect(21,21,214,53);
                PlaceUiRect(dayBand,band);
                Place(day,-side,70);
                Place(roster,side,70);
                Place(inspector,side,-113);
                Place(view.BoardRoot,0,6,1.245f);
                Place(label.rectTransform,-side,131,1.18f);
                Place(hearts,-side,74,1.26f);
                Place(moves,-side,25,1.12f);
                Place((RectTransform)view.Pause.transform,-side-69,-95,1.35f);
                Place((RectTransform)view.Panels.OpenCatalogue.transform,-side+46,-95,1.35f);
                Place((RectTransform)view.Skip.transform,side,233,1.25f);
                Place((RectTransform)speed.transform,-side,13);
            }
            else
            {
                // The compact display uses the same two plaques, above and below the board.
                day.sizeDelta = new Vector2(208,122);
                roster.sizeDelta = new Vector2(464,90);
                band = new Rect(19,19,92,50);
                PlaceUiRect(dayBand,new Rect(19,19,170,43));
                Place(day,0,482);
                Place(roster,0,-498);
                Place(view.BoardRoot,0,-8);
                Place(label.rectTransform,0,503);
                Place(hearts,0,460);
                Place(moves,211,509,1.1f);
                Place((RectTransform)view.Pause.transform,-246,497,1.1f);
                Place((RectTransform)view.Panels.OpenCatalogue.transform,-167,497,1.1f);
                Place((RectTransform)view.Skip.transform,211,430);
                Place((RectTransform)speed.transform,211,497);
            }
            PlaceUiRect(waveBand,band);
            PlaceUiRect(waveTitle.rectTransform,band);
            waveTitle.fontSize = desktop ? 27 : 22;
            if (game.Board != null) Draw();
        }

        static void Place(RectTransform rect,float x,float y,float scale = 1)
        {
            rect.anchoredPosition = new Vector2(x,y);
            rect.localScale = Vector3.one * scale;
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
            Inspect(-1);
            bool home = game.Phase == HoardPhase.Home;
            background.texture = home ? welcome : table;
            float aspect = (float)Screen.width / Screen.height;
            float ratio = aspect * background.texture.height / background.texture.width;
            float w = Mathf.Min(1,ratio), h = Mathf.Min(1,1/ratio);
            // On a tall screen retain the illustrated side of the table instead of a blank wood strip.
            float crop = Mathf.Lerp(.5f,home ? .91f : .045f,Mathf.InverseLerp(1.4f,.8f,aspect));
            background.uvRect = new Rect((1-w)*crop,(1-h)*.5f,w,h);
            if (home) return;
            if (!battle)
            {
                int previewLanes = 0;
                foreach (var arrival in game.Wave.Arrivals) previewLanes |= 1 << arrival.Lane;
                Entrances(previewLanes,null);
            }
            for (int lane = 0; lane < arrows.Length; lane++)
                arrows[lane].gameObject.SetActive(prepare && hatches[lane].Lit);
            moves.gameObject.SetActive(!battle);
            speed.gameObject.SetActive(battle);
            speedText.text = game.FastBattle ? "×2" : "×1";
            waveTitle.text = battle ? "剩余" : "来敌";
            UpdateRoster(true);
        }

        internal void Entrances(int mask, float[] open)
        {
            for (int lane = 0; lane < lanes.Length; lane++)
            {
                bool active = (mask & (1 << lane)) != 0;
                lanes[lane].color = active ? Hex(0x5A9885) : Hex(0x32675B);
                hatches[lane].SetHatch(active,open == null ? 0 : open[lane]);
            }
        }

        void UpdateRoster(bool force = false)
        {
            System.Array.Clear(counts,0,counts.Length);
            if (game.Phase == HoardPhase.Battle)
            {
                var battle = game.Battle;
                for (int i = 0; i < battle.Pending; i++) counts[(int)battle.PendingArrivals[i].Kind]++;
                for (int i = 0; i < battle.Guests.Count; i++)
                {
                    var guest = battle.Guests[i];
                    if (guest.Alive) counts[(int)guest.Kind]++;
                }
            }
            else if (game.Phase == HoardPhase.Prepare || game.Phase == HoardPhase.Resolve)
                foreach (var arrival in game.Wave.Arrivals) counts[(int)arrival.Kind] += arrival.Count;

            bool changed = force;
            int kinds = 0;
            for (int i = 0; i < SpeciesCount; i++)
            {
                if (counts[i] > 0) kinds++;
                if (shown[i] != counts[i]) changed = true;
            }
            if (!changed) return;
            roster.gameObject.SetActive(kinds > 0);
            for (int i = 0; i < SpeciesCount; i++)
            {
                if (counts[i] != shown[i])
                {
                    pulseUntil[i] = view.Clock + PulseDuration;
                    shown[i] = counts[i];
                }
                icons[i].gameObject.SetActive(counts[i] > 0);
                amounts[i].gameObject.SetActive(counts[i] > 0);
            }
            if (kinds == 0) return;
            float spacing = desktop ? Mathf.Min(98,214f/kinds) : Mathf.Min(119,332f/kinds);
            int slot = 0;
            for (int i = 0; i < SpeciesCount; i++)
            {
                if (counts[i] == 0) continue;
                float x = (slot++ - (kinds-1)*.5f) * spacing;
                float size = desktop ? Mathf.Min(76,spacing-4) : 42;
                PlaceUiRect(icons[i].rectTransform,desktop
                    ? new Rect(128+x-size/2,118-size/2,size,size)
                    : new Rect(267+x-21,24,42,42));
                PlaceUiRect(amounts[i].rectTransform,desktop
                    ? new Rect(100+x,157,56,33)
                    : new Rect(285+x,28,52,33));
                amounts[i].fontSize = desktop ? 23 : 19;
                amounts[i].text = $"×{counts[i]}";
            }
        }

        void Inspect(int index)
        {
            if (index < 0)
            {
                if (hover >= 0) inspector.gameObject.SetActive(false);
                hover = -1;
                return;
            }
            var cell = Cell.FromIndex(index);
            var tile = game.Board[cell];
            int hp = game.Battle == null ? 0 : Mathf.CeilToInt(game.Battle.Durability(cell));
            if (hover == index && hp == durability) return;
            hover = index;
            durability = hp;
            inspector.gameObject.SetActive(true);
            preview.sprite = view.Art.Tile(tile);
            infoTitle.text = $"{HoardCatalogue.Names[(int)tile.Kind - 1]}  Lv.{tile.Level}";
            if (tile.ChestMoves > 0) detail.text = $"点击 +{tile.ChestMoves} 步";
            else
            {
                var stats = game.Level.Stats(tile,game.Perks);
                detail.text = tile.Kind switch
                {
                    Snack.Seed => $"伤害 {stats.Damage:0.#}  ·  射程 {stats.Range:g} 格",
                    Snack.Cookie => (tile.FacesLeft ? "向左" : "向右") + "  ·  点击转向",
                    Snack.Jelly => $"减速 {stats.Slow:0%}  ·  半径 {stats.AreaRadius:g} 格",
                    _ => $"耐久 {(game.Battle == null ? stats.Durability : hp):0.#}"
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
                    if (arrows[lane].gameObject.activeSelf)
                        arrows[lane].anchoredPosition = new Vector2(Center(lane,0).x, -314+5*Mathf.Sin(view.Clock*5));
            if (game.Phase == HoardPhase.Battle) UpdateRoster();
            for (int i = 0; i < SpeciesCount; i++)
            {
                if (pulseUntil[i] <= 0) continue;
                float t = (pulseUntil[i]-view.Clock) / PulseDuration;
                if (t <= 0 || t > 1.001f)
                {
                    pulseUntil[i] = 0;
                    amounts[i].rectTransform.localScale = Vector3.one;
                }
                else amounts[i].rectTransform.localScale = Vector3.one * (1 + .15f*Mathf.Sin(t*Mathf.PI));
            }
            cursor.enabled = destination.enabled = false;
            if (!game.CanTapBoard || !Input.mousePresent || guideFrom.enabled) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view.BoardRoot,Input.mousePosition,null,out var local);
            Cell cell = CellAt(local);
            bool valid = cell.Valid && game.Board[cell].Kind != Snack.Empty &&
                (game.CanUseBoard || !game.Board[cell].Stashes);
            if (desktop) Inspect(valid && game.Board[cell].Level > 0 ? cell.Index : -1);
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
