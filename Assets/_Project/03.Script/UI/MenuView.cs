using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NightmareTeddy.UI
{
    internal sealed class MenuView : IDisposable
    {
        private const string FullscreenKey = "Menu.Fullscreen";
        private static readonly Color Gold = new Color32(228, 174, 107, 255);
        private static readonly Color TextColor = new Color32(255, 239, 220, 255);
        private static readonly Vector2 ButtonSize = new Vector2(228f, 45f);
        private static readonly ColorBlock RowColors = new ColorBlock
        {
            normalColor = new Color32(36, 24, 46, 255),
            highlightedColor = new Color32(141, 58, 69, 255),
            selectedColor = new Color32(141, 58, 69, 255),
            pressedColor = new Color32(97, 34, 52, 255),
            disabledColor = new Color32(36, 24, 46, 255),
            colorMultiplier = 1f,
            fadeDuration = 0.1f
        };

        private readonly Font font;
        private readonly EventSystem events;
        private readonly InputActionAsset actions;
        private RectTransform currentPage;
        private Text bgmLabel, sfxLabel, fullscreenLabel;

        public RectTransform Root { get; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedSettings()
        {
            // 배경음·효과음 볼륨은 GameAudio가 따로 적용한다. 예전 전체 볼륨 값은 쓰지 않는다.
            AudioListener.volume = 1f;
            if (PlayerPrefs.HasKey(FullscreenKey))
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) != 0;
        }

        public MenuView(Transform owner, Font font, int sortingOrder)
        {
            this.font = font;
            var canvas = new GameObject("Menu Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(owner, false);
            Root = (RectTransform)canvas.transform;
            var renderer = canvas.GetComponent<Canvas>();
            renderer.renderMode = RenderMode.ScreenSpaceOverlay;
            renderer.sortingOrder = sortingOrder;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960f, 540f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var input = new GameObject("Menu Event System");
            input.SetActive(false);
            input.transform.SetParent(Root, false);
            events = input.AddComponent<EventSystem>();
            var module = input.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            actions = Object.Instantiate(module.actionsAsset);
            actions.FindAction("UI/Submit", true).AddBinding("<Keyboard>/space");
            module.actionsAsset = actions;
            module.deselectOnBackgroundClick = false;
            input.SetActive(true);
        }

        public RectTransform Page(string name)
        {
            var page = Place(Root, name, Vector2.zero, Vector2.zero);
            Stretch(page);
            page.gameObject.SetActive(false);
            return page;
        }

        public void Show(RectTransform page, Selectable first)
        {
            if (currentPage != null) currentPage.gameObject.SetActive(false);
            currentPage = page;
            page.gameObject.SetActive(true);
            events.firstSelectedGameObject = first.gameObject;
            if (events.isActiveAndEnabled) events.SetSelectedGameObject(first.gameObject);
        }

        public void SetVisible(bool visible)
        {
            if (!visible && events.isActiveAndEnabled) events.SetSelectedGameObject(null);
            Root.gameObject.SetActive(visible);
        }

        public void Dim(float opacity)
        {
            var dim = Place(Root, "Backdrop shade", Vector2.zero, Vector2.zero);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.06f, opacity);
        }

        public void Panel(RectTransform page, string heading, float height = 304f)
        {
            var frame = Place(page, "Panel", Vector2.zero, new Vector2(350f, height));
            frame.gameObject.AddComponent<Image>().color = Gold;
            var fill = Place(frame, "Panel fill", Vector2.zero, frame.sizeDelta - Vector2.one * 4f);
            fill.gameObject.AddComponent<Image>().color = new Color32(24, 16, 32, 250);
            Label(Place(page, "Heading", new Vector2(0f, height * 0.5f - 48f), new Vector2(320f, 46f)), heading, 30);
        }

        public Button[] Buttons(RectTransform page, params (string label, Action click)[] items) =>
            ButtonsFrom(page, 33f, items);

        /// <summary>firstY는 첫 버튼 중심의 높이. 버튼 사이 간격은 55.</summary>
        public Button[] ButtonsFrom(RectTransform page, float firstY, params (string label, Action click)[] items)
        {
            var buttons = new Button[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                var row = Place(page, items[i].label, new Vector2(0f, firstY - 55f * i), ButtonSize);
                row.gameObject.AddComponent<Image>().color = Gold;
                var fill = Place(row, "Fill", Vector2.zero, ButtonSize - Vector2.one * 4f).gameObject.AddComponent<Image>();
                fill.raycastTarget = false;
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = fill;
                button.colors = RowColors;
                Action click = items[i].click;
                button.onClick.AddListener(() =>
                {
                    NightmareTeddy.Core.GameAudio.Play(NightmareTeddy.Core.Sfx.UiClick);
                    click();
                });
                Label(Place(row, "Label", Vector2.zero, ButtonSize), items[i].label, 22);
                // 방향키로 위아래를 옮길 때만 (마우스 선택에는 안 남).
                var move = new EventTrigger.Entry { eventID = EventTriggerType.Move };
                move.callback.AddListener(data =>
                {
                    var dir = ((AxisEventData)data).moveDir;
                    if (dir == MoveDirection.Up || dir == MoveDirection.Down)
                        NightmareTeddy.Core.GameAudio.Play(NightmareTeddy.Core.Sfx.UiMove);
                });
                // 마우스를 올려 다른 칸으로 옮길 때도 같은 소리.
                var hover = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                hover.callback.AddListener(_ =>
                {
                    if (button.interactable) NightmareTeddy.Core.GameAudio.Play(NightmareTeddy.Core.Sfx.UiMove);
                });
                var trigger = row.gameObject.AddComponent<EventTrigger>();
                trigger.triggers.Add(move);
                trigger.triggers.Add(hover);
                buttons[i] = button;
            }

            for (int i = 0; i < buttons.Length; i++)
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length],
                    selectOnDown = buttons[(i + 1) % buttons.Length]
                };

            return buttons;
        }

        public (RectTransform page, Selectable first) SettingsPage(Action back)
        {
            RectTransform page = Page("Settings");
            Panel(page, "설정", 360f);
            // 볼륨은 슬라이더 (마우스 드래그·클릭, 선택 중 ←→/A·D로 10%씩).
            var bgm = SliderRow(page, 50f, "배경음", NightmareTeddy.Core.GameAudio.BgmSetting, value =>
            {
                NightmareTeddy.Core.GameAudio.BgmSetting = value;
                RefreshSettings();
            }, out bgmLabel);
            var sfx = SliderRow(page, -5f, "효과음", NightmareTeddy.Core.GameAudio.SfxSetting, value =>
            {
                NightmareTeddy.Core.GameAudio.SfxSetting = value;
                // 바뀐 크기를 바로 들려준다.
                NightmareTeddy.Core.GameAudio.Play(NightmareTeddy.Core.Sfx.UiMove);
                RefreshSettings();
            }, out sfxLabel);
            var buttons = ButtonsFrom(page, -60f, ("화면 모드", ToggleFullscreen), ("뒤로", back));
            fullscreenLabel = buttons[0].GetComponentInChildren<Text>();

            // 화면 모드 칸에서 ←→/A·D로도 창·전체 화면을 바꾼다 (클릭·Enter도 그대로).
            var sideways = new EventTrigger.Entry { eventID = EventTriggerType.Move };
            sideways.callback.AddListener(data =>
            {
                var dir = ((AxisEventData)data).moveDir;
                if (dir != MoveDirection.Left && dir != MoveDirection.Right) return;
                NightmareTeddy.Core.GameAudio.Play(NightmareTeddy.Core.Sfx.UiMove);
                ToggleFullscreen();
            });
            buttons[0].GetComponent<EventTrigger>().triggers.Add(sideways);

            // 위아래 이동 순서: 배경음 → 효과음 → 화면 모드 → 뒤로 → (처음으로).
            Selectable[] order = { bgm, sfx, buttons[0], buttons[1] };
            for (int i = 0; i < order.Length; i++)
                order[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = order[(i + order.Length - 1) % order.Length],
                    selectOnDown = order[(i + 1) % order.Length]
                };
            RefreshSettings();
            return (page, bgm);
        }

        private Slider SliderRow(RectTransform page, float y, string label, int percent, Action<int> changed, out Text valueLabel)
        {
            var row = Place(page, label, new Vector2(0f, y), ButtonSize);
            row.gameObject.AddComponent<Image>().color = Gold;
            var fill = Place(row, "Fill", Vector2.zero, ButtonSize - Vector2.one * 4f).gameObject.AddComponent<Image>();
            fill.color = Color.white;
            fill.raycastTarget = false;
            Label(Place(row, "Label", new Vector2(-74f, 0f), new Vector2(70f, 40f)), label, 20);
            valueLabel = Place(row, "Value", new Vector2(88f, 0f), new Vector2(50f, 40f)).gameObject.AddComponent<Text>();
            valueLabel.font = font;
            valueLabel.fontSize = 16;
            valueLabel.color = TextColor;
            valueLabel.alignment = TextAnchor.MiddleCenter;
            valueLabel.raycastTarget = false;

            // 슬라이더 영역은 클릭하기 쉽게 세로로 넉넉히, 막대는 가늘게.
            var area = Place(row, "Slider", new Vector2(14f, 0f), new Vector2(96f, 34f));
            var hit = area.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var track = Place(area, "Track", Vector2.zero, new Vector2(96f, 6f));
            track.gameObject.AddComponent<Image>().color = new Color32(70, 48, 82, 255);
            track.gameObject.GetComponent<Image>().raycastTarget = false;
            var fillArea = Place(area, "Fill Area", Vector2.zero, new Vector2(96f, 6f));
            var bar = Place(fillArea, "Fill", Vector2.zero, Vector2.zero);
            Stretch(bar); // 세로는 막대 높이를 채우고, 가로 끝은 슬라이더가 정한다.
            var barImage = bar.gameObject.AddComponent<Image>();
            barImage.color = Gold;
            barImage.raycastTarget = false;
            var handleArea = Place(area, "Handle Area", Vector2.zero, new Vector2(88f, 34f));
            var handle = Place(handleArea, "Handle", Vector2.zero, new Vector2(8f, 18f));
            var knob = handle.gameObject.AddComponent<Image>();
            knob.color = TextColor;
            knob.raycastTarget = false;

            var slider = area.gameObject.AddComponent<Slider>();
            slider.fillRect = bar;
            slider.handleRect = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 10f; // 한 칸 10%
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(Mathf.RoundToInt(percent / 10f));
            slider.targetGraphic = fill;
            slider.colors = RowColors;
            slider.onValueChanged.AddListener(v => changed(Mathf.RoundToInt(v) * 10));

            var trigger = area.gameObject.AddComponent<EventTrigger>();
            var move = new EventTrigger.Entry { eventID = EventTriggerType.Move };
            move.callback.AddListener(data =>
            {
                var dir = ((AxisEventData)data).moveDir;
                if (dir == MoveDirection.Up || dir == MoveDirection.Down)
                    NightmareTeddy.Core.GameAudio.Play(NightmareTeddy.Core.Sfx.UiMove);
            });
            var hover = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            hover.callback.AddListener(_ => NightmareTeddy.Core.GameAudio.Play(NightmareTeddy.Core.Sfx.UiMove));
            trigger.triggers.Add(move);
            trigger.triggers.Add(hover);
            return slider;
        }

        private static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;

        private void ToggleFullscreen()
        {
            bool next = !Fullscreen;
            PlayerPrefs.SetInt(FullscreenKey, next ? 1 : 0);
            Screen.fullScreen = next;
            PlayerPrefs.Save();
            RefreshSettings();
        }

        private void RefreshSettings()
        {
            bgmLabel.text = $"{NightmareTeddy.Core.GameAudio.BgmSetting}%";
            sfxLabel.text = $"{NightmareTeddy.Core.GameAudio.SfxSetting}%";
            fullscreenLabel.text = Fullscreen ? "전체 화면" : "창 모드";
        }

        private void Label(RectTransform rect, string value, int size)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = TextColor;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
        }

        public static RectTransform Place(Transform parent, string name, Vector2 center, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public void Dispose() => Object.Destroy(actions);
    }
}
