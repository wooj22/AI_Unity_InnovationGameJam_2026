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
        private const int LogoAtlasColumns = 9;
        [SerializeField] private Texture2D logo;
        [SerializeField] private Texture2D background;
        [SerializeField] private Font font;
        [SerializeField] private float logoWidth = 420f;
        [SerializeField] private float logoHeightOffset = 156f;
        [SerializeField, Min(0f)] private float logoFloatHeight = 3.5f;
        [SerializeField, Min(0.1f)] private float logoFloatPeriod = 2.8f;
        [Tooltip("메인 메뉴의 가로 위치 (기준 해상도 960×540, 0이 화면 중앙)")]
        [SerializeField] private float buttonsOffsetX = 296f;
        [Tooltip("첫 메뉴 버튼 중심 높이 (기준 해상도 960×540, 0이 화면 중앙)")]
        [SerializeField] private float buttonsTopY = -70f;

        private MenuView menu;
        private Button[] buttons;
        private Button startButton;
        private Button settingsButton;
        private InputAction resetKey;
        private TitleBackdrop backdrop;
        private Sprite backdropSprite;
        private Texture2D nightmareBackground;
        private Texture2D nightmareLogo;
        private RawImage[] logoMiasma;
        private Texture2D cloudTexture;
        private RawImage[] clouds;
        [Header("배경 구름")]
        [SerializeField, Min(0)] private int cloudCount = 7;
        [Tooltip("구름이 흘러가는 속도 (기준 해상도 픽셀/초, 크기별로 0.6~1.2배)")]
        [SerializeField] private float cloudSpeed = 9f;
        [SerializeField] private Color cloudColor = new Color32(170, 100, 205, 165);
        [Tooltip("엔딩 후 로고 뒤에서 일렁이는 어두운 기운 색")]
        [SerializeField] private Color miasmaColor = new Color32(18, 2, 30, 255);
        [Tooltip("어두운 기운 바깥의 보랏빛 번짐")]
        [SerializeField] private Color miasmaRimColor = new Color32(185, 70, 255, 210);
        [Header("엔딩 후 악몽에 물든 테디")]
        [Tooltip("테디 외곽 다각형 (배경 그림 픽셀, 왼쪽 위 0,0). 바닥·대문도 분홍이라 이 밖은 칠하지 않는다")]
        [SerializeField] private Vector2[] teddyOutline =
        {
            new(670, 400), new(1000, 400), new(1000, 735), new(905, 735), new(990, 890), new(990, 941), new(670, 941),
        };
        [Tooltip("테디 몸 위의 분홍 지점 (배경 그림 픽셀, 왼쪽 위 0,0). 여기서부터 이어진 분홍만 칠한다")]
        [SerializeField] private Vector2Int[] teddySeeds =
        {
            new(760, 520), new(720, 440), new(940, 680), new(965, 690), new(780, 820),
            new(880, 870), new(760, 700), new(790, 760), new(800, 870),
        };
        [SerializeField, Range(0f, 1f)] private float nightmareHue = 0.76f;
        [SerializeField, Range(0f, 1f)] private float nightmareDarken = 0.78f;
        private Texture2D glowTexture;
        private RectTransform main;
        private RectTransform settingsPage;
        private CanvasGroup logoEntrance;
        private RectTransform logoTopLine;
        private RectTransform logoBottomLine;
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
            if (GameSession.EndingSeen) nightmareBackground = TintTeddy(background);
            Texture2D shown = nightmareBackground != null ? nightmareBackground : background;
            backdropSprite = Sprite.Create(shown, new Rect(0, 0, shown.width, shown.height),
                Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
            backdrop.sprite = backdropSprite;
            backdrop.raycastTarget = false;
            var aspect = art.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = (float)background.width / background.height;
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            BuildClouds();
            menu.Dim(0.14f);
            glowTexture = CreateGlowTexture();
            BuildEmbers();

            main = menu.Page("Title");
            BuildLogo();

            (RectTransform page, Selectable first) settings = default;
            var items = new System.Collections.Generic.List<(string, System.Action)>
            {
                ("게임 시작", StartGame), ("설정", () => ShowPage(settings.page, settings.first)), ("종료", Quit),
            };
            // 악몽에 감염된 상태(엔딩을 봄)일 때만 게임 시작 위에 리셋 버튼을 둔다. 버튼 한 칸(55)만큼 위에서 시작.
            bool infected = GameSession.EndingSeen;
            if (infected) items.Insert(0, ("악몽 감염 리셋", ResetNightmare));
            buttons = menu.ButtonsFrom(main, buttonsTopY + (infected ? 55f : 0f), items.ToArray());
            foreach (Button button in buttons)
                ((RectTransform)button.transform).anchoredPosition += Vector2.right * buttonsOffsetX;
            startButton = buttons[infected ? 1 : 0];
            settingsButton = buttons[infected ? 2 : 1];
            settings = menu.SettingsPage(() => ShowPage(main, settingsButton));
            settingsPage = settings.page;
            settingsEntrance = settingsPage.gameObject.AddComponent<CanvasGroup>();
            buttonEffects = BuildButtonEffects();
            openedAt = Time.unscaledTime;
            ShowPage(main, startButton);
            backKey = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            backKey.Enable();
            resetKey = new InputAction("Reset nightmare", InputActionType.Button, "<Keyboard>/0");
            resetKey.AddBinding("<Keyboard>/numpad0");
            resetKey.Enable();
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
                ShowPage(main, settingsButton);
            }
            if (resetKey.WasPressedThisFrame() && GameSession.EndingSeen)
            {
                GameAudio.Play(Sfx.UiClick);
                ResetNightmare();
            }
            Animate(Time.unscaledTime);
        }

        private void Animate(float now)
        {
            float time = now - openedAt;
            float pageTime = now - pageOpenedAt;
            backdrop.ShowFrame(time);
            AnimateClouds(time);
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
            float scale = logoWidth / 190f;
            if (GameSession.EndingSeen)
            {
                // 악몽에 잠식된 로고: 글자 뒤에 보랏빛 번짐과 검은 기운 덩어리가 일렁인다.
                nightmareLogo = TintLogo(logo);
                logoMiasma = new RawImage[9];
                logoMiasma[0] = Glow(rect, "Miasma rim", Vector2.zero, new Vector2(logoWidth * 1.7f, 200f), miasmaRimColor);
                for (int i = 1; i < logoMiasma.Length; i++)
                    logoMiasma[i] = Glow(rect, "Miasma", Vector2.zero, Vector2.one * (100f + i % 3 * 34f), miasmaColor);
            }
            logoTopLine = BuildLogoLine(rect, "NIGHTMARE", 21f, 16f, 0.5f, scale);
            logoBottomLine = BuildLogoLine(rect, "TEDDY", 34f, -16f, 0f, scale);
        }

        private RectTransform BuildLogoLine(RectTransform parent, string word, float spacing, float y,
            float uvY, float scale)
        {
            // Each row of the atlas uses nine equal cells, ordered left to right.
            float uvWidth = 1f / LogoAtlasColumns;
            var size = new Vector2(logo.width * uvWidth, logo.height * 0.5f) * scale;
            var line = MenuView.Place(parent, word, Vector2.zero, Vector2.zero);
            for (int i = 0; i < word.Length; i++)
            {
                var center = new Vector2((i - (word.Length - 1) * 0.5f) * spacing, y) * scale;
                RectTransform letter = MenuView.Place(line, word[i].ToString(), center, size);
                var image = letter.gameObject.AddComponent<RawImage>();
                image.texture = nightmareLogo != null ? nightmareLogo : logo;
                image.uvRect = new Rect(i * uvWidth, uvY, uvWidth, 0.5f);
                image.raycastTarget = false;
            }
            return line;
        }

        private void AnimateLogo(float pageTime, float time)
        {
            logoEntrance.alpha = Ease(pageTime / 0.44f);
            float phase = time * (2f * Mathf.PI / logoFloatPeriod);
            logoTopLine.anchoredPosition = Vector2.up * (Mathf.Sin(phase) * logoFloatHeight);
            logoBottomLine.anchoredPosition = Vector2.up * (Mathf.Sin(phase + 0.8f) * logoFloatHeight);
            if (logoMiasma == null) return;

            logoMiasma[0].color = WithAlpha(miasmaRimColor, miasmaRimColor.a * (0.75f + 0.25f * Mathf.Sin(time * 1.3f)));
            for (int i = 1; i < logoMiasma.Length; i++)
            {
                // 글자 사이에서 검은 연기가 피어올라 커지며 흩어진다 (보랏빛 번짐 위라 검게 보인다).
                float cycle = Mathf.Repeat(time * (0.22f + i % 3 * 0.04f) + i * 0.37f, 1f);
                logoMiasma[i].rectTransform.anchoredPosition = new Vector2(
                    ((i - 1) / 7f - 0.5f) * logoWidth * 0.9f + Mathf.Sin(time * 0.9f + i * 2.3f) * 18f,
                    Mathf.Lerp(-40f, 110f, cycle));
                logoMiasma[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.5f, cycle);
                logoMiasma[i].color = WithAlpha(miasmaColor, miasmaColor.a * Mathf.Sin(cycle * Mathf.PI));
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

        private void BuildClouds()
        {
            cloudTexture = CreateCloudTexture();
            clouds = new RawImage[cloudCount];
            for (int i = 0; i < clouds.Length; i++)
            {
                float scale = 2f + i % 3;
                var rect = MenuView.Place(menu.Root, "Drifting cloud", Vector2.zero,
                    new Vector2(cloudTexture.width, cloudTexture.height) * scale);
                clouds[i] = rect.gameObject.AddComponent<RawImage>();
                clouds[i].texture = cloudTexture;
                clouds[i].uvRect = i % 2 == 0 ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f);
                clouds[i].color = cloudColor;
                clouds[i].raycastTarget = false;
            }
        }

        private void AnimateClouds(float time)
        {
            // 하늘 띠에서 왼쪽 → 오른쪽으로 흘러가고, 화면 밖으로 나가면 반대편에서 다시 들어온다. 먼 구름(작은 것)일수록 느리다.
            Vector2 size = menu.Root.rect.size;
            for (int i = 0; i < clouds.Length; i++)
            {
                RectTransform cloud = clouds[i].rectTransform;
                float span = size.x + cloud.rect.width;
                float speed = cloudSpeed * (0.6f + i % 3 * 0.3f);
                float x = Mathf.Repeat(i * 0.618f * span + time * speed, span) - span * 0.5f;
                float y = size.y * (0.43f - i % 4 * 0.055f) + Mathf.Sin(time * 0.2f + i) * 3f;
                cloud.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
            }
        }

        /// <summary>배경 구름 톤의 작은 픽셀 구름 (윗면 밝은 테두리). 여러 장을 크기만 바꿔 쓴다.</summary>
        private Texture2D CreateCloudTexture()
        {
            const int width = 48, height = 18;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Title cloud",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            var puffs = new[] { new Vector3(10f, 6f, 6f), new Vector3(20f, 9f, 8f), new Vector3(31f, 8f, 7f), new Vector3(40f, 5f, 5f) };
            bool Inside(int x, int y)
            {
                foreach (Vector3 puff in puffs)
                    if (new Vector2((x - puff.x) / puff.z, (y - puff.y) / (puff.z * 0.8f)).sqrMagnitude <= 1f) return true;
                return y <= 4 && x >= 5 && x <= 44;
            }
            Color32 body = new Color32(190, 180, 210, 255), rim = new Color32(255, 255, 255, 255), clear = new Color32(0, 0, 0, 0);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = !Inside(x, y) ? clear : Inside(x, y + 2) ? body : rim;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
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
            // 타이틀에서 시작한 새 게임은 오프닝·튜토리얼·보스 대화를 처음부터 다시 보여 준다 (사망 재시작은 타이틀을 거치지 않아 계속 생략).
            IntroMonologue.ResetOnPlay();
            ControlsTutorial.ResetOnPlay();
            foreach (Button button in buttons) button.interactable = false;
            GameAudio.Play(Sfx.GameStart);
            GameAudio.DuckBgm(); // 시작음이 들리게 타이틀곡을 줄인 채 Castle로 넘어간다.
            SceneFlow.Load(scene);
        }

        /// <summary>악몽 감염(엔딩 기록)을 지우고 타이틀을 다시 불러 원래 테디·로고로 되돌린다.</summary>
        private void ResetNightmare()
        {
            if (SceneFlow.IsBusy) return;
            GameSession.ResetEndingSeen();
            foreach (Button button in buttons) button.interactable = false;
            SceneFlow.Load(GameSession.TitleScene, SceneFlow.FadeColor.White);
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
            resetKey?.Dispose();
            menu?.Dispose();
            Destroy(backdropSprite);
            Destroy(glowTexture);
            if (nightmareBackground != null) Destroy(nightmareBackground);
            if (nightmareLogo != null) Destroy(nightmareLogo);
            Destroy(cloudTexture);
        }

        /// <summary>배경 그림 속 분홍 테디만 보랏빛으로 물들인 사본. 원본 텍스처는 읽기 불가라 GPU로 복사해 읽는다.</summary>
        private static Texture2D ReadableCopy(Texture2D source)
        {
            int width = source.width, height = source.height;
            RenderTexture copy = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, copy);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = copy;
            var result = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = source.filterMode, wrapMode = source.wrapMode };
            result.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(copy);
            return result;
        }

        /// <summary>로고 글자의 분홍 그라데이션을 보랏빛으로 바꾼 사본 (검은 외곽선은 채도가 낮아 그대로).</summary>
        private Texture2D TintLogo(Texture2D source)
        {
            Texture2D result = ReadableCopy(source);
            Color32[] pixels = result.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color.RGBToHSV(pixels[i], out float h, out float s, out float v);
                if (s < 0.2f) continue;
                Color tinted = Color.HSVToRGB(Mathf.Lerp(nightmareHue, 0.82f, v), Mathf.Clamp01(s * 1.1f), v * nightmareDarken);
                tinted.a = pixels[i].a / 255f;
                pixels[i] = tinted;
            }
            result.SetPixels32(pixels);
            result.Apply(false, true);
            return result;
        }

        private Texture2D TintTeddy(Texture2D source)
        {
            Texture2D result = ReadableCopy(source);
            int width = result.width, height = result.height;
            Color32[] pixels = result.GetPixels32();
            // 바닥 타일도 같은 분홍이라 색만으로는 못 가른다: 외곽 다각형 안의 분홍 중
            // 2픽셀 깎은 덩어리가 시드와 이어진 것만 칠해, 가는 틈으로 바닥에 번지지 않게 한다.
            const int r = 2;
            var pink = new bool[pixels.Length];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (!InsideOutline(new Vector2(x, height - 1 - y))) continue;
                Color.RGBToHSV(pixels[y * width + x], out float h, out float s, out float v);
                pink[y * width + x] = (h > 0.86f || h < 0.03f) && s > 0.3f && v > 0.3f;
            }
            var filled = new bool[pixels.Length];
            var open = new System.Collections.Generic.Stack<int>();
            foreach (Vector2Int seed in teddySeeds)
                if (seed.x >= r && seed.x < width - r && seed.y >= r && seed.y < height - r)
                    open.Push((height - 1 - seed.y) * width + seed.x);
            while (open.Count > 0)
            {
                int i = open.Pop();
                if (filled[i] || !Core(i)) continue;
                filled[i] = true;
                open.Push(i - 1); open.Push(i + 1); open.Push(i - width); open.Push(i + width);
            }
            for (int y = r; y < height - r; y++)
            for (int x = r; x < width - r; x++)
            {
                int i = y * width + x;
                if (!pink[i] || !NearFilled(i)) continue;
                Color.RGBToHSV(pixels[i], out float h, out float s, out float v);
                Color tinted = Color.HSVToRGB(nightmareHue, Mathf.Clamp01(s * 1.15f), v * nightmareDarken);
                tinted.a = pixels[i].a / 255f;
                pixels[i] = tinted;
            }
            result.SetPixels32(pixels);
            result.Apply(false, true);
            return result;

            bool Core(int i)
            {
                int x = i % width, y = i / width;
                if (x < r || x >= width - r || y < r || y >= height - r) return false;
                for (int d = -r; d <= r; d++)
                    if (!pink[i + d] || !pink[i + d * width]) return false;
                return true;
            }

            bool NearFilled(int i)
            {
                for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (filled[i + dy * width + dx]) return true;
                return false;
            }
        }

        private bool InsideOutline(Vector2 point)
        {
            bool inside = false;
            for (int a = 0, b = teddyOutline.Length - 1; a < teddyOutline.Length; b = a++)
            {
                Vector2 p = teddyOutline[a], q = teddyOutline[b];
                if ((p.y > point.y) != (q.y > point.y) && point.x < (q.x - p.x) * (point.y - p.y) / (q.y - p.y) + p.x)
                    inside = !inside;
            }
            return inside;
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
