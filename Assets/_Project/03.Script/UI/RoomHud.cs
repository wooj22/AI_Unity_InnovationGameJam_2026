using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    [RequireComponent(typeof(RoomController))]
    public sealed class RoomHud : MonoBehaviour
    {
        private const float HintDuration = 4f;

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private static readonly Color Dark = new Color32(25, 18, 25, 255);
        private static readonly Color Trim = new Color32(174, 137, 98, 255);
        private static readonly Color Light = new Color32(255, 230, 176, 255);
        private static readonly Color HealthRed = new Color32(193, 41, 58, 255);

        [SerializeField] private Sprite portrait;
        [SerializeField] private Sprite healthFrame;
        [SerializeField] private Sprite roomPlaque;
        [SerializeField] private Sprite bossFrame;
        [SerializeField] private Sprite bossFill;
        [SerializeField] private Sprite bossNameplate;
        [SerializeField] private Font hudFont;

        private RoomController room;
        private PlayerHealth health;
        private WeaponMagazine magazine;
        private Canvas canvas;
        private CanvasScaler scaler;
        private Sprite solid;
        private Font fallbackFont;
        private Image healthFill;
        private CanvasGroup banner;
        private Text hint;
        private Text ammo;
        private int lastHealth;
        private float damageFlashUntil;
        private float bannerUntil;
        private float hintUntil;

        public BossHealthBar BossBar { get; private set; }

        private void Awake()
        {
            room = GetComponent<RoomController>();
            Build();
        }

        private void Start()
        {
            health = room.Player;
            lastHealth = health.Current;
            SetHealth(health.Current, health.Max);
            magazine = health.GetComponent<MachineGun>().Magazine;
            UpdateAmmo();

            health.OnChanged += SetHealth;
            magazine.Changed += UpdateAmmo;
            room.OnWaveStarted += OnWaveStarted;
        }

        private void OnEnable()
        {
            room.OnEntered += OnEntered;
            canvas.enabled = true;
        }

        private void OnDisable()
        {
            room.OnEntered -= OnEntered;
            if (canvas != null) canvas.enabled = false;
        }

        private void OnDestroy()
        {
            if (health != null) health.OnChanged -= SetHealth;
            if (magazine != null) magazine.Changed -= UpdateAmmo;
            room.OnWaveStarted -= OnWaveStarted;
            if (canvas != null) Destroy(canvas.gameObject);
            Destroy(solid);
            if (fallbackFont != null) Destroy(fallbackFont);
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            SetIntegerScale();
            UpdateHealthColor(time);
            UpdateMessages(time);
            BossBar?.Tick(time);
        }

        private void SetIntegerScale()
        {
            float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(Screen.width / 480f, Screen.height / 270f)));
            if (scaler.scaleFactor != scale) scaler.scaleFactor = scale;
        }

        private void SetHealth(int current, int max)
        {
            healthFill.fillAmount = max > 0 ? (float)current / max : 0f;
            if (current < lastHealth) damageFlashUntil = Time.unscaledTime + 0.2f;
            lastHealth = current;
        }

        private void UpdateHealthColor(float time)
        {
            float pulse = lastHealth == 1 ? 0.2f + 0.2f * Mathf.Cos(time * 2f * Mathf.PI / 0.6f) : 0f;
            healthFill.color = Color.Lerp(HealthRed, Light, time < damageFlashUntil ? 0.8f : pulse);
        }

        private void OnEntered()
        {
            if (banner != null) bannerUntil = Time.unscaledTime + 2.8f;
            if (room.RoomIndex == 1) ShowHint("WASD 이동 / Shift 달리기 / Space 대시");
        }

        private void UpdateAmmo()
        {
            string status = magazine.IsReloading ? "  장전 중" : magazine.Rounds == 0 ? "  R 장전" : string.Empty;
            ammo.text = $"{magazine.Rounds} / {magazine.Capacity}{status}";
        }

        private void OnWaveStarted(int wave)
        {
            if (room.RoomIndex == 1 && wave == 0) ShowHint("마우스 조준 / 좌클릭 홀드 사격 / R 장전");
        }

        private void ShowHint(string text)
        {
            hint.text = text;
            hintUntil = Time.unscaledTime + HintDuration;
            hint.transform.parent.gameObject.SetActive(true);
        }

        private void UpdateMessages(float time)
        {
            if (banner != null)
            {
                float left = bannerUntil - time;
                banner.alpha = Mathf.Clamp01(Mathf.Min((2.8f - left) / 0.3f, left / 0.5f));
            }
            if (hint != null && time >= hintUntil) hint.transform.parent.gameObject.SetActive(false);
        }

        private void Build()
        {
            var root = new GameObject("Room HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            SetIntegerScale();

            solid = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero, 1);
            if (hudFont == null)
                fallbackFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 12);
            var host = (RectTransform)root.transform;
            BuildPlayer(host);
            if (room.RoomIndex == 4) BuildBoss(host);
            else BuildBanner(host);
            if (room.RoomIndex == 1)
            {
                var panel = Picture(host, "Tutorial", BottomCenter, new Vector2(0, 24), new Vector2(240, 19), Dark);
                hint = Label(panel.rectTransform, string.Empty, Light, 12, true);
                panel.gameObject.SetActive(false);
            }
        }

        private void BuildPlayer(RectTransform host)
        {
            Picture(host, "Teddy portrait", TopLeft, new Vector2(4, -2), new Vector2(36, 36),
                portrait == null ? Trim : Color.white, portrait);

            var bar = Place(host, "Player health", TopLeft, new Vector2(36, -12), new Vector2(132, 15));
            var insidePosition = new Vector2(8, -4);
            var insideSize = new Vector2(116, 7);
            if (healthFrame == null) Picture(bar, "Frame", TopLeft, Vector2.zero, bar.sizeDelta, Trim);
            Picture(bar, "Empty health", TopLeft, insidePosition, insideSize, Dark);
            healthFill = Fill(Picture(bar, "Current health", TopLeft, insidePosition, insideSize, HealthRed));
            if (healthFrame != null) Picture(bar, "Frame", TopLeft, Vector2.zero, bar.sizeDelta, Color.white, healthFrame);

            var ammoPanel = Picture(host, "Magazine", TopLeft, new Vector2(44, -29), new Vector2(96, 16), Dark);
            ammo = Label(ammoPanel.rectTransform, string.Empty, Light, 11, true);
        }

        private void BuildBanner(RectTransform host)
        {
            var plaque = Picture(host, "Room name", TopCenter, new Vector2(0, -8), new Vector2(82, 18),
                roomPlaque == null ? Light : Color.white, roomPlaque);
            banner = plaque.gameObject.AddComponent<CanvasGroup>();
            banner.alpha = 0f;
            Picture(plaque.rectTransform, "Left trim", TopCenter, new Vector2(-55, -8), new Vector2(24, 1), Light);
            Picture(plaque.rectTransform, "Right trim", TopCenter, new Vector2(55, -8), new Vector2(24, 1), Light);
            Label(plaque.rectTransform, room.RoomName, Dark, 11, false);
        }

        private void BuildBoss(RectTransform host)
        {
            var bar = Place(host, "Boss health", BottomCenter, new Vector2(0, 12), new Vector2(332, 17));
            var frame = Picture(bar, "Frame", BottomCenter, Vector2.zero, bar.sizeDelta,
                bossFrame == null ? Trim : Color.white, bossFrame);
            var insidePosition = new Vector2(0, 4);
            var insideSize = new Vector2(320, 9);
            Picture(bar, "Empty health", BottomCenter, insidePosition, insideSize, Dark);
            var damage = Fill(Picture(bar, "Damage trail", BottomCenter, insidePosition, insideSize, Light));
            var current = Fill(Picture(bar, "Current health", BottomCenter, insidePosition, insideSize,
                bossFill == null ? HealthRed : Color.white, bossFill));
            var nameplate = Picture(bar, "Boss nameplate", BottomCenter, new Vector2(0, 12), new Vector2(84, 14),
                bossNameplate == null ? Dark : Color.white, bossNameplate);
            BossBar = new BossHealthBar(bar.gameObject, Label(nameplate.rectTransform, string.Empty, Light, 11, true),
                frame, current, damage);
        }

        private Text Label(RectTransform parent, string value, Color color, int size, bool outline)
        {
            var rect = Place(parent, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, parent.sizeDelta);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = hudFont != null ? hudFont : fallbackFont;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var edge = label.gameObject.AddComponent<Outline>();
                edge.effectDistance = new Vector2(1f, -1f);
                edge.effectColor = Color.black;
            }
            return label;
        }

        private static RectTransform Place(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Picture(Transform parent, string name, Vector2 anchor, Vector2 position,
            Vector2 size, Color color, Sprite sprite = null)
        {
            var image = Place(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private Image Fill(Image image)
        {
            if (image.sprite == null) image.sprite = solid;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            return image;
        }
    }
}
