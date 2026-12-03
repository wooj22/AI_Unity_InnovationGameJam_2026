using System;
using System.Collections;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using NightmareTeddy.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    [RequireComponent(typeof(RoomController))]
    public sealed class RoomHud : MonoBehaviour
    {
        private const int DashDialSize = 32;
        // 하단 중앙 배치: [무기 슬롯 1~4] | 중앙 | [현재 무기·탄창] [대시 쿨타임]
        private const float CenterGap = 4f;
        private const float MagazineWidth = 88f;
        private static readonly Vector2 SlotSize = new Vector2(40, 15);

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private static readonly Color Dark = new Color32(25, 18, 25, 255);
        private static readonly Color Trim = new Color32(174, 137, 98, 255);
        private static readonly Color Light = new Color32(255, 230, 176, 255);
        private static readonly Color HealthRed = new Color32(193, 41, 58, 255);
        private static readonly Color Locked = new Color32(25, 18, 25, 140);
        private static readonly Color LockedText = new Color32(104, 76, 65, 255);
        internal static readonly Color RailAccent = new Color32(114, 231, 207, 255);
        internal static readonly string[] RailIconRows =
        {
            ".....######.....",
            "....########....",
            "..############..",
            ".##.##.##.##.##.",
            "##.##.##.##.####",
            ".##############.",
            "..############..",
        };

        [SerializeField] private Sprite portrait;
        [SerializeField] private Sprite healthFrame;
        [SerializeField] private Sprite roomPlaque;
        [SerializeField] private Sprite bossFrame;
        [SerializeField] private Sprite bossFill;
        [SerializeField] private Sprite bossNameplate;
        [SerializeField] private Font hudFont;
        [Header("'장전중' 머리 위 알림 (장전 중 사격 입력 시)")]
        [Tooltip("플레이어 스프라이트 윗변에서 띄우는 간격 (UI 픽셀). 떠오르기 시작하는 위치도 이 간격 위라 플레이어를 가리지 않는다.")]
        [SerializeField, Min(0f)] private float reloadPopupGap = 4f;
        [SerializeField, Min(1)] private int reloadPopupFontSize = 6;
        [SerializeField, Min(0.1f)] private float reloadPopupDuration = 0.7f;
        [Tooltip("아래에서 떠오르는 거리 (UI 픽셀)")]
        [SerializeField, Min(0f)] private float reloadPopupRise = 6f;
        [Tooltip("남은 탄이 0일 때 색 (진한 적붉은색).")]
        [SerializeField] private Color reloadPopupEmpty = new Color32(196, 18, 32, 255);
        [Tooltip("탄이 가득할 때 색 (밝은 적붉은색). 탄이 줄수록 위의 진한 색으로 바뀐다.")]
        [SerializeField] private Color reloadPopupFull = new Color32(232, 92, 82, 255);
        [Header("지역 이름 배너 (중앙 → 상단 고정)")]
        [Tooltip("중앙에 크게 떠 있다가 상단으로 옮겨 가기까지의 전체 시간 (초). 첫 웨이브는 이 시간 뒤에 나온다.")]
        [SerializeField, Min(0.5f)] private float bannerDuration = 2.8f;
        [Tooltip("픽셀 배율 (정수 권장)")]
        [SerializeField, Min(1f)] private float bannerScale = 2f;
        [Tooltip("화면 중앙에서의 위치 (UI 픽셀). 위로 올려 플레이어를 가리지 않게 한다.")]
        [SerializeField] private Vector2 bannerOffset = new Vector2(0f, 28f);
        [Tooltip("중앙에서 상단으로 옮겨 가는 시간 (초). bannerDuration의 마지막 구간이다.")]
        [SerializeField, Min(0.05f)] private float bannerDockTime = 0.5f;
        [Tooltip("상단에 남아 있을 때의 픽셀 배율")]
        [SerializeField, Min(0.25f)] private float bannerDockScale = 1f;
        [Tooltip("상단에 남아 있을 때 화면 위 가장자리와의 간격 (UI 픽셀)")]
        [SerializeField, Min(0f)] private float bannerDockMargin = 4f;
        [Tooltip("상단에 남아 있을 때의 불투명도")]
        [SerializeField, Range(0.1f, 1f)] private float bannerDockAlpha = 0.85f;
        [Header("오프닝 독백 (Stage 1)")]
        [Tooltip("독백 동안 카메라 크기 배율. 0.5 = 플레이어에게 2배 확대")]
        [SerializeField, Range(0.2f, 1f)] private float introZoomScale = 0.5f;
        [Tooltip("독백이 끝난 뒤 기존 뷰로 돌아오며 HUD가 나타나는 시간 (초)")]
        [SerializeField, Min(0.05f)] private float introReturnTime = 0.8f;
        [Tooltip("보스방 입장 대화 동안 카메라 크기 배율 (말하는 쪽을 비춘다)")]
        [SerializeField, Range(0.2f, 1f)] private float bossTalkZoom = 0.7f;
        [Tooltip("보스가 말할 때 카메라를 보스 발에서 위로 올리는 높이 (유닛). 큰 보스의 머리가 화면 위로 잘리지 않게")]
        [SerializeField] private float bossTalkBossLift = 0.8f;
        [Tooltip("화자가 바뀔 때 카메라가 옮겨 가는 시간 (초, SmoothDamp)")]
        [SerializeField, Min(0.01f)] private float bossTalkPanTime = 0.25f;
        [Tooltip("배너가 뜬 뒤 조작 튜토리얼을 시작하는 시점 (초). 첫 팝업은 여기서 ControlsTutorial.firstDelay 뒤")]
        [SerializeField, Min(0f)] private float tutorialStartDelay = 2f;
        [Tooltip("Stage 1 조작 튜토리얼이 끝나고 '온다...' 대사가 뜨기까지 (실시간 초)")]
        [SerializeField, Min(0f)] private float waveCueLead = 0.4f;

        private RoomController room;
        private PlayerHealth health;
        private PlayerController player;
        private PlayerArsenal arsenal;
        private Image[] slotPlates;
        private Text[] slotLabels;
        private Image[] slotAmmo;
        private Canvas canvas;
        private CanvasScaler scaler;
        private Sprite solid;
        private Font fallbackFont;
        private Image healthFill;
        private Image dashFill;
        private Image dashIcon;
        private Text dashKey;
        private Text reloadKey;
        private Image railFill;
        private Image railIcon;
        private Text railKey;
        private RectTransform railPlate;
        private Sprite dashPlateSprite;
        private Sprite dashRingSprite;
        private Sprite dashIconSprite;
        private Sprite railIconSprite;
        private CanvasGroup banner;
        private RectTransform magazinePanel;
        private RectTransform dashPlate;
        private Text ammo;
        private Text reloadStatus;
        private RectTransform reloadTrack;
        private Image reloadRemainingFill;
        private int displayedReloadTenths;
        private Text cheatLabel;
        private Image ammoIcon;
        private RectTransform reloadPopup;
        private CanvasGroup reloadPopupGroup;
        private Text reloadPopupText;
        private float reloadPopupStart = float.NegativeInfinity;
        private bool fireBlocked;
        private SpriteRenderer playerSprite;
        private float playerTop = 1f;
        private int lastHealth;
        private float damageFlashUntil;
        private float bannerStart = -1f;
        private float controlsBottom;
        private ControlsTutorial tutorial;
        private CanvasGroup hudGroup;
        private CameraIntroFocus introFocus;

        public BossHealthBar BossBar { get; private set; }
        internal Font MenuFont => hudFont != null ? hudFont : fallbackFont;

        internal IntroMonologue BeginRescueDialogue()
        {
            var dialogue = gameObject.AddComponent<IntroMonologue>();
            dialogue.Setup(MenuFont, portrait, scaler);
            enabled = false;
            return dialogue;
        }

        /// <summary>
        /// 보스 등장 연출(entranceTime)부터 대화가 끝날 때까지 입력을 막는다. 대화가 남아 있으면 등장 순간부터
        /// 카메라를 보스에 고정해 첫 대사까지 플레이어로 돌아가지 않고, 대화 중에는 말하는 쪽(보스·테디)으로
        /// 줄마다 옮겨 간다. 대화 동안 HUD는 숨긴다. BossController는 이 코루틴이 끝날 때까지 Intro 상태로 기다린다.
        /// </summary>
        internal IEnumerator PlayBossTalk(Transform boss, SpriteRenderer bossSprite, float entranceTime)
        {
            if (room.Player == null) yield break;
            var input = room.Player.GetComponent<PlayerInputReader>();
            input.SetEnabled(false);
            if (!IntroMonologue.BossTalkPending)
            {
                yield return new WaitForSeconds(entranceTime);
                if (!room.Player.IsDead) input.SetEnabled(true);
                yield break;
            }

            Transform player = room.Player.transform;
            var focus = new GameObject("Boss talk camera focus").transform;
            bool bossSpeaking = true;
            Vector3 Target() => bossSpeaking ? boss.position + Vector3.up * bossTalkBossLift : player.position;
            focus.position = Target();
            // 이 확대가 BossController의 둘 사이 프레이밍을 덮어 등장부터 보스만 비춘다.
            var camera = CameraIntroFocus.Approach(focus, bossTalkZoom, introReturnTime);
            var follow = StartCoroutine(FollowSpeaker(focus, Target));
            yield return new WaitForSeconds(entranceTime);

            var aim = room.Player.GetComponent<AimGuide>();
            if (aim != null) aim.enabled = false;
            StartCoroutine(FadeHud(0f));
            var dialogue = gameObject.AddComponent<IntroMonologue>();
            dialogue.Setup(MenuFont, portrait, scaler);
            yield return dialogue.PlayBossTalk(input, bossSprite != null ? bossSprite.sprite : null,
                b => bossSpeaking = b);
            StopCoroutine(follow);
            if (camera != null) camera.Release(introReturnTime);
            yield return FadeHud(1f);
            if (aim != null) aim.enabled = true;
            Destroy(focus.gameObject);
            Destroy(dialogue);
            if (!room.Player.IsDead) input.SetEnabled(true);
        }

        private IEnumerator FadeHud(float to)
        {
            float from = hudGroup.alpha;
            for (float t = 0f; t < introReturnTime; t += Time.unscaledDeltaTime)
            {
                hudGroup.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / introReturnTime));
                yield return null;
            }
            hudGroup.alpha = to;
        }

        private IEnumerator FollowSpeaker(Transform focus, System.Func<Vector3> target)
        {
            Vector3 velocity = Vector3.zero;
            while (true)
            {
                focus.position = Vector3.SmoothDamp(focus.position, target(), ref velocity, bossTalkPanTime,
                    Mathf.Infinity, Time.unscaledDeltaTime);
                yield return null;
            }
        }

        private void Awake()
        {
            room = GetComponent<RoomController>();
            Build();
            // 스테이지 클리어 보상 카드. 씬을 고치지 않도록 HUD가 붙인다.
            var picker = GetComponent<AugmentPicker>();
            if (picker == null) picker = gameObject.AddComponent<AugmentPicker>();
            picker.Font = hudFont != null ? hudFont : fallbackFont;

            // 입장 순서: (Stage 1 독백: HUD 숨김 + 플레이어 확대) → 기존 뷰 복귀·HUD 표시 → 중앙 지역 이름 배너
            // → (Stage 1 조작 튜토리얼) → 배너가 사라지고 extraFirstWaveDelay 뒤 첫 웨이브
            if (room.IsBossRoom) return;
            room.EntryHold = bannerDuration;
            if (room.RoomIndex != 1 || !(IntroMonologue.Pending || IntroMonologue.CuePending)) return;
            var monologue = gameObject.AddComponent<IntroMonologue>();
            monologue.Setup(MenuFont, portrait, scaler);
            if (IntroMonologue.Pending)
            {
                hudGroup.alpha = 0f;
                var target = room.Player != null ? room.Player : FindAnyObjectByType<PlayerHealth>();
                introFocus = CameraIntroFocus.Hold(target != null ? target.transform : null, introZoomScale);
                room.EntryInterlude = () => PlayIntro(monologue);
            }
            // 조작 튜토리얼이 모두 끝나면 '온다...' 대사 → Space로 닫으면 바로 첫 웨이브.
            if (IntroMonologue.CuePending) room.PreWaveInterlude = () => PlayWaveCue(monologue);
        }

        private IEnumerator PlayWaveCue(IntroMonologue monologue)
        {
            while (ControlsTutorial.Pending) yield return null;
            // 마지막 팝업을 닫은 Space와 튜토리얼의 입력 복원(다음 프레임)이 지나간 뒤에 연다.
            yield return new WaitForSecondsRealtime(waveCueLead);
            yield return null;
            var input = room.Player.GetComponent<PlayerInputReader>();
            bool wasEnabled = input.Enabled;
            input.SetEnabled(false);
            yield return monologue.PlayWaveCue(input);
            input.SetEnabled(wasEnabled);
        }

        private IEnumerator PlayIntro(IntroMonologue monologue)
        {
            yield return monologue.Play(room.Player.GetComponent<PlayerInputReader>());
            if (introFocus != null) introFocus.Release(introReturnTime);
            for (float t = 0f; t < introReturnTime; t += Time.unscaledDeltaTime)
            {
                hudGroup.alpha = Mathf.SmoothStep(0f, 1f, t / introReturnTime);
                yield return null;
            }
            hudGroup.alpha = 1f;
        }

        private void Start()
        {
            health = room.Player;
            player = health.GetComponent<PlayerController>();
            lastHealth = health.Current;
            SetHealth(health.Current, health.Max);
            arsenal = player.Gun;
            var visual = player.GetComponentInChildren<PlayerVisual>();
            playerSprite = visual != null ? visual.Renderer : null;
            BuildWeaponSlots((RectTransform)canvas.transform);
            UpdateAmmo();

            health.OnChanged += SetHealth;
            health.Damaged += OnPlayerDamaged;
            for (int i = 0; i < arsenal.SlotCount; i++) arsenal.GetSlot(i).Magazine.Changed += UpdateAmmo;
            arsenal.WeaponChanged += UpdateAmmo;

            // Stage 1 조작 튜토리얼: 배너가 뜨고 tutorialStartDelay 뒤 팝업을 하나씩 띄우고 관련 HUD 요소까지 선을 잇는다.
            if (room.RoomIndex == 1 && ControlsTutorial.Pending)
            {
                tutorial = gameObject.AddComponent<ControlsTutorial>();
                tutorial.Setup(hudFont != null ? hudFont : fallbackFont, (RectTransform)canvas.transform, scaler, player,
                    dashPlate, magazinePanel);
            }
            // 레일 모드를 습득한 뒤 들어온 다음 Stage: [Ctrl] 레일 모드 안내 팝업 하나를 레일 다이얼에 잇는다.
            else if (ControlsTutorial.RailPending)
            {
                tutorial = gameObject.AddComponent<ControlsTutorial>();
                tutorial.Setup(hudFont != null ? hudFont : fallbackFont, (RectTransform)canvas.transform, scaler, player,
                    dashPlate, magazinePanel, railPlate, true);
            }
        }

        private IEnumerator BeginTutorialLater()
        {
            yield return new WaitForSecondsRealtime(tutorialStartDelay);
            if (tutorial != null) tutorial.Begin();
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
            if (health != null)
            {
                health.OnChanged -= SetHealth;
                health.Damaged -= OnPlayerDamaged;
            }
            if (arsenal != null)
            {
                for (int i = 0; i < arsenal.SlotCount; i++) arsenal.GetSlot(i).Magazine.Changed -= UpdateAmmo;
                arsenal.WeaponChanged -= UpdateAmmo;
            }
            if (canvas != null) Destroy(canvas.gameObject);
            Destroy(solid);
            DestroyGeneratedSprite(dashPlateSprite);
            DestroyGeneratedSprite(dashRingSprite);
            DestroyGeneratedSprite(dashIconSprite);
            DestroyGeneratedSprite(railIconSprite);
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

        private void LateUpdate()
        {
            float progress = player.Machine.Current == player.States.Dash ? 0f : player.Motor.DashCooldownProgress;
            dashFill.fillAmount = progress;
            dashFill.color = progress >= 1f ? Light : Trim;
            dashIcon.color = dashKey.color = progress >= 1f ? Light : Trim;
            var rail = player.Rail;
            bool showRail = rail.Available || rail.Engaged;
            railPlate.gameObject.SetActive(showRail);
            if (showRail)
            {
                railFill.fillAmount = rail.Engaged ? rail.DriveProgress * rail.Deployment : rail.CooldownProgress;
                Color color = rail.Engaged || rail.CanStart ? RailAccent : Trim;
                railFill.color = railIcon.color = railKey.color = color;
            }
            UpdateReloadStatus();
            UpdateReloadPopup(Time.unscaledTime);
        }

        private void UpdateReloadStatus()
        {
            var magazine = arsenal.Magazine;
            bool show = magazine.IsReloading && !health.IsDead;
            if (reloadStatus.enabled != show)
            {
                reloadStatus.enabled = show;
                reloadTrack.gameObject.SetActive(show);
                reloadKey.color = show ? Trim : Light;
                ammo.rectTransform.anchoredPosition = new Vector2(17f, show ? 5f : 0f);
            }
            if (!show) return;

            reloadRemainingFill.fillAmount = 1f - magazine.ReloadProgress;
            int tenths = Mathf.CeilToInt(magazine.ReloadRemaining * 10f);
            if (tenths == displayedReloadTenths) return;
            displayedReloadTenths = tenths;
            reloadStatus.text = $"장전 중 {tenths / 10}.{tenths % 10}s";
        }

        /// <summary>
        /// 장전 중에 사격을 누르면(또는 누른 채 장전이 시작되면) 머리 위에 '장전중'이 아래에서 떠올랐다가 사라진다.
        /// 남은 탄이 적을수록 빨갛다.
        /// </summary>
        private void UpdateReloadPopup(float time)
        {
            var magazine = arsenal.Magazine;
            bool blocked = player.Input.FireHeld && magazine.IsReloading && !health.IsDead;
            if (blocked && !fireBlocked)
            {
                reloadPopupStart = time;
                GameAudio.Play(Sfx.DryFire);
            }
            fireBlocked = blocked;

            float t = (time - reloadPopupStart) / reloadPopupDuration;
            var camera = Camera.main;
            bool show = t >= 0f && t < 1f && camera != null;
            reloadPopup.gameObject.SetActive(show);
            if (!show) return;

            // 플레이어 그림의 윗변(애니메이션 중 가장 높았던 값) 위에 띄운다.
            if (playerSprite != null)
                playerTop = Mathf.Max(playerTop, playerSprite.bounds.max.y - player.transform.position.y);
            Vector3 screen = camera.WorldToScreenPoint(player.transform.position + Vector3.up * playerTop);
            float rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.25f), 3f); // 처음 25% 빠르게 떠오름
            reloadPopup.anchoredPosition = (Vector2)screen / scaler.scaleFactor
                + Vector2.up * (reloadPopupGap + reloadPopupRise * rise);
            reloadPopupGroup.alpha = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((1f - t) / 0.3f);
            float left = magazine.Capacity > 0 ? (float)magazine.Rounds / magazine.Capacity : 0f;
            reloadPopupText.color = Color.Lerp(reloadPopupEmpty, reloadPopupFull, left);
        }

        private void SetHealth(int current, int max)
        {
            healthFill.fillAmount = max > 0 ? (float)current / max : 0f;
            if (current < lastHealth) FlashHealth();
            lastHealth = current;
        }

        private void OnPlayerDamaged(Vector2 _) => FlashHealth();

        private void FlashHealth() => damageFlashUntil = Time.unscaledTime + 0.2f;

        private void UpdateHealthColor(float time)
        {
            float pulse = lastHealth == 1 ? 0.2f + 0.2f * Mathf.Cos(time * 2f * Mathf.PI / 0.6f) : 0f;
            healthFill.color = Color.Lerp(HealthRed, Light, time < damageFlashUntil ? 0.8f : pulse);
        }

        private void OnEntered()
        {
            if (banner != null)
            {
                bannerStart = Time.unscaledTime;
                GameAudio.Play(Sfx.StageBanner);
            }
            if (tutorial != null) StartCoroutine(BeginTutorialLater());
        }

        private void UpdateAmmo()
        {
            var magazine = arsenal.Magazine;
            ammoIcon.sprite = arsenal.WeaponSprite;
            ammo.text = $"{magazine.Rounds} / {magazine.Capacity}";
            ammo.color = AimGuide.AmmoWarning(magazine);
            cheatLabel.enabled = CheatMode.Enabled;
            if (slotPlates == null) return;
            for (int i = 0; i < slotPlates.Length; i++)
            {
                bool owned = arsenal.CanUse(i);
                bool selected = i == arsenal.CurrentIndex;
                var slot = arsenal.GetSlot(i).Magazine;
                // 아직 없는 무기(증강 카드로 얻음): 어둡게, 이름 대신 잠금 표시.
                slotPlates[i].color = selected ? Trim : owned ? Dark : Locked;
                slotLabels[i].text = owned ? $"{i + 1} {arsenal.GetSlot(i).Label}" : $"{i + 1} --";
                slotLabels[i].color = selected ? Light : owned ? Trim : LockedText;
                slotAmmo[i].fillAmount = owned && slot.Capacity > 0 ? (float)slot.Rounds / slot.Capacity : 0f;
                slotAmmo[i].color = slot.Rounds == 0 ? HealthRed : Light;
            }
        }

        private void UpdateMessages(float time)
        {
            if (banner != null)
            {
                // 중앙에서 살짝 크게 튀어나왔다가 자리 잡고, 마지막 구간에 화면 중앙 상단으로 작아지며 옮겨 가 남는다.
                if (bannerStart < 0f)
                {
                    banner.alpha = 0f;
                    return;
                }
                float shown = time - bannerStart;
                float dockTime = Mathf.Min(bannerDockTime, bannerDuration);
                float dock = Mathf.Clamp01((shown - (bannerDuration - dockTime)) / dockTime);
                dock = dock * dock * (3f - 2f * dock);
                float pop = 1f - Mathf.Clamp01(shown / 0.3f);
                float centerScale = bannerScale * (1f + 0.25f * pop * pop);
                float scale = Mathf.Lerp(centerScale, bannerDockScale, dock);
                var rect = (RectTransform)banner.transform;
                float top = ((RectTransform)rect.parent).rect.height * 0.5f - bannerDockMargin - rect.sizeDelta.y * 0.5f * bannerDockScale;
                rect.anchoredPosition = Vector2.Lerp(bannerOffset, new Vector2(0f, top), dock);
                rect.localScale = Vector3.one * scale;
                banner.alpha = Mathf.Lerp(Mathf.Clamp01(shown / 0.3f), bannerDockAlpha, dock);
            }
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
            hudGroup = root.AddComponent<CanvasGroup>();
            hudGroup.blocksRaycasts = false;
            hudGroup.interactable = false;

            solid = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero, 1);
            if (hudFont == null)
                fallbackFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 12);
            var host = (RectTransform)root.transform;
            BuildPlayer(host);
            if (room.IsBossRoom) BuildBoss(host);
            else BuildBanner(host);
            controlsBottom = room.IsBossRoom ? 42f : 6f;
            BuildMagazine(host);
            BuildDashGauge(host);
            var cheatRect = Place(host, "Cheat mode", TopRight, new Vector2(-6f, -6f), new Vector2(90f, 12f));
            cheatLabel = Label(cheatRect, "CHEAT MODE (P)", new Color32(255, 214, 64, 255), 10, true);
            cheatLabel.alignment = TextAnchor.UpperRight;
            cheatLabel.enabled = CheatMode.Enabled;
            reloadPopup = Place(host, "Reload popup", Vector2.zero, Vector2.zero, new Vector2(30f, 7f));
            reloadPopup.pivot = new Vector2(0.5f, 0f);
            reloadPopupGroup = reloadPopup.gameObject.AddComponent<CanvasGroup>();
            reloadPopupText = Label(reloadPopup, "장전중", reloadPopupFull, reloadPopupFontSize, true);
            reloadPopup.gameObject.SetActive(false);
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
        }

        /// <summary>무기 슬롯 4칸: 하단 중앙의 왼쪽에 가로로, 오른쪽 끝이 중앙에 붙는다. 고른 칸은 밝게, 칸 아래 줄은 남은 탄 비율.</summary>
        private void BuildWeaponSlots(RectTransform host)
        {
            int count = arsenal.SlotCount;
            slotPlates = new Image[count];
            slotLabels = new Text[count];
            slotAmmo = new Image[count];
            var size = SlotSize;
            float step = size.x + 2f;
            float rowWidth = count * size.x + (count - 1) * 2f;
            float firstCenter = -CenterGap - rowWidth + size.x * 0.5f;
            // 탄창 패널(높이 28, 바닥 +2)과 세로 중앙을 맞춘다: 칸 15 + 간격 1 + 탄 줄 2 = 18.
            float barBottom = controlsBottom + 7f;
            for (int i = 0; i < count; i++)
            {
                float x = firstCenter + i * step;
                slotPlates[i] = Picture(host, $"Weapon slot {i + 1}", BottomCenter, new Vector2(x, barBottom + 3f), size, Dark);
                slotLabels[i] = Label(slotPlates[i].rectTransform, $"{i + 1} {arsenal.GetSlot(i).Label}", Trim, 10, true);
                Picture(host, "Slot ammo track", BottomCenter, new Vector2(x, barBottom), new Vector2(size.x, 2), Dark);
                slotAmmo[i] = Fill(Picture(host, "Slot ammo", BottomCenter, new Vector2(x, barBottom),
                    new Vector2(size.x, 2), Light));
            }
        }

        /// <summary>현재 무기 아이콘과 탄창: 하단 중앙의 오른쪽, 왼쪽 끝이 중앙에 붙는다.</summary>
        private void BuildMagazine(RectTransform host)
        {
            var panel = Picture(host, "Magazine", BottomCenter, new Vector2(CenterGap + MagazineWidth * 0.5f, controlsBottom + 2f),
                new Vector2(MagazineWidth, 28f), Dark).rectTransform;
            magazinePanel = panel;
            // 대시·레일 다이얼처럼 아이콘 위, 키 이름 아래.
            var iconPlate = Picture(panel, "Weapon icon background", Center, new Vector2(-25f, 3f),
                new Vector2(30f, 16f), Trim).rectTransform;
            ammoIcon = Picture(iconPlate, "Weapon icon", Center, Vector2.zero, new Vector2(23f, 10f), Color.white);
            ammoIcon.preserveAspect = true;
            var reloadKeyRect = Place(panel, "Reload key", Center, new Vector2(-25f, -9.5f), new Vector2(30f, 8f));
            reloadKey = Label(reloadKeyRect, "재장전 [R]", Light, 6, false);

            ammo = Label(panel, string.Empty, Light, 12, true);
            ammo.rectTransform.sizeDelta = new Vector2(48f, 14f);
            ammo.rectTransform.anchoredPosition = new Vector2(17f, 0f);
            reloadStatus = Label(panel, string.Empty, Light, 8, true);
            reloadStatus.rectTransform.sizeDelta = new Vector2(48f, 10f);
            reloadStatus.rectTransform.anchoredPosition = new Vector2(17f, -5f);
            reloadStatus.enabled = false;
            var trackSize = new Vector2(44f, 2f);
            reloadTrack = Picture(panel, "Reload track", Center, new Vector2(17f, -11f), trackSize, LockedText).rectTransform;
            reloadRemainingFill = Fill(Picture(reloadTrack, "Reload time remaining", Center, Vector2.zero, trackSize, Light));
            reloadTrack.gameObject.SetActive(false);
        }

        /// <summary>대시 쿨타임 다이얼: 탄창 패널 바로 오른쪽.</summary>
        private void BuildDashGauge(RectTransform host)
        {
            float bottom = controlsBottom;
            float x = CenterGap + MagazineWidth + CenterGap + DashDialSize * 0.5f;
            var size = Vector2.one * DashDialSize;
            dashPlateSprite = CreateDashSprite(DashDialSize, DashDialSize, (x, y) => DialRadius(x, y) < 15.8f);
            dashRingSprite = CreateDashSprite(DashDialSize, DashDialSize, (x, y) =>
            {
                float radius = DialRadius(x, y);
                return radius >= 12f && radius < 15f;
            });

            string[] icon =
            {
                "......##...##...",
                ".......##...##..",
                ".####...##...##.",
                ".........##...##",
                "####.....##...##",
                "........##...##.",
                "..###..##...##..",
                "......##...##..."
            };
            int width = icon[0].Length;
            dashIconSprite = CreateDashSprite(width, icon.Length, (x, y) => icon[icon.Length - 1 - y][x] == '#');

            dashPlate = BuildCooldownDial(host, "Dash cooldown", new Vector2(x, bottom), size, out dashFill);
            // 키 이름은 링 안쪽(반지름 12)에 들어가도록 작게: [Space] 5pt ≈ 19px.
            dashIcon = Picture(dashPlate, "Dash icon", Center, new Vector2(0f, 4f), dashIconSprite.rect.size, Light, dashIconSprite);
            var dashKeyRect = Place(dashPlate, "Dash key", Center, new Vector2(0f, -5f), new Vector2(20f, 6f));
            dashKey = Label(dashKeyRect, "[Space]", Light, 5, false);

            railPlate = BuildCooldownDial(host, "Rail mode cooldown",
                new Vector2(x + DashDialSize + CenterGap, bottom), size, out railFill);
            railIconSprite = CreateDashSprite(RailIconRows[0].Length, RailIconRows.Length,
                (px, py) => RailIconRows[RailIconRows.Length - 1 - py][px] == '#');
            railIcon = Picture(railPlate, "Rail icon", Center, new Vector2(0f, 4f), railIconSprite.rect.size, RailAccent, railIconSprite);
            var key = Place(railPlate, "Rail toggle", Center, new Vector2(0f, -5f), new Vector2(20f, 6f));
            railKey = Label(key, "[Ctrl]", RailAccent, 5, false);
            railPlate.gameObject.SetActive(false);
        }

        private RectTransform BuildCooldownDial(RectTransform host, string title, Vector2 position, Vector2 size, out Image fill)
        {
            var dial = Picture(host, title, BottomCenter, position, size, Dark, dashPlateSprite).rectTransform;
            Picture(dial, "Ring track", Center, Vector2.zero, size, LockedText, dashRingSprite);
            fill = Picture(dial, "Ring fill", Center, Vector2.zero, size, Light, dashRingSprite);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            return dial;
        }

        private static float DialRadius(int x, int y)
        {
            var offset = new Vector2(x + 0.5f, y + 0.5f) - Vector2.one * (DashDialSize * 0.5f);
            return offset.magnitude;
        }

        private static Sprite CreateDashSprite(int width, int height, Func<int, int, bool> isOpaque)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = new Color32(255, 255, 255, isOpaque(x, y) ? (byte)255 : (byte)0);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), Center, 32f, 0, SpriteMeshType.FullRect);
        }

        private static void DestroyGeneratedSprite(Sprite sprite)
        {
            if (sprite == null) return;
            Destroy(sprite.texture);
            Destroy(sprite);
        }

        private void BuildBanner(RectTransform host)
        {
            var plaque = Picture(host, "Room name", Center, bannerOffset, new Vector2(82, 18),
                roomPlaque == null ? Light : Color.white, roomPlaque);
            plaque.rectTransform.localScale = Vector3.one * bannerScale;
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
            var rect = Place(parent, "Text", Center, Vector2.zero, parent.sizeDelta);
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
