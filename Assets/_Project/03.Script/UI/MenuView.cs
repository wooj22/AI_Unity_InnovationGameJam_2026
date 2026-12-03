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
        private const string VolumeKey = "Menu.MasterVolume";
        private const string FullscreenKey = "Menu.Fullscreen";
        private static readonly Color Gold = new Color32(228, 174, 107, 255);
        private static readonly Color TextColor = new Color32(255, 239, 220, 255);
        private static readonly Vector2 ButtonSize = new Vector2(228f, 45f);

        private readonly Font font;
        private readonly EventSystem events;
        private readonly InputActionAsset actions;
        private RectTransform currentPage;
        private Text volumeLabel, fullscreenLabel;

        public RectTransform Root { get; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedSettings()
        {
            AudioListener.volume = PlayerPrefs.GetInt(VolumeKey, 100) / 100f;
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

        public void Show(RectTransform page, Button first)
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

        public void Panel(RectTransform page, string heading)
        {
            var frame = Place(page, "Panel", Vector2.zero, new Vector2(350f, 304f));
            frame.gameObject.AddComponent<Image>().color = Gold;
            var fill = Place(frame, "Panel fill", Vector2.zero, frame.sizeDelta - Vector2.one * 4f);
            fill.gameObject.AddComponent<Image>().color = new Color32(24, 16, 32, 250);
            Label(Place(page, "Heading", new Vector2(0f, 104f), new Vector2(320f, 46f)), heading, 30);
        }

        public Button[] Buttons(RectTransform page, params (string label, Action click)[] items)
        {
            var buttons = new Button[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                var row = Place(page, items[i].label, new Vector2(0f, 33f - 55f * i), ButtonSize);
                row.gameObject.AddComponent<Image>().color = Gold;
                var fill = Place(row, "Fill", Vector2.zero, ButtonSize - Vector2.one * 4f).gameObject.AddComponent<Image>();
                fill.raycastTarget = false;
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = fill;
                button.colors = new ColorBlock
                {
                    normalColor = new Color32(36, 24, 46, 255),
                    highlightedColor = new Color32(141, 58, 69, 255),
                    selectedColor = new Color32(141, 58, 69, 255),
                    pressedColor = new Color32(97, 34, 52, 255),
                    disabledColor = new Color32(36, 24, 46, 255),
                    colorMultiplier = 1f,
                    fadeDuration = 0.1f
                };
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

        public (RectTransform page, Button first) SettingsPage(Action back)
        {
            RectTransform page = Page("Settings");
            Panel(page, "설정");
            var buttons = Buttons(page, ("전체 볼륨", ChangeVolume), ("화면 모드", ToggleFullscreen), ("뒤로", back));
            volumeLabel = buttons[0].GetComponentInChildren<Text>();
            fullscreenLabel = buttons[1].GetComponentInChildren<Text>();
            RefreshSettings();
            return (page, buttons[0]);
        }

        private void ChangeVolume()
        {
            int current = PlayerPrefs.GetInt(VolumeKey, 100);
            int next = current >= 100 ? 0 : current + 25;
            PlayerPrefs.SetInt(VolumeKey, next);
            AudioListener.volume = next / 100f;
            PlayerPrefs.Save();
            RefreshSettings();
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
            volumeLabel.text = $"전체 볼륨  {PlayerPrefs.GetInt(VolumeKey, 100)}%";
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
