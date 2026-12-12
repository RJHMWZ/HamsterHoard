using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static HamsterHoard.HoardMenuStyle;
using static HamsterHoard.HoardView;

namespace HamsterHoard
{
    internal sealed class HoardMainMenu
    {
        readonly HoardView view;
        readonly HoardGame game;
        readonly HoardAudio audio;
        readonly HoardMenuStyle style;
        readonly CanvasGroup actions, slots, settings, exit;
        readonly RectTransform hero, desktop;
        readonly Text desktopRecord;
        readonly Image dimmer, hamster;
        readonly RectTransform slotContent, floatLeft, floatRight;
        readonly Vector2 floatLeftStart, floatRightStart, hamsterStart;
        readonly SlotRow[] slotRows = new SlotRow[HoardSaveStore.Slots];
        readonly Text slotsTitle, slotsNote, record;
        readonly Button startFromEmpty, continueFromFull;
        readonly Slider musicSlider, effectsSlider;
        readonly Toggle vibrationToggle;
        CanvasGroup panel;
        bool closing, newRun;
        int displayedRecord = -1;
        float lifetime, fade;

        sealed class SlotRow
        {
            public Button Button;
            public Image Icon;
            public Text Detail, Duration, Date;
            public GameObject Arrow;
        }

        readonly Button smallStart, wideStart;
        internal Button StartButton => desktop && desktop.gameObject.activeSelf ? wideStart : smallStart;
        readonly Button smallContinue, wideContinue;
        internal Button ContinueButton => desktop && desktop.gameObject.activeSelf ? wideContinue : smallContinue;
        readonly Button smallSettings, wideSettings;
        internal Button SettingsButton => desktop && desktop.gameObject.activeSelf ? wideSettings : smallSettings;
        readonly Button smallExit, wideExit;
        readonly Button smallCodex, wideCodex;
        internal Button CodexButton => desktop.gameObject.activeSelf ? wideCodex : smallCodex;
        internal Button ExitButton => desktop && desktop.gameObject.activeSelf ? wideExit : smallExit;
        internal Button CancelExit { get; }
        internal Button ConfirmExit { get; }
        internal Button SlotButton(int i) => slotRows[i].Button;
        internal Slider MusicSlider => musicSlider;
        internal Slider EffectsSlider => effectsSlider;

