using NightmareTeddy.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    public sealed class TitleScreen : MonoBehaviour
    {
        [SerializeField] private Texture2D logo;
        [SerializeField] private Texture2D castleArt;
        [SerializeField] private Font font;

        private Button startButton, quitButton;

        private void Awake()
        {
            var camera = new GameObject("Title Camera").AddComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 12, 22, 255);
            camera.cullingMask = 0;

            var canvas = new GameObject("Title Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960f, 540f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Picture(canvas.transform, "Castle entrance", castleArt, new Vector2(187f, 0f), 560f);
            Picture(canvas.transform, "Nightmare Teddy logo", logo, new Vector2(-243f, 116f), 405f);
            startButton = MakeButton(canvas.transform, "게임 시작", 1f, new Color32(119, 36, 55, 255),
                new Color32(179, 73, 79, 255), new Color32(235, 183, 112, 255));
            quitButton = MakeButton(canvas.transform, "종료", -63f, new Color32(39, 28, 50, 255),
                new Color32(82, 56, 94, 255), new Color32(111, 82, 132, 255));

            startButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = quitButton };
            quitButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = startButton };
            startButton.onClick.AddListener(StartGame);
            quitButton.onClick.AddListener(Quit);

            var input = new GameObject("Title Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
            input.GetComponent<EventSystem>().firstSelectedGameObject = startButton.gameObject;
            input.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;
        }

        private void StartGame()
        {
            if (SceneFlow.IsBusy) return;
            string scene = GameSession.RoomScene(1);
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"[TitleScreen] 빌드 설정에 없는 씬: {scene}");
                return;
            }
            GameSession.NewGame();
            startButton.interactable = quitButton.interactable = false;
            SceneFlow.Load(scene);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private Button MakeButton(Transform parent, string label, float y, Color fill, Color highlight, Color border)
        {
            var frame = Place(parent, label, new Vector2(-243f, y), new Vector2(230f, 48f));
            var outline = frame.gameObject.AddComponent<Image>();
            outline.color = border;

            var inner = Place(frame, "Fill", Vector2.zero, new Vector2(226f, 44f));
            var image = inner.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = new ColorBlock
            {
                normalColor = fill,
                highlightedColor = highlight,
                selectedColor = highlight,
                pressedColor = fill * new Color(0.7f, 0.7f, 0.7f),
                disabledColor = fill,
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };

            var text = Place(frame, "Label", Vector2.zero, frame.sizeDelta).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = 22;
            text.text = label;
            text.color = new Color32(253, 237, 224, 255);
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return button;
        }

        private static void Picture(Transform parent, string name, Texture2D texture, Vector2 center, float width)
        {
            var size = new Vector2(width, width * texture.height / texture.width);
            var image = Place(parent, name, center, size).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }

        private static RectTransform Place(Transform parent, string name, Vector2 center, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
