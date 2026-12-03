using NightmareTeddy.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    public sealed class TitleScreen : MonoBehaviour
    {
        private static readonly Color Amber = new Color32(255, 153, 63, 255);
        private static readonly Color Violet = new Color32(137, 65, 199, 255);
        private static readonly Color Blood = new Color32(196, 22, 48, 255);
        [SerializeField] private Texture2D logo;
        [SerializeField] private Texture2D background;
        [SerializeField] private Font font;
        [SerializeField] private float logoWidth = 540f;
        [SerializeField] private float logoHeightOffset = 119f;
        [Tooltip("첫 메뉴 버튼 중심 높이 (기준 해상도 960×540, 0이 화면 중앙)")]
        [SerializeField] private float buttonsTopY = -70f;

        private MenuView menu;
        private Button[] buttons;
        private TitleBackdrop backdrop;
        private Sprite backdropSprite;
        private Texture2D glowTexture;
        private RectTransform main;
        private RectTransform settingsPage;
        private RectTransform logoRect;
        private RawImage logoImage;
        private RawImage logoGlow;
        private RectTransform logoRule;
        private CanvasGroup settingsEntrance;
        private MenuButtonEffects[] buttonEffects;
        private Image[] embers;
        private float openedAt;
        private float pageOpenedAt;
        private InputAction backKey;

        private void Awake()
        {
            var camera = new GameObject("Title Camera").AddComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 12, 22, 255);
            camera.cullingMask = 0;

            menu = new MenuView(transform, font, 10);
            var art = MenuView.Place(menu.Root, "Teddy background", Vector2.zero, Vector2.zero);
            backdrop = art.gameObject.AddComponent<TitleBackdrop>();
            backdropSprite = Sprite.Create(background, new Rect(0, 0, background.width, background.height),
                Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
            backdrop.sprite = backdropSprite;
            backdrop.raycastTarget = false;
            var aspect = art.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = (float)background.width / background.height;
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            menu.Dim(0.28f);
            glowTexture = CreateGlowTexture();
            BuildEmbers();

            main = menu.Page("Title");
            var logoCenter = new Vector2(0f, logoHeightOffset);
            logoGlow = Glow(main, "Logo backlight", logoCenter, new Vector2(690f, 277f), Blood);
            logoRule = MenuView.Place(main, "Logo light streak", logoCenter + Vector2.down * 85f,
                new Vector2(300f, 2f));
            Solid(logoRule, new Color32(230, 70, 80, 220));
            logoRect = MenuView.Place(main, "Nightmare Teddy logo", logoCenter,
                new Vector2(logoWidth, logoWidth * logo.height / logo.width));
            logoImage = logoRect.gameObject.AddComponent<RawImage>();
            logoImage.texture = logo;
            logoImage.raycastTarget = false;
            var shadow = logoRect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.015f, 0.08f, 0.85f);
            shadow.effectDistance = new Vector2(3f, -4f);

            (RectTransform page, Selectable first) settings = default;
            buttons = menu.ButtonsFrom(main, buttonsTopY, ("게임 시작", StartGame),
                ("설정", () => ShowPage(settings.page, settings.first)), ("종료", Quit));
            settings = menu.SettingsPage(() => ShowPage(main, buttons[1]));
            settingsPage = settings.page;
            settingsEntrance = settingsPage.gameObject.AddComponent<CanvasGroup>();
            buttonEffects = BuildButtonEffects();
            openedAt = Time.unscaledTime;
            ShowPage(main, buttons[0]);
            backKey = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            backKey.Enable();
        }

        private void ShowPage(RectTransform page, Selectable first)
        {
            pageOpenedAt = Time.unscaledTime;
            menu.Show(page, first);
            Animate(Time.unscaledTime);
        }

        private void Update()
        {
            if (backKey.WasPressedThisFrame() && settingsPage.gameObject.activeSelf)
            {
                GameAudio.Play(Sfx.UiClick);
                ShowPage(main, buttons[1]);
            }
            Animate(Time.unscaledTime);
        }

        private void Animate(float now)
        {
            float time = now - openedAt;
            float pageTime = now - pageOpenedAt;
            backdrop.ShowFrame(time);
            AnimateEmbers(time);

            if (main.gameObject.activeSelf)
            {
                float reveal = Ease(pageTime / 0.52f);
                logoRect.anchoredPosition = new Vector2(0f,
                    logoHeightOffset + (1f - reveal) * 28f + Mathf.Sin(time * 1.8f) * 2f);
                logoRect.localScale = Vector3.one * Mathf.Lerp(1.13f, 1f, reveal);
                logoImage.color = WithAlpha(Color.white, reveal);
                logoGlow.color = WithAlpha(Blood, reveal * (0.55f + Mathf.Sin(time * 2f) * 0.12f));
                logoRule.localScale = new Vector3(reveal * (0.94f + 0.06f * Mathf.Sin(time * 2.4f)), 1f, 1f);
            }
            else
            {
                float reveal = Ease(pageTime / 0.26f);
                settingsEntrance.alpha = reveal;
                settingsEntrance.transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, reveal);
            }

            foreach (MenuButtonEffects effect in buttonEffects)
                effect.Animate(pageTime, time);
        }

        private MenuButtonEffects[] BuildButtonEffects()
        {
            Button[] settingsButtons = settingsPage.GetComponentsInChildren<Button>(true);
            var effects = new MenuButtonEffects[buttons.Length + settingsButtons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                effects[i] = new MenuButtonEffects(this, buttons[i], i, Amber);
            }
            for (int i = 0; i < settingsButtons.Length; i++)
                effects[buttons.Length + i] = new MenuButtonEffects(this, settingsButtons[i], i, Violet);
            return effects;
        }

        private void BuildEmbers()
        {
            embers = new Image[32];
            for (int i = 0; i < embers.Length; i++)
            {
                float size = 2f + i % 4;
                var rect = MenuView.Place(menu.Root, "Ember", Vector2.zero, Vector2.one * size);
                embers[i] = Solid(rect, i % 6 == 0 ? Violet : Amber);
            }
        }

        private void AnimateEmbers(float time)
        {
            Vector2 size = menu.Root.rect.size;
            for (int i = 0; i < embers.Length; i++)
            {
                float rise = Mathf.Repeat(i * 0.618f + time * (0.055f + i % 5 * 0.016f), 1f);
                float x = Mathf.Repeat(i * 0.381f, 1f) - 0.5f;
                Image ember = embers[i];
                ember.rectTransform.anchoredPosition = new Vector2(x * size.x + Mathf.Sin(time * 1.4f + i) * 17f,
                    (rise - 0.5f) * size.y);
                float fade = Mathf.Sin(rise * Mathf.PI) * (0.53f + 0.28f * Mathf.Sin(time * 5f + i));
                ember.color = WithAlpha(ember.color, fade);
            }
        }

        private static Texture2D CreateGlowTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Title glow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var point = new Vector2((x + 0.5f) / size, (y + 0.5f) / size) * 2f - Vector2.one;
                    float falloff = Mathf.Clamp01(1f - point.sqrMagnitude);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(falloff * falloff * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private RawImage Glow(Transform parent, string name, Vector2 center, Vector2 size, Color color)
        {
            var glow = MenuView.Place(parent, name, center, size).gameObject.AddComponent<RawImage>();
            glow.texture = glowTexture;
            glow.color = color;
            glow.raycastTarget = false;
            return glow;
        }

        private static Image Solid(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static float Ease(float progress) => 1f - Mathf.Pow(1f - Mathf.Clamp01(progress), 3f);

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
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
            GameAudio.Play(Sfx.GameStart);
            GameAudio.DuckBgm(); // 시작음이 들리게 타이틀곡을 줄인 채 Castle로 넘어간다.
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

        private void OnDestroy()
        {
            backKey?.Dispose();
            menu?.Dispose();
            Destroy(backdropSprite);
            Destroy(glowTexture);
        }

        private sealed class MenuButtonEffects
        {
            private readonly Button button;
            private readonly RectTransform rect;
            private readonly Vector2 position;
            private readonly CanvasGroup revealGroup;
            private readonly RawImage glow;
            private readonly Image leftMark;
            private readonly Image rightMark;
            private readonly int order;
            private readonly Color accent;
            private bool hovered;
            private float highlight;

            public MenuButtonEffects(TitleScreen owner, Button button, int order, Color accent)
            {
                this.button = button;
                this.order = order;
                this.accent = accent;
                rect = (RectTransform)button.transform;
                position = rect.anchoredPosition;
                revealGroup = button.gameObject.AddComponent<CanvasGroup>();
                glow = owner.Glow(rect, "Button backlight", Vector2.zero, new Vector2(302f, 63f), accent);
                glow.transform.SetAsFirstSibling();
                leftMark = Mark("Left selection mark");
                rightMark = Mark("Right selection mark");

                var trigger = button.gameObject.AddComponent<EventTrigger>();
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => hovered = true);
                trigger.triggers.Add(enter);
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => hovered = false);
                trigger.triggers.Add(exit);
            }

            public void Animate(float pageTime, float time)
            {
                if (!button.gameObject.activeInHierarchy)
                {
                    hovered = false;
                    highlight = 0f;
                    return;
                }

                var events = EventSystem.current;
                bool focused = button.interactable && (hovered ||
                    (events != null && events.currentSelectedGameObject == button.gameObject));
                highlight = Mathf.MoveTowards(highlight, focused ? 1f : 0f, Time.unscaledDeltaTime * 7f);
                float reveal = Ease((pageTime - 0.08f - order * 0.085f) / 0.32f);
                revealGroup.alpha = reveal;
                revealGroup.blocksRaycasts = reveal > 0.5f;
                rect.anchoredPosition = position + Vector2.down * (24f * (1f - reveal));
                rect.localScale = Vector3.one * (0.96f + 0.04f * reveal + highlight * 0.045f);
                float pulse = 0.78f + 0.22f * Mathf.Sin(time * 5.4f);
                glow.color = WithAlpha(accent, highlight * pulse);
                float markOffset = rect.sizeDelta.x * 0.5f + 13f + (1f - pulse) * 12f;
                leftMark.rectTransform.anchoredPosition = Vector2.left * markOffset;
                rightMark.rectTransform.anchoredPosition = Vector2.right * markOffset;
                leftMark.color = rightMark.color = WithAlpha(accent, highlight);
            }

            private Image Mark(string name)
            {
                var mark = MenuView.Place(rect, name, Vector2.zero, Vector2.one * 7f);
                mark.localRotation = Quaternion.Euler(0f, 0f, 45f);
                return Solid(mark, accent);
            }
        }
    }
}