        internal HoardMainMenu(HoardView view, HoardGame game)
        {
            this.view = view;
            this.game = game;
            audio = view.Audio;
            style = view.MenuStyle;
            Transform home = view.Home.transform;
            foreach (Transform child in home) child.gameObject.SetActive(false);

            hero = HoardMenuStyle.Rect(home, "Cookie castle showcase", new Rect(0, 0, Width, Height));
            style.Surface(hero, "Title biscuit shadow", new Rect(76, 105, 448, 171), Shade);
            style.Surface(hero, "Title cocoa outline", new Rect(77, 96, 446, 169), Dark);
            style.Surface(hero, "Title shortbread crust", new Rect(81, 100, 438, 161), Toast);
            style.Surface(hero, "Title icing", new Rect(88, 106, 424, 146), Honey);
            style.Surface(hero, "Title inset", new Rect(96, 113, 408, 131), Paper);
            style.Text(hero, "仓鼠仓鼠，别囤了！", new Rect(93, 120, 414, 71), 41, Ink, bold: true);
            style.Surface(hero, "Logo ribbon", new Rect(163, 193, 274, 47), Forest);
            style.Text(hero, "HAMSTER HOARD", new Rect(163, 195, 274, 40), 24, Foam, bold: true);
            Art(hero, "Left cookie crest", new Rect(65, 79, 62, 62), view.Art.Cookie.Snack).rectTransform.localEulerAngles = new Vector3(0, 0, 14);
            Art(hero, "Right cookie crest", new Rect(473, 79, 62, 62), view.Art.Cookie.Snack).rectTransform.localEulerAngles = new Vector3(0, 0, -14);

            style.Surface(hero, "Diorama shadow", new Rect(48, 570, 504, 101), Shade);
            style.Surface(hero, "Toy battlefield rim", new Rect(53, 524, 494, 139), Dark);
            style.Surface(hero, "Toy field cookie base", new Rect(58, 529, 484, 126), Toast);
            // A clipped patch of the real board under the castle keeps the stage readable as a miniature battlefield.
            var grass = HoardMenuStyle.Rect(hero, "Toy battlefield surface", new Rect(64, 527, 472, 119));
            grass.gameObject.AddComponent<RectMask2D>();
            Art(grass, "Shortbread field", new Rect(0, -16, 472, 455), view.Art.FieldMat);
            Art(hero, "Castle", new Rect(13, 393, 574, 150), view.Art.Castle);
            hamster = Art(hero, "Hamster", new Rect(210, 273, 180, 195), view.Art.HamsterHappy);
            hamsterStart = hamster.rectTransform.anchoredPosition;
            Art(hero, "Seed turret", new Rect(100, 542, 74, 91), view.Art.Seed.Devices[0]);
            Art(hero, "Cookie launcher", new Rect(435, 544, 76, 86), view.Art.Cookie.Devices[0]);
            Art(hero, "Chest", new Rect(260, 553, 80, 75), view.Art.Chests[1]);
            floatLeft = Art(hero, "Jelly", new Rect(110, 319, 55, 53), view.Art.Jelly.Snack).rectTransform;
            floatRight = Art(hero, "Walnut", new Rect(430, 318, 54, 57), view.Art.Walnut.Snack).rectTransform;
            floatLeftStart = floatLeft.anchoredPosition;
            floatRightStart = floatRight.anchoredPosition;

            actions = HoardMenuStyle.Rect(home, "Home actions", new Rect(0, 0, Width, Height)).gameObject.AddComponent<CanvasGroup>();
            smallStart = HomeAction("开始游戏", new Rect(56, 701, 238, 92), Honey, view.Art.Seed.Devices[0], () => OpenSlots(true));
            smallContinue = HomeAction("继续游戏", new Rect(306, 701, 238, 92), Mint, view.Art.Chests[2], () => OpenSlots(false));
            smallSettings = HomeAction("设置", new Rect(56, 808, 238, 80), Paper, null, OpenSettings);
            smallExit = HomeAction("退出游戏", new Rect(306, 808, 238, 80), Rose, null, () => Show(exit));
            DrawControlIcon(SettingsButton.transform, false);
            DrawControlIcon(ExitButton.transform, true);
            var codex = style.Button(actions.transform, "图鉴", new Rect(193, 914, 214, 57), Paper, game.ToggleCodex);
            smallCodex = codex;
            Art(codex.transform, "Jelly emblem", new Rect(26, 10, 34, 34), view.Art.Jelly.Snack);
            style.Text(codex.transform, "道具图鉴", new Rect(56, 0, 134, 52), 22, Ink, bold: true);
            record = style.Text(actions.transform, "", new Rect(125, 987, 350, 36), 20, Dark);

            desktop = HoardMenuStyle.Rect(home, "Pantry sign", new Rect(0, 0, Width, Height));
            var sign = HoardMenuStyle.Rect(desktop, "Title", new Rect(0, 115, 600, 266));
            sign.localEulerAngles = Vector3.forward * 4;
            void Word(string title, int y, int size, Color face)
            {
                var shadow = style.Text(sign, title, new Rect(0, y + 9, 600, 116), size, Ink, bold: true);
                var front = style.Text(sign, title, new Rect(0, y, 600, 116), size, face, bold: true);
                foreach (var line in new[] {shadow, front})
                {
                    var stroke = line.gameObject.AddComponent<Outline>();
                    stroke.effectColor = Ink;
                    stroke.effectDistance = new Vector2(5, -5);
                }
            }
            Word("仓鼠仓鼠", 0, 96, Foam);
            Word("别囤了！", 109, 112, Hex(0xFFDA63));
            Art(sign, "Cookie", new Rect(24, 21, 60, 60), view.Art.Cookie.Snack);
            Art(sign, "Jelly", new Rect(517, 68, 56, 56), view.Art.Jelly.Snack);
            style.Surface(sign, "Ribbon", new Rect(137, 237, 326, 48), Forest);
            style.Text(sign, "HAMSTER  HOARD", new Rect(137, 236, 326, 46), 28, Foam, bold: true);
            wideStart = style.Action(desktop, "开始游戏", new Rect(106, 480, 388, 82), Hex(0xFFD15B), () => OpenSlots(true));
            wideContinue = style.Action(desktop, "继续游戏", new Rect(106, 582, 388, 82), Forest, () => OpenSlots(false));
            wideCodex = style.Action(desktop, "道具图鉴", new Rect(106, 684, 388, 73), Paper, game.ToggleCodex);
            void Decorate(Button button, Sprite icon)
            {
                var label = button.GetComponentInChildren<Text>();
                label.fontSize = 31;
                label.rectTransform.anchoredPosition += Vector2.right * 26;
                Art(button.transform, "Emblem", new Rect(67, 9, 56, 54), icon);
            }
            Decorate(wideStart, view.Art.Cookie.Snack);
            Decorate(wideContinue, view.Art.Chests[2]);
            Decorate(wideCodex, view.Art.Jelly.Snack);
            wideSettings = style.Action(desktop, "设置", new Rect(106, 777, 185, 68), Paper, OpenSettings);
            wideExit = style.Action(desktop, "退出游戏", new Rect(309, 777, 185, 68), Paper, () => Show(exit));
            desktopRecord = style.Text(desktop, "", new Rect(100, 870, 400, 54), 24, Foam, bold: true);
            desktopRecord.gameObject.AddComponent<Outline>().effectColor = Ink;
            desktop.gameObject.AddComponent<CanvasGroup>();

            var cover = HoardMenuStyle.Rect(home, "Menu dialogs", new Rect(0, 0, Width, Height));
            dimmer = HoardMenuStyle.Rect(cover, "Dimmer", new Rect(-4700, -Height, 10000, Height * 3))
                .gameObject.AddComponent<Image>();
            dimmer.color = Color.clear;
            dimmer.gameObject.SetActive(false);

            slots = style.Panel(cover, "Save slots", 526, 465);
            slotContent = HoardMenuStyle.Rect(slots.transform, "Save slot contents", new Rect(0, 0, 526, 553));
            slotContent.anchorMin = slotContent.anchorMax = slotContent.pivot = new Vector2(.5f, 1);
            slotContent.anchoredPosition = Vector2.zero;
            slotsTitle = Header(slotContent, "选择存档", view.Art.Chests[1]);
            for (int i = 0; i < slotRows.Length; i++) BuildSlot(i);
            slotsNote = style.Text(slotContent, "", new Rect(36, 447, 454, 27), 20, Dark);
            startFromEmpty = style.Action(slotContent, "开始游戏", new Rect(153, 477, 220, 52), Honey, () => OpenSlots(true));
            continueFromFull = style.Action(slotContent, "继续游戏", new Rect(153, 477, 220, 52), Mint, () => OpenSlots(false));

            settings = style.Panel(cover, "Settings", 508, HoardAudio.HasVibration || !Application.isMobilePlatform ? 432 : 358);
            Header((RectTransform)settings.transform, "设置", view.Art.Jelly.Snack);
            musicSlider = BuildVolume("背景音乐", 111, value => audio.SetMusic(value));
            effectsSlider = BuildVolume("游戏音效", 205, value => audio.SetEffects(value));
            if (HoardAudio.HasVibration) vibrationToggle = BuildVibration();
            if (!Application.isMobilePlatform)
                style.Action(settings.transform, "全屏 / 窗口    F11", new Rect(38,310,432,72), Honey, ToggleDisplay);

            exit = style.Panel(cover, "Confirm exit", 490, 327);
            Header((RectTransform)exit.transform, "退出游戏", view.Art.HamsterIdle);
            style.Text(exit.transform, CanExit ? "确定退出游戏？" : "请通过系统退出游戏", new Rect(30, 117, 430, 69), 28, Ink, bold: true);
            CancelExit = style.Action(exit.transform, "取消", new Rect(40, 219, 194, 64), Paper, Back);
            ConfirmExit = style.Action(exit.transform, CanExit ? "确认退出" : "知道了", new Rect(256, 219, 194, 64), Honey, Quit);

            slots.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);
            exit.gameObject.SetActive(false);
        }

