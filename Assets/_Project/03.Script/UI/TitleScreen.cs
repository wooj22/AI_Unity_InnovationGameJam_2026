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
        private const int TopLineLetters = 9;
        private const int BottomLineLetters = 5;
        [SerializeField] private Texture2D logo;
        [SerializeField] private Texture2D background;
        [SerializeField] private Font font;
        [SerializeField] private float logoWidth = 420f;
        [SerializeField] private float logoHeightOffset = 166f;
        [SerializeField, Min(0f)] private float logoFloatHeight = 6f;
        [SerializeField, Min(0.1f)] private float logoFloatPeriod = 2.8f;
        [Tooltip("메인 메뉴의 가로 위치 (기준 해상도 960×540, 0이 화면 중앙)")]
        [SerializeField] private float buttonsOffsetX = 296f;
        [Tooltip("첫 메뉴 버튼 중심 높이 (기준 해상도 960×540, 0이 화면 중앙)")]
        [SerializeField] private float buttonsTopY = -70f;

        private MenuView menu;
        private Button[] buttons;
        private TitleBackdrop backdrop;
        private Sprite backdropSprite;
        private Texture2D glowTexture;
        private RectTransform main;
        private RectTransform settingsPage;
        private CanvasGroup logoEntrance;
        private readonly (RectTransform rect, Vector2 restPosition)[] logoLetters =
            new (RectTransform, Vector2)[TopLineLetters + BottomLineLetters];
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
            var art = MenuView.Place(menu.Root, "Toy castle backdrop", Vector2.zero, Vector2.zero);
            backdrop = art.gameObject.AddComponent<TitleBackdrop>();
            backdropSprite = Sprite.Create(background, new Rect(0, 0, background.width, background.height),
                Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
            backdrop.sprite = backdropSprite;
            backdrop.raycastTarget = false;
            var aspect = art.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = (float)background.width / background.height;
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            menu.Dim(0.14f);
            glowTexture = CreateGlowTexture();
            BuildEmbers();

            main = menu.Page("Title");
            BuildLogo();

            (RectTransform page, Selectable first) settings = default;
            buttons = menu.ButtonsFrom(main, buttonsTopY, ("게임 시작", StartGame),
                ("설정", () => ShowPage(settings.page, settings.first)), ("종료", Quit));
            foreach (Button button in buttons)
                ((RectTransform)button.transform).anchoredPosition += Vector2.right * buttonsOffsetX;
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
                AnimateLogo(pageTime, time);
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

        private void BuildLogo()
        {
            var rect = MenuView.Place(main, "Nightmare Teddy logo",
                new Vector2(0f, logoHeightOffset), Vector2.zero);
            logoEntrance = rect.gameObject.AddComponent<CanvasGroup>();
            BuildLogoLine(rect, "NIGHTMARE", 0, 21f, 16f, 0.5f);
            BuildLogoLine(rect, "TEDDY", TopLineLetters, 34f, -16f, 0f);
        }

        private void BuildLogoLine(RectTransform parent, string word, int start, float spacing, float y, float uvY)
        {
            // Each row of the atlas uses nine equal cells, ordered left to right.
            float scale = logoWidth / 190f;
            float uvWidth = 1f / TopLineLetters;
            var size = new Vector2(logo.width * uvWidth, logo.height * 0.5f) * scale;
            for (int i = 0; i < word.Length; i++)
            {
                var center = new Vector2((i - (word.Length - 1) * 0.5f) * spacing, y) * scale;
                RectTransform letter = MenuView.Place(parent, word[i].ToString(), center, size);
                var image = letter.gameObject.AddComponent<RawImage>();
                image.texture = logo;
                image.uvRect = new Rect(i * uvWidth, uvY, uvWidth, 0.5f);
                image.raycastTarget = false;
                logoLetters[start + i] = (letter, center);
            }
        }

        private void AnimateLogo(float pageTime, float time)
        {
            logoEntrance.alpha = Ease(pageTime / 0.44f);
            float phase = time * (2f * Mathf.PI / logoFloatPeriod);
            for (int i = 0; i < logoLetters.Length; i++)
            {
                (RectTransform letter, Vector2 center) = logoLetters[i];
                float letterPhase = phase + i * 1.17f;
                letter.anchoredPosition = center + Vector2.up * (Mathf.Sin(letterPhase) * logoFloatHeight);
                letter.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(letterPhase) * 1.6f);
            }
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
