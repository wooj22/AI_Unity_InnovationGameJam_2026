using NightmareTeddy.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    public sealed class TitleScreen : MonoBehaviour
    {
        [SerializeField] private Texture2D logo;
        [SerializeField] private Texture2D background;
        [SerializeField] private Font font;

        private MenuView menu;
        private Button[] buttons;

        private void Awake()
        {
            var camera = new GameObject("Title Camera").AddComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 12, 22, 255);
            camera.cullingMask = 0;

            menu = new MenuView(transform, font, 10);
            var art = MenuView.Place(menu.Root, "Teddy background", Vector2.zero, Vector2.zero);
            var backgroundImage = art.gameObject.AddComponent<RawImage>();
            backgroundImage.texture = background;
            backgroundImage.raycastTarget = false;
            var aspect = art.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = (float)background.width / background.height;
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            menu.Dim(0.23f);

            var main = menu.Page("Title");
            var logoRect = MenuView.Place(main, "Nightmare Teddy logo", new Vector2(0f, 171f),
                new Vector2(400f, 400f * logo.height / logo.width));
            var logoImage = logoRect.gameObject.AddComponent<RawImage>();
            logoImage.texture = logo;
            logoImage.raycastTarget = false;

            (RectTransform page, Button first) settings = default;
            buttons = menu.Buttons(main, ("게임 시작", StartGame),
                ("설정", () => menu.Show(settings.page, settings.first)), ("종료", Quit));
            settings = menu.SettingsPage(() => menu.Show(main, buttons[1]));
            menu.Show(main, buttons[0]);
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
            foreach (Button button in buttons) button.interactable = false;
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

        private void OnDestroy() => menu?.Dispose();
    }
}