        internal void Layout(bool wide, float width)
        {
            hero.gameObject.SetActive(!wide);
            actions.gameObject.SetActive(!wide);
            desktop.gameObject.SetActive(wide);
            desktop.anchoredPosition = Vector2.left * Mathf.Min(width * .294f, 630);
        }



        internal static void ToggleDisplay()
        {
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (Screen.fullScreen)
                Screen.SetResolution(Mathf.RoundToInt(Screen.width * .8f), Mathf.RoundToInt(Screen.height * .8f), FullScreenMode.Windowed);
            else
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
#elif UNITY_EDITOR
            Debug.Log("F11 display switching is available in the desktop player.");
#endif
        }

        Button HomeAction(string title, Rect bounds, Color color, Sprite icon, Action action)
        {
            var button = style.Button(actions.transform, title, bounds, color, action);
            if (icon) Art(button.transform, title + " icon", new Rect(23, 12, 59, bounds.height - 28), icon);
            style.Text(button.transform, title, new Rect(80, 0, 144, bounds.height - 4), 29, Ink, bold: true);
            return button;
        }

        void DrawControlIcon(Transform parent, bool door)
        {
            if (door)
            {
                style.Surface(parent, "Door jamb", new Rect(33, 15, 40, 46), Dark);
                style.Surface(parent, "Door panel", new Rect(38, 20, 28, 36), Toast);
                style.Surface(parent, "Door handle", new Rect(56, 35, 7, 7), Foam);
                Arrow(parent, new Rect(53, 28, 28, 21), Ink);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    style.Surface(parent, "Mixer rail", new Rect(31, 22 + i * 14, 42, 5), Dark);
                    style.Surface(parent, "Mixer cap", new Rect(38 + (i % 2) * 17, 18 + i * 14, 12, 13), Forest);
                }
            }
        }

        GameObject Arrow(Transform parent, Rect bounds, Color color)
        {
            var icon = HoardMenuStyle.Rect(parent, "Forward arrow", bounds);
            style.Surface(icon, "Stem", new Rect(0, 8, 24, 5), color);
            style.Surface(icon, "Upper tip", new Rect(16, 4, 13, 5), color).rectTransform.localEulerAngles = new Vector3(0, 0, -43);
            style.Surface(icon, "Lower tip", new Rect(16, 12, 13, 5), color).rectTransform.localEulerAngles = new Vector3(0, 0, 43);
            return icon.gameObject;
        }

        Text Header(RectTransform target, string title, Sprite icon)
        {
            float width = target.rect.width;
            style.Surface(target, "Header ribbon", new Rect(22, 23, width - 44, 69), Forest);
            Art(target, "Header illustration", new Rect(37, 21, 66, 69), icon);
            var label = style.Text(target, title, new Rect(112, 24, width - 207, 65), 33, Foam, TextAnchor.MiddleLeft, true);
            var close = style.Button(target, "关闭", new Rect(width - 77, 33, 42, 43), Honey, Back);
            style.Text(close.transform, "×", new Rect(0, 0, 42, 39), 27, Ink, bold: true);
            return label;
        }

        void BuildSlot(int index)
        {
            var button = style.Button(slotContent, "Slot " + (index + 1), new Rect(36, 109 + 113 * index, 454, 101), Foam,
                () => SelectSlot(index));
            style.Surface(button.transform, "Slot emblem", new Rect(17, 16, 60, 61), Paper);
            var icon = Art(button.transform, "Chest", new Rect(25, 23, 45, 44), view.Art.Chests[0]);
            style.Text(button.transform, $"存档 {index + 1:00}", new Rect(91, 10, 156, 31), 23, Ink, TextAnchor.MiddleLeft, true);
            slotRows[index] = new SlotRow
            {
                Button = button, Icon = icon,
                Detail = style.Text(button.transform, "", new Rect(91, 44, 235, 30), 22, Forest, TextAnchor.MiddleLeft, true),
                Duration = style.Text(button.transform, "", new Rect(222, 13, 164, 30), 18, Dark, TextAnchor.MiddleRight),
                Date = style.Text(button.transform, "", new Rect(200, 49, 186, 27), 16, Dark, TextAnchor.MiddleRight),
                Arrow = Arrow(button.transform, new Rect(402, 37, 28, 21), Forest)
            };
        }

        void OpenSlots(bool start)
        {
            newRun = start;
            slotsTitle.text = start ? "选择新存档" : "继续游戏";
            int available = 0, playable = 0;
            for (int i = 0; i < slotRows.Length; i++)
            {
                bool occupied = game.Saves.Exists(i);
                HoardRunSave save = game.Saves.Read(i);
                if (!occupied) available++;
                if (save != null) playable++;
                var row = slotRows[i];
                row.Button.interactable = start ? !occupied : save != null;
                row.Icon.sprite = view.Art.Chests[save == null ? 0 : 1];
                row.Detail.text = save != null ? HoardPanels.FormatDay(save.WaveIndex + 1) +
                    (save.Phase == HoardPhase.Lost ? " · 失守" : "") : occupied ? "无法读取" : "空存档";
                row.Duration.text = save == null ? "" : "时长 " + FormatDuration(save.PlaySeconds);
                row.Date.text = save == null ? "" : "上次 " + new DateTime(save.LastPlayedUtc, DateTimeKind.Utc).ToLocalTime()
                    .ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                row.Arrow.SetActive(row.Button.interactable);
            }
            bool full = start && available == 0, empty = !start && playable == 0;
            slotsNote.text = full ? "存档已满" : empty ? "暂时没有可继续的存档" : "";
            ((RectTransform)slots.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, empty || full ? 553 : 465);
            startFromEmpty.gameObject.SetActive(empty && available > 0);
            continueFromFull.gameObject.SetActive(full && playable > 0);
            Show(slots);
        }

        static string FormatDuration(double seconds)
        {
            long total = (long)Math.Min(seconds, int.MaxValue);
            return $"{total / 3600:00}:{total / 60 % 60:00}:{total % 60:00}";
        }

        void SelectSlot(int index)
        {
            bool entered = newRun ? game.StartSlot(index) : game.ResumeSlot(index);
            if (!entered) OpenSlots(newRun);
        }

        Slider BuildVolume(string text, int y, Action<float> apply)
        {
            var root = HoardMenuStyle.Rect(settings.transform, text, new Rect(38, y, 432, 88));
            style.Text(root, text, new Rect(0, 0, 235, 34), 24, Ink, TextAnchor.MiddleLeft, true);
            var valueText = style.Text(root, "", new Rect(330, 0, 102, 34), 22, Forest, TextAnchor.MiddleRight);
            var track = style.Surface(root, "Wafer track", new Rect(0, 45, 432, 27), Toast);
            var slider = root.gameObject.AddComponent<Slider>();
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var fillArea = HoardMenuStyle.Rect(track.transform, "Fill area", new Rect(8, 5, 416, 17));
            var fillRect = style.Surface(fillArea, "Honey fill", new Rect(0, 0, 416, 17), Honey).rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            var handleArea = HoardMenuStyle.Rect(track.transform, "Handle travel", new Rect(15, 0, 402, 27));
            var handle = style.Surface(handleArea, "Biscuit handle", new Rect(183, -5, 36, 36), Foam);
            handle.raycastTarget = true;
            slider.targetGraphic = handle;
            slider.fillRect = fillRect;
            slider.handleRect = handle.rectTransform;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.onValueChanged.AddListener(value =>
            {
                apply(value);
                valueText.text = $"{Mathf.RoundToInt(value * 100)}%";
            });
            valueText.text = "0%";
            return slider;
        }

        Toggle BuildVibration()
        {
            var root = HoardMenuStyle.Rect(settings.transform, "Vibration", new Rect(38, 305, 432, 68));
            style.Text(root, "震动", new Rect(0, 0, 190, 64), 24, Ink, TextAnchor.MiddleLeft, true);
            var rail = style.Surface(root, "Switch rail", new Rect(298, 8, 130, 45), Toast);
            var thumb = style.Surface(rail.transform, "Switch thumb", new Rect(5, 5, 36, 34), Foam);
            var words = style.Text(rail.transform, "", new Rect(44, 0, 74, 43), 19, Foam, bold: true);
            rail.raycastTarget = true;
            var toggle = root.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = rail;
            toggle.onValueChanged.AddListener(enabled =>
            {
                audio.SetVibration(enabled);
                rail.color = enabled ? Forest : Toast;
                words.text = enabled ? "开启" : "关闭";
                thumb.rectTransform.anchoredPosition = new Vector2(enabled ? 39 : -42, 0);
                words.rectTransform.anchoredPosition = new Vector2(enabled ? -15 : 16, 0);
            });
            toggle.isOn = audio.Vibration;
            toggle.onValueChanged.Invoke(toggle.isOn);
            return toggle;
        }

        void OpenSettings()
        {
            musicSlider.value = audio.MusicVolume;
            effectsSlider.value = audio.EffectsVolume;
            if (vibrationToggle) vibrationToggle.isOn = audio.Vibration;
            Show(settings);
        }

        void Show(CanvasGroup target)
        {
            if (panel != target)
            {
                if (panel) panel.gameObject.SetActive(false);
                fade = 0;
                panel = target;
                panel.alpha = 0;
                panel.transform.localScale = Vector3.one * .92f;
                panel.gameObject.SetActive(true);
            }
            closing = false;
            dimmer.gameObject.SetActive(true);
            actions.interactable = actions.blocksRaycasts = false;
            desktop.GetComponent<CanvasGroup>().interactable = false;
            panel.interactable = panel.blocksRaycasts = true;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        internal void Back()
        {
            if (panel)
            {
                if (panel == settings) PlayerPrefs.Save();
                panel.interactable = panel.blocksRaycasts = false;
                closing = true;
            }
            else Show(exit);
        }

        internal void Hide()
        {
            if (panel) panel.gameObject.SetActive(false);
            panel = null;
            closing = false;
            dimmer.gameObject.SetActive(false);
            actions.interactable = actions.blocksRaycasts = true;
            desktop.GetComponent<CanvasGroup>().interactable = true;
        }

        internal void Tick(float delta)
        {
            if (!view.Home.activeInHierarchy) return;
            lifetime += delta;
            hamster.rectTransform.anchoredPosition = hamsterStart + Vector2.up * (2.4f * Mathf.Sin(lifetime * 1.85f));
            floatLeft.anchoredPosition = floatLeftStart + Vector2.up * (4 * Mathf.Sin(lifetime * 1.35f));
            floatRight.anchoredPosition = floatRightStart + Vector2.up * (3 * Mathf.Sin(lifetime * 1.6f + 1));
            Sprite face = lifetime % 5.4f < 4.8f ? view.Art.HamsterHappy : view.Art.HamsterCute;
            if (hamster.sprite != face) hamster.sprite = face;
            if (displayedRecord != game.BestWave)
            {
                displayedRecord = game.BestWave;
                record.text = displayedRecord > 0 ? $"最高纪录  {displayedRecord} 天" : "";
                desktopRecord.text = record.text;
            }
            if (!panel) return;
            fade = Mathf.MoveTowards(fade, closing ? 0 : 1, delta * (closing ? 8.5f : 5.5f));
            float ease = 1 - (1 - fade) * (1 - fade);
            panel.alpha = ease;
            panel.transform.localScale = Vector3.one * (Mathf.Lerp(.93f, 1, ease) * (desktop.gameObject.activeSelf ? 1.28f : 1));
            dimmer.color = new Color(.23f, .12f, .065f, .67f * ease);
            if (closing && fade == 0) Hide();
        }

        static bool CanExit
        {
            get
            {
#if UNITY_EDITOR || UNITY_STANDALONE || UNITY_ANDROID
                return true;
#else
                return false;
#endif
            }
        }

        void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_ANDROID
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call<bool>("moveTaskToBack", true);
#elif UNITY_STANDALONE
            Application.Quit();
#endif
            Back();
        }

    }
}
