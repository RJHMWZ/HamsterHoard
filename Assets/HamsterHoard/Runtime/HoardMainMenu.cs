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
        readonly Image dimmer;
        readonly RectTransform slotContent, poster, wordmark;
        readonly Image matte;
        readonly RawImage sky, waves;
        readonly Text primaryText;
        readonly SlotRow[] slotRows = new SlotRow[HoardSaveStore.Slots];
        readonly Text slotsTitle, slotsNote, record;
        readonly Button newVoyage, continueFromFull;
        readonly Slider musicSlider, effectsSlider;
        readonly Toggle vibrationToggle;
        CanvasGroup panel;
        bool closing, newRun;
        int displayedRecord = -1;
        float fade;

        sealed class SlotRow
        {
            public Button Button;
            public Image Icon;
            public Text Detail, Duration, Date;
            public GameObject Arrow;
        }

        internal Button StartButton { get; }
        internal Button ContinueButton { get; }
        internal Button SettingsButton { get; }
        internal Button ExitButton { get; }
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

            // Place the painting on the full canvas, with controls inside the safe area.
            matte = HoardMenuStyle.Rect(view.Backdrop.transform.parent, "Outside poster", new Rect()).gameObject.AddComponent<Image>();
            matte.rectTransform.anchorMin = Vector2.zero;
            matte.rectTransform.anchorMax = Vector2.one;
            matte.transform.SetSiblingIndex(view.Backdrop.transform.GetSiblingIndex() + 1);
            matte.color = Ink;
            matte.raycastTarget = false;
            var painting = Art(view.Backdrop.transform.parent, "Beacon", new Rect(0, 0, Width, Height), view.Art.KeyArt);
            poster = painting.rectTransform;
            poster.SetSiblingIndex(matte.transform.GetSiblingIndex() + 1);
            painting.preserveAspect = false;
            sky = Extension(.93f);
            waves = Extension(0);
            wordmark = Art(poster, "Title", new Rect(), view.Art.Wordmark).rectTransform;
            RawImage Extension(float v)
            {
                var strip = HoardMenuStyle.Rect(poster, "Bleed", new Rect()).gameObject.AddComponent<RawImage>();
                strip.texture = painting.sprite.texture;
                strip.uvRect = new Rect(0, v, 1, v == 0 ? .21f : .07f);
                strip.raycastTarget = false;
                return strip;
            }

            actions = HoardMenuStyle.Rect(home, "Home actions", new Rect(0, 0, Width, Height)).gameObject.AddComponent<CanvasGroup>();
            StartButton = style.Button(actions.transform, "出航", new Rect(86, 819, 428, 101), Honey, Launch);
            Art(StartButton.transform, "Anchor", new Rect(30, 17, 62, 62), view.Art.Start);
            primaryText = style.Text(StartButton.transform, "开始守塔", new Rect(100, 0, 220, 94), 37, Ink, bold: true);
            Arrow(StartButton.transform, new Rect(351, 37, 31, 26), Ink);
            ContinueButton = DockAction("存档", 44, view.Art.Logbook, () => OpenSlots(false));
            DockAction("图鉴", 175, view.Art.FieldGuide, game.ToggleCodex);
            SettingsButton = DockAction("设置", 306, view.Art.Helm, OpenSettings);
            ExitButton = DockAction("退出", 437, view.Art.Leave, () => Show(exit));
            record = style.Text(actions.transform, "", new Rect(50, 1041, 500, 45), 20, Paper, bold: true);
            record.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -2);

            var cover = HoardMenuStyle.Rect(home, "Menu dialogs", new Rect(0, 0, Width, Height));
            dimmer = HoardMenuStyle.Rect(cover, "Dimmer", new Rect(-Width, -Height, Width * 3, Height * 3))
                .gameObject.AddComponent<Image>();
            dimmer.color = Color.clear;
            dimmer.gameObject.SetActive(false);

            slots = style.Panel(cover, "Save slots", 526, 465);
            slotContent = HoardMenuStyle.Rect(slots.transform, "Save slot contents", new Rect(0, 0, 526, 553));
            slotContent.anchorMin = slotContent.anchorMax = slotContent.pivot = new Vector2(.5f, 1);
            slotContent.anchoredPosition = Vector2.zero;
            slotsTitle = Header(slotContent, "选择存档", view.Art.Logbook);
            for (int i = 0; i < slotRows.Length; i++) BuildSlot(i);
            slotsNote = style.Text(slotContent, "", new Rect(36, 447, 454, 27), 20, Dark);
            newVoyage = style.Action(slotContent, "新建航程", new Rect(139, 476, 248, 60), Honey, () => OpenSlots(true));
            continueFromFull = style.Action(slotContent, "继续游戏", new Rect(139, 476, 248, 60), Mint, () => OpenSlots(false));

            settings = style.Panel(cover, "Settings", 508, HoardAudio.HasVibration ? 432 : 358);
            Header((RectTransform)settings.transform, "设置", view.Art.Helm);
            musicSlider = BuildVolume("背景音乐", 111, value => audio.SetMusic(value));
            effectsSlider = BuildVolume("游戏音效", 205, value => audio.SetEffects(value));
            if (HoardAudio.HasVibration) vibrationToggle = BuildVibration();

            exit = style.Panel(cover, "Confirm exit", 490, 327);
            Header((RectTransform)exit.transform, "退出游戏", view.Art.Leave);
            style.Text(exit.transform, CanExit ? "确定退出游戏？" : "请通过系统退出游戏", new Rect(30, 117, 430, 69), 28, Ink, bold: true);
            CancelExit = style.Action(exit.transform, "取消", new Rect(40, 219, 194, 64), Paper, Back);
            ConfirmExit = style.Action(exit.transform, CanExit ? "确认退出" : "知道了", new Rect(256, 219, 194, 64), Honey, Quit);

            slots.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);
            exit.gameObject.SetActive(false);
        }

        internal void FitPoster(Vector2Int screen, float scale)
        {
            // Protect the painted logo and leave the horizon above the primary button.
            Vector2 canvas = (Vector2)screen / scale;
            float w = canvas.x;
            float h = w * 16 / 9;
            float top = poster.parent.InverseTransformPoint(view.Stage.TransformPoint(Vector3.up * Height * .5f)).y;
            float bottom = poster.parent.InverseTransformPoint(view.Stage.TransformPoint(Vector3.down * 259)).y;
            float maxH = (top - bottom) / .73f;
            h = Mathf.Min(h, maxH);
            w = Mathf.Min(w, h * .5625f);
            poster.sizeDelta = new Vector2(w, h);
            poster.anchoredPosition = new Vector2(0, top - h * .5f);
            PlaceUiRect(wordmark, new Rect(.07f * w, .059f * h, .86f * w, .3225f * w));
            // Extend only the open sky and water, so the logo and face stay undistorted.
            float above = Mathf.Max(0, canvas.y * .5f - top);
            float below = Mathf.Max(0, top - h + canvas.y * .5f);
            PlaceUiRect(sky.rectTransform, new Rect(0, -above, w, above + .07f * h));
            PlaceUiRect(waves.rectTransform, new Rect(0, .79f * h, w, below + .21f * h));
        }

        Button DockAction(string name, int x, Sprite icon, Action action)
        {
            var button = style.Button(actions.transform, name, new Rect(x, 947, 119, 74), Paper, action);
            Art(button.transform, "Mark", new Rect(9, 14, 40, 40), icon);
            style.Text(button.transform, name, new Rect(47, 0, 65, 68), 23, Ink, bold: true);
            return button;
        }

        bool EmptyPort()
        {
            for (int i = 0; i < slotRows.Length; i++)
                if (game.Saves.Exists(i)) return false;
            return true;
        }

        int LatestRun()
        {
            long newest = -1;
            int index = -1;
            for (int i = 0; i < slotRows.Length; i++)
            {
                var save = game.Saves.Read(i);
                if (save == null || save.Phase == HoardPhase.Lost || save.LastPlayedUtc <= newest) continue;
                newest = save.LastPlayedUtc;
                index = i;
            }
            return index;
        }

        void Launch()
        {
            if (EmptyPort() && game.StartSlot(0)) return;
            int index = LatestRun();
            if (index < 0 || !game.ResumeSlot(index)) OpenSlots(false);
        }

        internal void SetHome(bool visible)
        {
            matte.gameObject.SetActive(visible);
            poster.gameObject.SetActive(visible);
            if (!visible) return;
            primaryText.text = EmptyPort() ? "开始守塔" : LatestRun() >= 0 ? "继续守塔" : "查看存档";
            displayedRecord = -1;
        }

        GameObject Arrow(Transform parent, Rect bounds, Color color)
        {
            var icon = HoardMenuStyle.Rect(parent, "Forward arrow", bounds);
            style.Text(icon, "→", new Rect(0, -4, 28, 30), 33, color, bold: true);
            return icon.gameObject;
        }

        Text Header(RectTransform target, string title, Sprite icon)
        {
            float width = target.rect.width;
            style.Surface(target, "Header ribbon", new Rect(22, 23, width - 44, 69), Forest);
            Art(target, "Header illustration", new Rect(37, 21, 66, 69), icon);
            var label = style.Text(target, title, new Rect(112, 24, width - 207, 65), 33, Foam, TextAnchor.MiddleLeft, true);
            var close = style.Button(target, "关闭", new Rect(width - 85, 27, 57, 60), Honey, Back);
            style.Text(close.transform, "×", new Rect(0, 0, 57, 55), 27, Ink, bold: true);
            return label;
        }

        void BuildSlot(int index)
        {
            var button = style.Button(slotContent, "Slot " + (index + 1), new Rect(36, 109 + 113 * index, 454, 101), Foam,
                () => SelectSlot(index));
            style.Surface(button.transform, "Slot emblem", new Rect(17, 16, 60, 61), Paper);
            var icon = Art(button.transform, "Voyage", new Rect(25, 23, 45, 44), view.Art.Logbook);
            style.Text(button.transform, $"存档 {index + 1:00}", new Rect(91, 10, 156, 31), 23, Ink, TextAnchor.MiddleLeft, true);
            slotRows[index] = new SlotRow
            {
                Button = button, Icon = icon,
                Detail = style.Text(button.transform, "", new Rect(91, 44, 235, 30), 22, Forest, TextAnchor.MiddleLeft, true),
                Duration = style.Text(button.transform, "", new Rect(219, 13, 172, 30), 18, Dark, TextAnchor.MiddleRight),
                Date = style.Text(button.transform, "", new Rect(200, 49, 186, 27), 16, Dark, TextAnchor.MiddleRight),
                Arrow = Arrow(button.transform, new Rect(402, 37, 28, 21), Forest)
            };
        }

        void OpenSlots(bool start)
        {
            newRun = start;
            slotsTitle.text = start ? "选择新存档" : "航程存档";
            int available = 0, playable = 0;
            for (int i = 0; i < slotRows.Length; i++)
            {
                bool occupied = game.Saves.Exists(i);
                HoardRunSave save = game.Saves.Read(i);
                if (!occupied) available++;
                if (save != null) playable++;
                var row = slotRows[i];
                row.Button.interactable = start ? !occupied : save != null;
                row.Icon.color = save == null ? new Color(1, 1, 1, .35f) : Color.white;
                row.Detail.text = save != null ? HoardPanels.FormatDay(save.WaveIndex + 1) +
                    (save.Phase == HoardPhase.Lost ? " · 失守" : "") : occupied ? "无法读取" : "空存档";
                row.Duration.text = save == null ? "" : "时长 " + FormatDuration(save.PlaySeconds);
                row.Date.text = save == null ? "" : "上次 " + new DateTime(save.LastPlayedUtc, DateTimeKind.Utc).ToLocalTime()
                    .ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                row.Arrow.SetActive(row.Button.interactable);
            }
            bool full = start && available == 0, empty = !start && playable == 0;
            slotsNote.text = full ? "存档已满" : empty ? "暂时没有可继续的存档" :
                !start && available == 0 ? "可进入已有航程，暂停后重新开始" : "";
            ((RectTransform)slots.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, !start || full ? 553 : 465);
            newVoyage.gameObject.SetActive(!start && available > 0);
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
        }

        internal void Tick(float delta)
        {
            if (!view.Home.activeInHierarchy) return;
            if (displayedRecord != game.BestWave)
            {
                displayedRecord = game.BestWave;
                record.text = displayedRecord > 0 ? $"最长守卫  {displayedRecord} 天" : "三连造炮  ·  守住灯塔";
            }
            if (!panel) return;
            fade = Mathf.MoveTowards(fade, closing ? 0 : 1, delta * (closing ? 8.5f : 5.5f));
            float ease = 1 - (1 - fade) * (1 - fade);
            panel.alpha = ease;
            panel.transform.localScale = Vector3.one * Mathf.Lerp(.93f, 1, ease);
            dimmer.color = new Color(.01f, .09f, .18f, .74f * ease);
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
