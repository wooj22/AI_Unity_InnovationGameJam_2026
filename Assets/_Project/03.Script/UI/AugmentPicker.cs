using System;
using System.Collections;
using System.Collections.Generic;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    /// <summary>
    /// 증강 카드 선택 (스테이지 클리어 보상). 일반 Stage에서 열린 문을 지나면 페이드 아웃 전에
    /// 보상 카드를 띄우고, 고른 강화나 능력을 적용한다 (RoomController.ExitInterlude).
    /// 연출: 화면 어둡게 → 카드가 아래에서 차례로 솟아올라 뒤집힘 → 마우스/키 선택 → 고른 카드 섬광·반짝이, 나머지는 떨어짐.
    /// 조작: 카드 클릭, 숫자키, ←→(A/D)로 고르고 Enter/Space. 모든 연출은 실시간(unscaled)으로 돈다.
    /// </summary>
    [RequireComponent(typeof(RoomController))]
    public sealed class AugmentPicker : MonoBehaviour
    {
        private static readonly Vector2 CardSize = new Vector2(112f, 152f);
        private const float CardSpacing = 118f;
        private const float CardY = -8f;

        private static readonly Color Dark = new Color32(25, 18, 25, 255);
        private static readonly Color Plate = new Color32(44, 30, 44, 255);
        private static readonly Color BackFace = new Color32(58, 26, 66, 255);
        private static readonly Color Trim = new Color32(174, 137, 98, 255);
        private static readonly Color Light = new Color32(255, 230, 176, 255);
        private static readonly Color WeaponAccent = new Color32(255, 196, 90, 255);
        private static readonly Color ReloadAccent = new Color32(110, 206, 255, 255);
        private static readonly Color MagazineAccent = new Color32(236, 116, 196, 255);

        [Header("연출 (실시간 초)")]
        [SerializeField, Min(0.01f)] private float dimTime = 0.3f;
        [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.72f;
        [SerializeField, Min(0f)] private float firstCardDelay = 0.15f;
        [SerializeField, Min(0f)] private float cardStagger = 0.1f;
        [SerializeField, Min(0.01f)] private float cardRiseTime = 0.38f;
        [SerializeField, Min(0.01f)] private float cardFlipTime = 0.22f;
        [SerializeField, Min(0f)] private float hoverLift = 6f;
        [SerializeField, Min(0f)] private float hoverScale = 0.08f;
        [Tooltip("카드를 고른 뒤 결과를 보여 주는 시간. 그 뒤 카드 UI가 화면 아래로 내려가 사라진다")]
        [SerializeField, Min(0.1f)] private float pickedShowTime = 1f;
        [SerializeField, Min(0.05f)] private float dropTime = 0.35f;
        [SerializeField, Range(0, 64)] private int sparkleCount = 28;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 0.5f;

        /// <summary>HUD 폰트 (RoomHud가 넣는다).</summary>
        public Font Font { get; set; }

        private sealed class Card
        {
            public AugmentCard Data;
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Border;
            public Image Glow;
            public Image Flash;
            public GameObject Front;
            public GameObject Back;
            public Color Accent;
            public string Title;
            public Vector2 Home;
            public float Hover;
            public bool Flipped;
        }

        private sealed class Sparkle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Life;
            public float Age;
        }

        private RoomController room;
        private PlayerArsenal arsenal;
        private Canvas canvas;
        private CanvasScaler scaler;
        private AudioSource audioSource;
        private Image dim;
        private RectTransform titleGroup;
        private CanvasGroup titleAlpha;
        private Text title;
        private Text subtitle;
        private Card[] cards;
        private readonly List<Sparkle> sparkles = new List<Sparkle>();
        private readonly List<UnityEngine.Object> generated = new List<UnityEngine.Object>();
        private Sprite solid;
        private Sprite reloadIcon;
        private Sprite magazineIcon;
        private Sprite railIcon;
        private readonly Dictionary<AugmentKind, Sprite> upgradeIcons = new Dictionary<AugmentKind, Sprite>();
        private AudioClip appearClip, flipClip, hoverClip, pickClip;
        private InputAction point, click, left, right, confirm;
        private InputAction[] direct;
        private Vector2 lastPointer;
        private int highlight = -1;

        private void Awake() => room = GetComponent<RoomController>();

        private void OnEnable() => room.ExitInterlude = Run;

        private void OnDisable()
        {
            if (room.ExitInterlude == (Func<IEnumerator>)Run) room.ExitInterlude = null;
            SetInput(false);
        }

        private void OnDestroy()
        {
            if (direct != null)
            {
                point.Dispose();
                click.Dispose();
                left.Dispose();
                right.Dispose();
                confirm.Dispose();
                foreach (var action in direct) action.Dispose();
            }
            if (canvas != null) Destroy(canvas.gameObject);
            foreach (var item in generated)
                if (item != null) Destroy(item);
        }

        // ---------------------------------------------------------------- 진행

        private IEnumerator Run()
        {
            arsenal = room.Player.GetComponent<PlayerArsenal>();
            highlight = -1;
            var aim = room.Player.GetComponent<AimGuide>();
            if (aim != null) aim.enabled = false; // 조준점 대신 마우스 커서
            Build(Augments.Roll(arsenal));
            SetInput(true);
            if (!GameAudio.Play(Sfx.CardAppear)) Play(appearClip, 0.8f);

            float introEnd = firstCardDelay + cardStagger * (cards.Length - 1) + cardRiseTime + cardFlipTime;
            int chosen = -1;
            for (float t = 0f; chosen < 0; t += Time.unscaledDeltaTime)
            {
                UpdateScale();
                dim.color = new Color(0f, 0f, 0f, dimAlpha * Mathf.Clamp01(t / dimTime));
                float titleIn = EaseOutCubic(Mathf.Clamp01((t - 0.1f) / 0.35f));
                titleAlpha.alpha = titleIn;
                titleGroup.anchoredPosition = new Vector2(0f, Mathf.Round(Mathf.Lerp(118f, 100f, titleIn)));

                bool ready = t >= introEnd;
                if (ready) chosen = ReadChoice();
                for (int i = 0; i < cards.Length; i++) AnimateIntro(cards[i], i, t, ready);
                UpdateSparkles(Time.unscaledDeltaTime);
                yield return null;
            }

            SetInput(false);
            var picked = cards[chosen];
            Augments.Apply(arsenal, room.Player, picked.Data);
            if (!GameAudio.Play(Sfx.CardPick)) Play(pickClip, 1f);
            title.text = $"{picked.Title} 획득!";
            title.color = picked.Accent;
            subtitle.text = string.Empty;
            BurstSparkles(picked);

            Vector2 pickedStart = picked.Root.anchoredPosition;
            for (float o = 0f; o < pickedShowTime; o += Time.unscaledDeltaTime)
            {
                UpdateScale();
                float titlePop = 1f + 0.25f * Mathf.Max(0f, 1f - o / 0.18f);
                titleGroup.localScale = Vector3.one * titlePop;
                for (int i = 0; i < cards.Length; i++)
                {
                    var card = cards[i];
                    if (i == chosen) AnimatePicked(card, pickedStart, o);
                    else AnimateDiscarded(card, o);
                }
                UpdateSparkles(Time.unscaledDeltaTime);
                yield return null;
            }

            // 고른 카드·제목이 화면 아래로 떨어지고 어두운 막이 걷힌다
            Vector2 dropStart = picked.Root.anchoredPosition;
            Vector2 titleStart = titleGroup.anchoredPosition;
            Color dimStart = dim.color;
            for (float d = 0f; d < dropTime; d += Time.unscaledDeltaTime)
            {
                UpdateScale();
                float p = d / dropTime;
                float fall = p * p * 420f;
                picked.Root.anchoredPosition = new Vector2(dropStart.x, Mathf.Round(dropStart.y - fall));
                titleGroup.anchoredPosition = new Vector2(titleStart.x, Mathf.Round(titleStart.y - fall));
                titleAlpha.alpha = 1f - p;
                picked.Group.alpha = 1f - p * p;
                dim.color = WithAlpha(dimStart, dimStart.a * (1f - p));
                UpdateSparkles(Time.unscaledDeltaTime);
                yield return null;
            }

            foreach (var s in sparkles) Destroy(s.Rect.gameObject);
            sparkles.Clear();
            canvas.gameObject.SetActive(false);
            if (aim != null) aim.enabled = true;
        }

        private void AnimateIntro(Card card, int index, float t, bool ready)
        {
            float local = t - firstCardDelay - cardStagger * index;
            if (local < 0f)
            {
                card.Group.alpha = 0f;
                return;
            }

            float rise = Mathf.Clamp01(local / cardRiseTime);
            float flip = Mathf.Clamp01((local - cardRiseTime) / cardFlipTime);
            bool front = flip >= 0.5f;
            if (front && !card.Flipped)
            {
                card.Flipped = true;
                if (!GameAudio.Play(Sfx.CardFlip)) Play(flipClip, 0.9f);
            }
            card.Front.SetActive(front);
            card.Back.SetActive(!front);
            float flipScale = front ? (flip - 0.5f) * 2f : 1f - flip * 2f;

            float target = ready && index == highlight ? 1f : 0f;
            card.Hover = Mathf.MoveTowards(card.Hover, target, Time.unscaledDeltaTime * 8f);
            float hover = EaseOutCubic(card.Hover);
            float bob = ready ? Mathf.Sin(Time.unscaledTime * 2.2f + index * 1.7f) * 1.5f : 0f;
            float y = Mathf.Lerp(-190f, 0f, EaseOutBack(rise)) + bob + hoverLift * hover;
            card.Root.anchoredPosition = new Vector2(card.Home.x, Mathf.Round(card.Home.y + y));
            float scale = 1f + hoverScale * hover;
            card.Root.localScale = new Vector3(Mathf.Max(0.02f, flipScale) * scale, scale, 1f);
            card.Group.alpha = Mathf.Clamp01(rise * 3f) * (ready && highlight >= 0 && index != highlight ? 0.8f : 1f);

            float pulse = 0.6f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
            card.Glow.color = WithAlpha(card.Accent, hover * pulse);
            card.Border.color = Color.Lerp(Trim, card.Accent, hover);
            // 뒤집히는 순간 살짝 번쩍
            card.Flash.color = WithAlpha(Color.white, front ? Mathf.Max(0f, 1f - flip) * 0.9f : 0f);
        }

        private void AnimatePicked(Card card, Vector2 start, float o)
        {
            float move = EaseOutCubic(Mathf.Clamp01(o / 0.3f));
            card.Root.anchoredPosition = new Vector2(Mathf.Round(Mathf.Lerp(start.x, 0f, move)),
                Mathf.Round(Mathf.Lerp(start.y, CardY + 10f, move)));
            float punch = 1.12f + 0.2f * Mathf.Max(0f, 1f - o / 0.2f);
            card.Root.localScale = new Vector3(punch, punch, 1f);
            card.Group.alpha = 1f;
            card.Flash.color = WithAlpha(Color.white, Mathf.Max(0f, 1f - o / 0.35f));
            card.Glow.color = WithAlpha(card.Accent, 0.65f + 0.3f * Mathf.Sin(o * 18f));
            card.Border.color = card.Accent;
        }

        private static void AnimateDiscarded(Card card, float o)
        {
            float p = Mathf.Clamp01(o / 0.3f);
            card.Root.anchoredPosition = new Vector2(card.Home.x, Mathf.Round(card.Home.y - 90f * p * p));
            float scale = 1f - 0.12f * p;
            card.Root.localScale = new Vector3(scale, scale, 1f);
            card.Group.alpha = 1f - p;
            card.Glow.color = Color.clear;
        }

        /// <summary>이번 프레임에 확정한 카드 번호. 없으면 -1. 마우스를 움직이면 강조가 따라간다.</summary>
        private int ReadChoice()
        {
            for (int i = 0; i < cards.Length; i++)
                if (direct[i].WasPressedThisFrame()) return i;

            Vector2 pointer = point.ReadValue<Vector2>();
            int under = -1;
            for (int i = 0; i < cards.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(cards[i].Root, pointer, null)) under = i;
            if ((pointer - lastPointer).sqrMagnitude > 1f) SetHighlight(under);
            lastPointer = pointer;
            if (click.WasPressedThisFrame() && under >= 0) return under;

            if (left.WasPressedThisFrame()) SetHighlight(highlight < 0 ? 0 : Mathf.Max(0, highlight - 1));
            if (right.WasPressedThisFrame()) SetHighlight(highlight < 0 ? cards.Length - 1 : Mathf.Min(cards.Length - 1, highlight + 1));
            if (confirm.WasPressedThisFrame() && highlight >= 0) return highlight;
            return -1;
        }

        private void SetHighlight(int index)
        {
            if (index == highlight) return;
            highlight = index;
            if (index >= 0 && !GameAudio.Play(Sfx.CardHover)) Play(hoverClip, 0.6f);
        }

        private void BurstSparkles(Card card)
        {
            var host = (RectTransform)canvas.transform;
            for (int i = 0; i < sparkleCount; i++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(90f, 210f);
                var image = Picture(host, "Sparkle", card.Root.anchoredPosition,
                    Vector2.one * (UnityEngine.Random.value < 0.3f ? 3f : 2f), i % 3 == 0 ? Light : card.Accent);
                sparkles.Add(new Sparkle
                {
                    Rect = image.rectTransform,
                    Image = image,
                    Position = card.Root.anchoredPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 20f,
                    Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) + 0.4f) * speed,
                    Life = UnityEngine.Random.Range(0.5f, 0.85f),
                });
            }
        }

        private void UpdateSparkles(float dt)
        {
            for (int i = sparkles.Count - 1; i >= 0; i--)
            {
                var s = sparkles[i];
                s.Age += dt;
                if (s.Age >= s.Life)
                {
                    Destroy(s.Rect.gameObject);
                    sparkles.RemoveAt(i);
                    continue;
                }
                s.Velocity += new Vector2(0f, -320f) * dt;
                s.Velocity *= 1f - 1.5f * dt;
                s.Position += s.Velocity * dt;
                s.Rect.anchoredPosition = new Vector2(Mathf.Round(s.Position.x), Mathf.Round(s.Position.y));
                s.Image.color = WithAlpha(s.Image.color, 1f - s.Age / s.Life);
            }
        }

        // ---------------------------------------------------------------- 입력

        private void SetInput(bool enabled)
        {
            if (enabled && direct == null)
            {
                point = new InputAction("Augment point", InputActionType.Value, "<Pointer>/position");
                click = new InputAction("Augment click", InputActionType.Button, "<Mouse>/leftButton");
                left = new InputAction("Augment left", InputActionType.Button, "<Keyboard>/leftArrow");
                left.AddBinding("<Keyboard>/a");
                right = new InputAction("Augment right", InputActionType.Button, "<Keyboard>/rightArrow");
                right.AddBinding("<Keyboard>/d");
                confirm = new InputAction("Augment confirm", InputActionType.Button, "<Keyboard>/enter");
                confirm.AddBinding("<Keyboard>/numpadEnter");
                confirm.AddBinding("<Keyboard>/space");
                direct = new InputAction[Augments.OfferCount];
                for (int i = 0; i < direct.Length; i++)
                {
                    direct[i] = new InputAction($"Augment {i + 1}", InputActionType.Button, $"<Keyboard>/{i + 1}");
                    direct[i].AddBinding($"<Keyboard>/numpad{i + 1}");
                }
            }
            if (direct == null) return;
            foreach (var action in AllActions())
            {
                if (enabled) action.Enable();
                else action.Disable();
            }
            if (enabled) lastPointer = point.ReadValue<Vector2>();
        }

        private IEnumerable<InputAction> AllActions()
        {
            yield return point;
            yield return click;
            yield return left;
            yield return right;
            yield return confirm;
            foreach (var action in direct) yield return action;
        }

        // ---------------------------------------------------------------- UI 만들기

        private void Build(AugmentCard[] rolled)
        {
            var root = new GameObject("Augment Picker", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500; // HUD(20)·조준(30) 위, SceneFlow 페이드(1000) 아래
            scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            UpdateScale();
            audioSource = root.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.ignoreListenerPause = true;
            CreateAssets();

            var host = (RectTransform)root.transform;
            dim = Picture(host, "Dim", Vector2.zero, Vector2.zero, Color.clear);
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.sizeDelta = Vector2.zero;

            titleGroup = Place(host, "Title", new Vector2(0f, 118f), new Vector2(260f, 34f));
            titleAlpha = titleGroup.gameObject.AddComponent<CanvasGroup>();
            titleAlpha.alpha = 0f;
            Picture(titleGroup, "Left trim", new Vector2(-88f, 8f), new Vector2(40f, 1f), Trim);
            Picture(titleGroup, "Right trim", new Vector2(88f, 8f), new Vector2(40f, 1f), Trim);
            title = Label(titleGroup, "악몽의 선물", Light, 16, new Vector2(0f, 8f), new Vector2(200f, 18f));
            subtitle = Label(titleGroup, $"카드 한 장을 고르세요   클릭 / 1–{Augments.OfferCount}", Trim, 10,
                new Vector2(0f, -9f), new Vector2(240f, 12f));

            cards = new Card[rolled.Length];
            float center = (cards.Length - 1) * 0.5f;
            for (int i = 0; i < cards.Length; i++)
                cards[i] = BuildCard(host, rolled[i], i, new Vector2((i - center) * CardSpacing, CardY));
        }

        private Card BuildCard(RectTransform host, AugmentCard data, int index, Vector2 home)
        {
            Describe(data, out string tag, out string name, out string line1, out string line2,
                out Color accent, out Sprite icon, out Vector2 iconSize);

            var card = new Card { Data = data, Accent = accent, Title = name, Home = home };
            card.Root = Place(host, $"Card {index + 1}", home, CardSize);
            card.Group = card.Root.gameObject.AddComponent<CanvasGroup>();
            card.Group.alpha = 0f;
            card.Glow = Picture(card.Root, "Glow", Vector2.zero, CardSize + new Vector2(10f, 10f), Color.clear);
            Picture(card.Root, "Shadow", new Vector2(3f, -3f), CardSize, new Color(0f, 0f, 0f, 0.5f));
            card.Border = Picture(card.Root, "Border", Vector2.zero, CardSize, Trim);
            Vector2 inner = CardSize - new Vector2(4f, 4f);

            // 앞면
            var front = Place(card.Root, "Front", Vector2.zero, CardSize);
            card.Front = front.gameObject;
            Picture(front, "Face", Vector2.zero, inner, Dark);
            var band = Picture(front, "Header", new Vector2(0f, 64f), new Vector2(inner.x, 16f), accent);
            Label(band.rectTransform, tag, Dark, 10, Vector2.zero, band.rectTransform.sizeDelta, false);
            var plate = Picture(front, "Icon plate", new Vector2(0f, 30f), new Vector2(80f, 42f), Plate);
            Picture(plate.rectTransform, "Icon", Vector2.zero, iconSize, data.Kind == AugmentKind.NewWeapon ? Color.white : accent, icon)
                .preserveAspect = true;
            Label(front, name, Light, 13, new Vector2(0f, 0f), new Vector2(inner.x, 16f));
            Picture(front, "Divider", new Vector2(0f, -12f), new Vector2(80f, 1f), Trim);
            Label(front, line1, Light, 10, new Vector2(0f, -27f), new Vector2(inner.x - 8f, 22f), wrap: true);
            Label(front, line2, accent, 10, new Vector2(0f, -46f), new Vector2(inner.x - 8f, 12f));
            var key = Picture(front, "Key", new Vector2(0f, -64f), new Vector2(18f, 14f), Plate);
            Label(key.rectTransform, (index + 1).ToString(), Trim, 10, Vector2.zero, key.rectTransform.sizeDelta);

            // 뒷면 (솟아오르는 동안 보이고, 뒤집히며 앞면으로 바뀐다)
            var back = Place(card.Root, "Back", Vector2.zero, CardSize);
            card.Back = back.gameObject;
            Picture(back, "Face", Vector2.zero, inner, BackFace);
            Picture(back, "Inner trim", Vector2.zero, inner - new Vector2(10f, 10f), Trim);
            Picture(back, "Inner face", Vector2.zero, inner - new Vector2(12f, 12f), BackFace);
            var diamond = Picture(back, "Diamond", Vector2.zero, new Vector2(46f, 46f), Dark);
            diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Label(back, "?", Trim, 24, Vector2.zero, new Vector2(40f, 40f));
            card.Front.SetActive(false);

            card.Flash = Picture(card.Root, "Flash", Vector2.zero, CardSize, Color.clear);
            return card;
        }

        private void Describe(AugmentCard data, out string tag, out string name, out string line1, out string line2,
            out Color accent, out Sprite icon, out Vector2 iconSize)
        {
            int current = arsenal.CurrentIndex;
            string currentLabel = arsenal.GetSlot(current).Label;
            switch (data.Kind)
            {
                case AugmentKind.RailMode:
                {
                    var rail = room.Player.GetComponent<PlayerController>().Rail;
                    tag = "새 이동기";
                    name = "레일 모드";
                    line1 = $"무적 질주로\n접촉한 적에게 피해";
                    line2 = $"Ctrl 전환 · {rail.Duration:0.#}초";
                    accent = RoomHud.RailAccent;
                    icon = railIcon;
                    iconSize = icon.rect.size * 2f;
                    return;
                }
                case AugmentKind.NewWeapon:
                {
                    var spec = arsenal.GetSlot(data.Slot);
                    tag = $"새 무기 · 슬롯 {data.Slot + 1}";
                    name = WeaponName(spec.Kind);
                    line1 = WeaponBlurb(spec);
                    string pellets = spec.Pellets > 1 ? $"×{spec.Pellets}" : string.Empty;
                    line2 = $"피해 {arsenal.DamageAt(data.Slot)}{pellets} · 탄창 {arsenal.CapacityAt(data.Slot, arsenal.MagazineUpgrades)}";
                    accent = WeaponAccent;
                    icon = arsenal.GetSlotSprite(data.Slot);
                    iconSize = icon != null ? icon.rect.size * 2f : new Vector2(46f, 20f);
                    return;
                }
                case AugmentKind.FasterReload:
                {
                    int percent = Mathf.RoundToInt((1f - arsenal.ReloadScalePerPick) * 100f);
                    int level = arsenal.ReloadUpgrades;
                    tag = "강화";
                    name = "빠른 장전";
                    line1 = $"모든 무기\n재장전 시간 -{percent}%";
                    line2 = $"{currentLabel} {arsenal.ReloadAt(current, level):0.0#}초 → {arsenal.ReloadAt(current, level + 1):0.0#}초";
                    accent = ReloadAccent;
                    icon = reloadIcon;
                    iconSize = icon.rect.size * 2f;
                    return;
                }
                case AugmentKind.BiggerMagazine:
                {
                    int percent = Mathf.RoundToInt(arsenal.MagazineBonusPerPick * 100f);
                    int level = arsenal.MagazineUpgrades;
                    tag = "강화";
                    name = "확장 탄창";
                    line1 = $"모든 무기\n탄창 +{percent}%";
                    line2 = $"{currentLabel} {arsenal.CapacityAt(current, level)} → {arsenal.CapacityAt(current, level + 1)}발";
                    accent = MagazineAccent;
                    icon = magazineIcon;
                    iconSize = icon.rect.size * 2f;
                    return;
                }
            }

            var motor = room.Player.GetComponent<PlayerController>().Motor;
            tag = "강화";
            (name, line1, line2, accent) = data.Kind switch
            {
                AugmentKind.HigherDamage => ("강화 탄환", "모든 무기\n탄환 피해 증가",
                    $"탄환당 피해 +{arsenal.DamageBonusPerPick}", new Color32(255, 133, 100, 255)),
                AugmentKind.FasterFire => ("쾌속 사격", "모든 무기\n발사 간격 감소",
                    $"발사 간격 -{Percent(1f - arsenal.ShotIntervalScalePerPick)}%", new Color32(255, 211, 102, 255)),
                AugmentKind.LongerRange => ("장거리 탄환", "모든 무기\n기본 사거리 증가",
                    $"기본 사거리 +{Percent(arsenal.RangeBonusPerPick)}%", new Color32(183, 161, 255, 255)),
                AugmentKind.FasterMovement => ("가벼운 발걸음", "걷기·달리기·사격·\n장전 중 이동 강화",
                    $"기본 이동 속도 +{Percent(motor.MovementBonusPerPick)}%", new Color32(141, 224, 162, 255)),
                AugmentKind.FasterDashRecovery => ("재빠른 구르기", "대시 쿨타임 감소",
                    $"쿨타임 -{Percent(1f - motor.DashCooldownScalePerPick)}%", new Color32(115, 227, 215, 255)),
                AugmentKind.ExtraHealth => ("튼튼한 솜", "최대 체력 증가",
                    "체력 즉시 완전 회복", new Color32(255, 153, 171, 255)),
                _ => throw new ArgumentOutOfRangeException(nameof(data)),
            };
            icon = upgradeIcons[data.Kind];
            iconSize = icon.rect.size * 3f;
        }

        private static int Percent(float fraction) => Mathf.RoundToInt(fraction * 100f);

        private static string WeaponName(WeaponKind kind) => kind switch
        {
            WeaponKind.AssaultRifle => "돌격소총",
            WeaponKind.MachineGun => "기관총",
            WeaponKind.Shotgun => "샷건",
            _ => "바주카",
        };

        private static string WeaponBlurb(WeaponSpec spec) => spec.Kind switch
        {
            WeaponKind.AssaultRifle => "빠르게 쏘는\n단발 연사",
            WeaponKind.MachineGun => "3발씩 흩뿌리는\n탄막 난사",
            WeaponKind.Shotgun => $"{spec.Pellets}발 산탄\n근거리 강타",
            _ => "폭발 범위 피해\n+ 넉백",
        };

        private void UpdateScale()
        {
            float fit = Mathf.Min(Screen.width / 480f, Screen.height / 270f);
            float scale = fit < 1f ? Mathf.Max(0.01f, fit) : Mathf.Floor(fit);
            if (scaler.scaleFactor != scale) scaler.scaleFactor = scale;
        }

        private void Play(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, soundVolume * volume);
        }

        private Text Label(RectTransform parent, string value, Color color, int size, Vector2 position, Vector2 box,
            bool outline = true, bool wrap = false)
        {
            var rect = Place(parent, "Text", position, box);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = Font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            label.lineSpacing = 1.1f;
            label.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var edge = label.gameObject.AddComponent<Outline>();
                edge.effectDistance = new Vector2(1f, -1f);
                edge.effectColor = Color.black;
            }
            return label;
        }

        private static RectTransform Place(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private Image Picture(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
        {
            var image = Place(parent, name, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : solid;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ---------------------------------------------------------------- 코드로 만드는 그림·소리

        private void CreateAssets()
        {
            if (solid != null) return;
            solid = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
            generated.Add(solid);
            railIcon = PixelSprite(RoomHud.RailIconRows);
            reloadIcon = PixelSprite(new[]
            {
                "....#####....",
                "..##.....##..",
                ".#.........#.",
                ".#........###",
                "#..........#.",
                "#.....#......",
                "......#.....#",
                ".#....###...#",
                "###........#.",
                ".#.........#.",
                "..##.....##..",
                "....#####....",
            });
            magazineIcon = PixelSprite(new[]
            {
                ".#...#...#...",
                "###.###.###..",
                "###.###.###..",
                "...........#.",
                "###.###.####.",
                "###.###.#####",
                "###.###.####.",
                "###.###.###..",
                "###.###.###..",
                "###.###.###..",
            });

            upgradeIcons.Add(AugmentKind.HigherDamage, PixelSprite(
                "...#... ..###.. ####### .#####. ..###.. .##.##. .#...#.".Split(' ')));
            upgradeIcons.Add(AugmentKind.FasterFire, PixelSprite(
                "#..#... .#..#.. ..#..#. ...#..# ..#..#. .#..#.. #..#...".Split(' ')));
            upgradeIcons.Add(AugmentKind.LongerRange, PixelSprite(
                "..###.. .##.##. ##...## #..#..# ##...## .##.##. ..###..".Split(' ')));
            upgradeIcons.Add(AugmentKind.FasterMovement, PixelSprite(
                "..##... ..##... ..###.. ..###.. ...###. .##.### #######".Split(' ')));
            upgradeIcons.Add(AugmentKind.FasterDashRecovery, PixelSprite(
                "...##.. ..##... .##.... .#####. ...##.. ..##... .##....".Split(' ')));
            upgradeIcons.Add(AugmentKind.ExtraHealth, PixelSprite(
                ".##.##. ####### ####### .#####. ..###.. ...#... .......".Split(' ')));

            var noise = new System.Random(7);
            appearClip = Sound("Augment appear", 0.4f, LowNoise(noise, 0.06f, (t, d) => Mathf.Sin(Mathf.PI * t / d) * 0.5f));
            flipClip = Sound("Augment flip", 0.07f, LowNoise(noise, 0.5f, (t, _) => Mathf.Exp(-t * 60f) * 0.7f));
            hoverClip = Sound("Augment hover", 0.05f,
                (t, _) => Mathf.Sin(2f * Mathf.PI * 1320f * t) * Mathf.Exp(-t * 70f) * 0.3f);
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            pickClip = Sound("Augment pick", 0.6f, (t, _) =>
            {
                int note = Mathf.Min(notes.Length - 1, (int)(t / 0.07f));
                float local = t - note * 0.07f;
                float f = notes[note];
                float tone = Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * t);
                return tone * Mathf.Exp(-local * (note == notes.Length - 1 ? 5f : 14f)) * 0.32f;
            });
        }

        private Sprite PixelSprite(string[] rows)
        {
            int width = rows[0].Length;
            int height = rows.Length;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                string row = rows[height - 1 - y];
                bool on = x < row.Length && row[x] == '#';
                pixels[y * width + x] = new Color32(255, 255, 255, on ? (byte)255 : (byte)0);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 32f, 0,
                SpriteMeshType.FullRect);
            generated.Add(texture);
            generated.Add(sprite);
            return sprite;
        }

        /// <summary>한쪽 극 저역 통과 노이즈 × 포락선.</summary>
        private static Func<float, float, float> LowNoise(System.Random noise, float smoothing, Func<float, float, float> envelope)
        {
            float filtered = 0f;
            return (t, d) =>
            {
                float n = (float)noise.NextDouble() * 2f - 1f;
                filtered += (n - filtered) * smoothing;
                return filtered * envelope(t, d) * (smoothing < 0.2f ? 4f : 1f);
            };
        }

        private AudioClip Sound(string label, float duration, Func<float, float, float> wave)
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(duration * rate)];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = Mathf.Clamp(wave((float)i / rate, duration), -0.95f, 0.95f);
            var clip = AudioClip.Create(label, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            generated.Add(clip);
            return clip;
        }

        // ---------------------------------------------------------------- 보조

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        private static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
