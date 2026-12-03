using System.Collections;
using NightmareTeddy.Core;
using NightmareTeddy.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    internal sealed class PauseScreen : MonoBehaviour
    {
        private InputAction pauseKey;
        private PlayerHealth player;
        private PlayerInputReader input;
        private MenuView menu;
        private RectTransform main;
        private Button[] buttons;
        private bool paused, showingSettings, leaving, resuming;
        private bool previousAudioPause;
        private float previousTimeScale;

        public void Setup(PlayerHealth target, Font font)
        {
            player = target;
            input = player.GetComponent<PlayerInputReader>();
            menu = new MenuView(transform, font, 800);
            menu.Dim(0.72f);
            main = menu.Page("Pause");
            menu.Panel(main, "일시 정지");
            (RectTransform page, Selectable first) settings = default;
            buttons = menu.Buttons(main, ("계속하기", Resume),
                ("설정", () =>
                {
                    showingSettings = true;
                    menu.Show(settings.page, settings.first);
                }), ("타이틀로", ReturnToTitle));
            settings = menu.SettingsPage(BackFromSettings);
            menu.SetVisible(false);

            pauseKey = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pauseKey.Enable();
        }

        private void Update()
        {
            if (pauseKey == null || !pauseKey.WasPressedThisFrame() || leaving || resuming) return;
            if (showingSettings)
            {
                GameAudio.Play(Sfx.UiClick); // 뒤로 버튼과 같은 소리
                BackFromSettings();
            }
            else if (paused) Resume();
            else if (!SceneFlow.IsBusy && !player.IsDead && input.Enabled && !input.Scripted
                && !input.StageEntryMove.HasValue && Time.timeScale > 0f)
                Open();
        }

        private void Open()
        {
            paused = true;
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            GameAudio.Play(Sfx.UiPause);
            input.SetEnabled(false);
            menu.Show(main, buttons[0]);
            menu.SetVisible(true);
        }

        private void BackFromSettings()
        {
            showingSettings = false;
            menu.Show(main, buttons[1]);
        }

        private void Resume()
        {
            if (!paused || leaving || resuming) return;
            resuming = true;
            GameAudio.Play(Sfx.UiPause);
            menu.SetVisible(false);
            StartCoroutine(ResumeNextFrame());
        }

        private IEnumerator ResumeNextFrame()
        {
            // Space is both menu submit and gameplay dash. Keep the input blocked for the submit frame.
            yield return null;
            RestoreTimeAndAudio();
            resuming = false;
            if (!player.IsDead) input.SetEnabled(true);
        }

        private void ReturnToTitle()
        {
            string title = GameSession.TitleScene;
            if (leaving || SceneFlow.IsBusy || !Application.CanStreamedLevelBeLoaded(title)) return;
            leaving = true;
            menu.SetVisible(false);
            // SceneFlow unfreezes time to load the scene. Keep gameplay frozen through the fade.
            SceneFlow.Load(title);
            Time.timeScale = 0f;
        }

        private void OnDestroy()
        {
            pauseKey?.Dispose();
            menu?.Dispose();
            if (paused) RestoreTimeAndAudio();
        }

        private void RestoreTimeAndAudio()
        {
            paused = false;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
        }
    }
}
