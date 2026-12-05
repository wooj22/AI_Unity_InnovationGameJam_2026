using System.Collections.Generic;
using NightmareTeddy.Core;
using NightmareTeddy.Player;
using UnityEngine;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    /// <summary>
    /// Stage 1 조작 안내. 게임 시간을 잠깐 멈추고 팝업을 하나씩 짧게 보여 준 뒤 다시 이어 간다 (조작을 요구하지 않는다).
    /// 순서: ① WASD 이동 + Shift 달리기 ② Space 구르기/대시 ③ 좌클릭 사격 ④ R 재장전.
    /// 팝업마다 관련 HUD 요소(대시 다이얼, 탄창 패널)까지 선을 잇는다. HUD 요소가 없는 이동은 플레이어에게 잇는다.
    /// 진행 단계는 씬을 넘어가도 남으며, 사망 후 재시작할 때는 남은 기본 조작 단계를 건너뛴다.
    /// 레일 모드를 습득하면 다음 Stage에 들어간 뒤 [Ctrl] 레일 모드 안내 팝업 하나를 같은 방식으로 띄운다 (그 실행 동안 한 번).
    /// 팝업 상자는 HUD 위 층에 그리고, 위쪽 HUD(초상화·체력바·지역 이름)와 아래쪽 HUD(탄창·다이얼) 사이에만 놓는다.
    /// 첫 이동·달리기 팝업은 Space로만 건너뛰며 입력은 다음 프레임에 돌려준다.
    /// 이후 팝업은 안내 키로 닫을 때 같은 프레임에 입력을 돌려준다 (PlayerController보다 먼저 돈다).
    /// RoomHud가 붙이고 Setup·Begin을 부른다. 모든 연출은 실시간(unscaled)으로 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class ControlsTutorial : MonoBehaviour
    {
        private static readonly Color Dark = new Color32(25, 18, 25, 235);
        private static readonly Color Trim = new Color32(174, 137, 98, 255);
        private static readonly Color Light = new Color32(255, 230, 176, 255);

        private const int StepCount = 4;
        private static int nextStep;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetOnPlay()
        {
            nextStep = 0;
            railShown = false;
        }

        private static bool railShown;

        /// <summary>아직 보여 주지 않은 단계가 있는지.</summary>
        public static bool Pending => nextStep < StepCount;

        internal static void SkipBasicSteps() => nextStep = StepCount;

        /// <summary>레일 모드를 습득했고 아직 레일 모드 안내를 보여 주지 않았는지.</summary>
        public static bool RailPending => GameSession.RailModeUnlocked && !railShown;

        [Tooltip("팝업 하나가 떠 있는 전체 시간 (이 동안 게임 시간이 멈춘다)")]
        [SerializeField, Min(0.5f)] private float showDuration = 2f;
        [Tooltip("팝업이 사라진 뒤 다음 팝업까지 게임이 진행되는 시간. 방에 들어와 첫 팝업까지도 이만큼 기다린다.")]
        [SerializeField, Min(0f)] private float stepGap = 1.5f;
        [Tooltip("Begin 후 첫 팝업까지 게임이 진행되는 시간 (stepGap 대신)")]
        [SerializeField, Min(0f)] private float firstDelay = 0.3f;
        [Tooltip("선이 그려지는 시간")]
        [SerializeField, Min(0.01f)] private float lineDuration = 0.22f;
        [Tooltip("팝업이 튀어나오는 시간")]
        [SerializeField, Min(0.01f)] private float popDuration = 0.28f;
        [Tooltip("사라지는 시간 (showDuration 안에 포함)")]
        [SerializeField, Min(0.01f)] private float fadeDuration = 0.25f;
        [Header("HUD 피하기")]
        [Tooltip("화면 위쪽에서 팝업이 들어가지 않는 높이 (UI 픽셀). 초상화·체력바·상단 지역 이름 배너 아래로 내린다.")]
        [SerializeField, Min(0f)] private float topHudReserve = 42f;
        [Tooltip("하단 HUD(탄창 패널·다이얼) 위쪽과 팝업 사이 최소 간격 (UI 픽셀)")]
        [SerializeField, Min(0f)] private float bottomHudClearance = 6f;

        private enum Phase { Waiting, Show, Done }

        private Font font;
        private Sprite solid;
        private RectTransform layer;
        private CanvasScaler scaler;
        private PlayerController player;
        private RectTransform dashTarget;
        private RectTransform ammoTarget;
        private float playerHeadHeight = 1.2f;

        private CanvasGroup group;
        private RectTransform popupLayer;
        private CanvasGroup popupGroup;
        private bool railOnly;
        private RectTransform railTarget;
        private bool MyPending => railOnly ? RailPending : Pending;
        private RectTransform popup;
        private Vector2 headerSize;
        private RectTransform lineOut;
        private RectTransform lineMain;
        private RectTransform dot;
        private RectTransform pulse;
        private Image pulseImage;

        private Phase phase = Phase.Done;
        private float phaseStart;
        private Vector2 popupOffset;
        private bool paused;
        private float savedTimeScale = 1f;
        private bool savedInput;
        private bool restoreInputNextFrame;
        private bool shownHere;

        public void Setup(Font hudFont, RectTransform canvasRoot, CanvasScaler canvasScaler, PlayerController owner,
            RectTransform dash, RectTransform ammo, RectTransform rail = null, bool railOnlyStep = false)
        {
            railTarget = rail;
            railOnly = railOnlyStep;
            font = hudFont;
            scaler = canvasScaler;
            player = owner;
            dashTarget = dash;
            ammoTarget = ammo;
            var visual = owner.GetComponentInChildren<PlayerVisual>();
            if (visual != null && visual.Renderer != null)
                playerHeadHeight = visual.Renderer.bounds.max.y - owner.transform.position.y;

            solid = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero, 1);
            // 화면 왼쪽 아래를 원점으로 하는 층 (UI 단위 = 화면 픽셀 / 배율)
            layer = Place(canvasRoot, "Controls tutorial", Vector2.zero, Vector2.zero, Vector2.zero);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.sizeDelta = Vector2.zero;
            layer.SetAsFirstSibling(); // HUD 패널 아래로 선이 지나가게
            group = layer.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            // 팝업 상자는 HUD 위에 그린다 (선만 HUD 아래로 지나간다).
            popupLayer = Place(canvasRoot, "Controls tutorial popup", Vector2.zero, Vector2.zero, Vector2.zero);
            popupLayer.anchorMin = Vector2.zero;
            popupLayer.anchorMax = Vector2.one;
            popupLayer.sizeDelta = Vector2.zero;
            popupLayer.SetAsLastSibling();
            popupGroup = popupLayer.gameObject.AddComponent<CanvasGroup>();
            popupGroup.blocksRaycasts = false;
            popupGroup.interactable = false;

            lineOut = Line("Line out");
            lineMain = Line("Line");
            pulse = Block(layer, "Target pulse", new Vector2(3, 3), Light);
            pulseImage = pulse.GetComponent<Image>();
            dot = Block(layer, "Target dot", new Vector2(3, 3), Light);
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            layer.gameObject.SetActive(visible);
            popupLayer.gameObject.SetActive(visible);
        }

        /// <summary>입력이 풀려 있으면 firstDelay 뒤 첫 팝업을 띄운다. 이후 팝업 사이는 stepGap.</summary>
        public void Begin()
        {
            if (layer == null || !MyPending) return;
            SetPhase(Phase.Waiting);
        }

        private void OnDisable() => Resume();

        private void OnDestroy()
        {
            Resume();
            if (solid != null) Destroy(solid);
        }

        private void Update()
        {
            if (layer == null) return;
            if (restoreInputNextFrame)
            {
                // Space로 건너뛴 다음 프레임에 입력을 돌려준다 (같은 Space가 대시로 나가지 않게).
                restoreInputNextFrame = false;
                player.Input.SetEnabled(savedInput);
            }
            float elapsed = Time.unscaledTime - phaseStart;
            switch (phase)
            {
                case Phase.Waiting:
                    // 페이드 인·사망·다른 연출로 입력이 막혔거나 시간이 이미 멈춰 있으면 그동안 기다린다.
                    if (SceneFlow.IsBusy || !player.Input.Enabled || Time.timeScale == 0f) phaseStart = Time.unscaledTime;
                    else if (elapsed >= (shownHere ? stepGap : firstDelay)) ShowStep();
                    break;
                case Phase.Show:
                    bool acted = player.Input.TutorialKeyPressed(railOnly ? -1 : nextStep);
                    bool skipped = !acted && player.Input.SkipPressed;
                    if (acted || skipped || elapsed >= showDuration)
                    {
                        SetVisible(false);
                        if (skipped) ResumeTimeOnly();
                        else Resume();
                        if (railOnly) railShown = true;
                        else nextStep++;
                        SetPhase(MyPending ? Phase.Waiting : Phase.Done);
                    }
                    break;
            }
        }

        private void LateUpdate()
        {
            if (phase == Phase.Show && layer != null) Animate(Time.unscaledTime - phaseStart);
        }

        private void SetPhase(Phase next)
        {
            phase = next;
            phaseStart = Time.unscaledTime;
        }

        private void Pause()
        {
            if (paused) return;
            paused = true;
            savedTimeScale = Time.timeScale;
            savedInput = player.Input.Enabled;
            Time.timeScale = 0f;
            player.Input.SetEnabled(false);
        }

        private void Resume()
        {
            if (restoreInputNextFrame)
            {
                restoreInputNextFrame = false;
                if (player != null) player.Input.SetEnabled(savedInput);
            }
            if (!paused) return;
            paused = false;
            Time.timeScale = savedTimeScale;
            if (player != null) player.Input.SetEnabled(savedInput);
        }

        /// <summary>Space 건너뛰기: 시간은 바로 풀고, 입력은 다음 프레임에 돌려준다.</summary>
        private void ResumeTimeOnly()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = savedTimeScale;
            restoreInputNextFrame = true;
        }

        // ---------- 단계 구성 ----------

        private void ShowStep()
        {
            GameAudio.Play(Sfx.TutorialPop);
            if (popup != null) Destroy(popup.gameObject);
            if (railOnly)
            {
                BuildContent(new object[] { Key("Ctrl"), "레일 모드 전환", null, Key("W"), Key("A"), Key("S"), Key("D"), "주행 · 몸통 박치기" });
                popupOffset = new Vector2(-40f, 72f);
            }
            else switch (nextStep)
            {
                case 0:
                    BuildContent(new object[] { Key("W"), Key("A"), Key("S"), Key("D"), "이동", null, Key("Shift"), "달리기" });
                    popupOffset = new Vector2(-125f, 52f);
                    break;
                case 1:
                    BuildContent(new object[] { Key("Space"), "구르기 / 대시" });
                    popupOffset = new Vector2(10f, 70f);
                    break;
                case 2:
                    BuildContent(new object[] { Key("좌클릭"), "사격 (누르고 있기)" });
                    popupOffset = new Vector2(-95f, 72f);
                    break;
                default:
                    BuildContent(new object[] { Key("R"), "재장전" });
                    popupOffset = new Vector2(-80f, 72f);
                    break;
            }
            shownHere = true;
            SetVisible(true);
            Pause();
            SetPhase(Phase.Show);
            Animate(0f);
        }

        /// <summary>키캡 표시. BuildContent에서 문자열(설명)과 구분한다.</summary>
        private readonly struct KeyCap
        {
            public readonly string Name;
            public KeyCap(string name) => Name = name;
        }

        private static KeyCap Key(string name) => new KeyCap(name);

        /// <summary>parts: KeyCap은 키캡, string은 설명, null은 구분 간격. 왼쪽부터 가로로 놓는다.</summary>
        private void BuildContent(IReadOnlyList<object> parts)
        {
            const float pad = 6f, keyGap = 2f, labelGap = 4f, spacer = 10f, height = 22f;
            popup = Place(popupLayer, "Popup", Vector2.zero, Vector2.zero, Vector2.zero);
            popup.pivot = new Vector2(0.5f, 0.5f);
            var border = Block(popup, "Border", Vector2.zero, Trim);
            border.anchorMin = Vector2.zero;
            border.anchorMax = Vector2.one;
            border.sizeDelta = new Vector2(2f, 2f);
            var panel = Block(popup, "Panel", Vector2.zero, Dark);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.sizeDelta = Vector2.zero;

            float x = pad;
            foreach (var part in parts)
            {
                switch (part)
                {
                    case KeyCap key:
                        var plate = Block(popup, "Key", Vector2.zero, Dark);
                        plate.anchorMin = plate.anchorMax = new Vector2(0f, 0.5f);
                        plate.pivot = new Vector2(0f, 0.5f);
                        var text = Label(plate, key.Name, Light, 10);
                        float w = Mathf.Max(12f, Mathf.Ceil(text.preferredWidth) + 6f);
                        plate.sizeDelta = new Vector2(w, 13f);
                        text.rectTransform.sizeDelta = plate.sizeDelta;
                        var frame = plate.gameObject.AddComponent<Outline>();
                        frame.effectColor = Trim;
                        frame.effectDistance = new Vector2(1f, -1f);
                        plate.anchoredPosition = new Vector2(x, 0f);
                        x += w + keyGap;
                        break;
                    case string caption:
                        x += labelGap - keyGap;
                        var holder = Place(popup, "Caption", new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(10f, 14f));
                        var label = Label(holder, caption, Light, 11);
                        float cw = Mathf.Ceil(label.preferredWidth);
                        holder.sizeDelta = new Vector2(cw, 14f);
                        label.rectTransform.sizeDelta = holder.sizeDelta;
                        x += cw + keyGap;
                        break;
                    default:
                        x += spacer;
                        break;
                }
            }
            popup.sizeDelta = new Vector2(Mathf.Round(x - keyGap + pad), height);

            string title = railOnly ? "새 능력 · 레일 모드" : $"조작 {nextStep + 1}/{StepCount}";
            string hint = !railOnly && nextStep == 0 ? "Space 건너뛰기" : "키를 눌러 해 보기 / Space 건너뛰기";
            var header = Label(popup, $"{title} · {hint}", Trim, 9);
            header.name = "Header";
            header.alignment = TextAnchor.LowerLeft;
            var headerRect = header.rectTransform;
            headerRect.anchorMin = headerRect.anchorMax = new Vector2(0f, 1f);
            headerRect.pivot = Vector2.zero;
            headerRect.anchoredPosition = Vector2.one;
            headerSize = new Vector2(Mathf.Ceil(header.preferredWidth), Mathf.Ceil(header.preferredHeight));
            headerRect.sizeDelta = headerSize;
        }

        // ---------- 연출 ----------

        private Vector2 TargetPoint()
        {
            float scale = scaler.scaleFactor;
            if (railOnly) return TopOf(railTarget, scale);
            switch (nextStep)
            {
                case 0:
                    var camera = Camera.main;
                    if (camera == null) return layer.rect.size * 0.5f;
                    Vector3 screen = camera.WorldToScreenPoint(player.transform.position + Vector3.up * playerHeadHeight);
                    return (Vector2)screen / scale;
                case 1:
                    return TopOf(dashTarget, scale);
                default:
                    return TopOf(ammoTarget, scale);
            }
        }

        private static Vector2 TopOf(RectTransform target, float scale) =>
            target != null ? (Vector2)target.position / scale + new Vector2(0f, target.rect.height * 0.5f) : Vector2.zero;

        private void Animate(float elapsed)
        {
            Vector2 canvasSize = layer.rect.size;
            Vector2 target = TargetPoint();
            float lineT = Mathf.Clamp01(elapsed / lineDuration);
            float popT = Mathf.Clamp01((elapsed - lineDuration) / popDuration);
            float fadeT = Mathf.Clamp01((elapsed - (showDuration - fadeDuration)) / fadeDuration);
            float animatedScale = EaseOutBack(popT) * (1f + 0.12f * fadeT);
            float layoutScale = Mathf.Max(1f, animatedScale);

            const float margin = 8f;
            Vector2 panelHalf = popup.sizeDelta * 0.5f;
            // 왼쪽에 맞춘 머리 문구가 상자보다 길면 오른쪽 경계에 그 너비까지 포함한다.
            float left = panelHalf.x + 1f;
            float right = Mathf.Max(left, headerSize.x - panelHalf.x + 2f);
            float fitScale = Mathf.Clamp01((canvasSize.x - 2f * margin) / ((left + right) * layoutScale));
            layoutScale *= fitScale;
            Vector2 half = panelHalf * layoutScale;

            Vector2 center = target + popupOffset;
            float minX = margin + left * layoutScale;
            float maxX = canvasSize.x - margin - right * layoutScale;
            center.x = minX <= maxX ? Mathf.Clamp(Mathf.Round(center.x), minX, maxX) : (minX + maxX) * 0.5f;
            // 위쪽 HUD(초상화·체력바·지역 이름) 아래, 아래쪽 HUD(탄창·다이얼) 위 사이에만 놓는다.
            float bottomHud = Mathf.Max(TopOf(dashTarget, scaler.scaleFactor).y, TopOf(ammoTarget, scaler.scaleFactor).y);
            if (railTarget != null) bottomHud = Mathf.Max(bottomHud, TopOf(railTarget, scaler.scaleFactor).y);
            float minY = Mathf.Max(margin + 10f, bottomHud + bottomHudClearance) + half.y + layoutScale;
            float maxY = canvasSize.y - topHudReserve - half.y - (headerSize.y + 2f) * layoutScale;
            center.y = minY <= maxY ? Mathf.Clamp(Mathf.Round(center.y), minY, maxY) : (minY + maxY) * 0.5f;

            // 팝업 가장자리에서 짧게 뻗은 뒤 대상까지 곧게: 대상이 위아래로 더 멀면 아랫변/윗변, 아니면 옆변에서 나간다.
            Vector2 delta = target - center;
            Vector2 start, elbow;
            if (Mathf.Abs(delta.y) - half.y > Mathf.Abs(delta.x) - half.x)
            {
                float side = Mathf.Sign(delta.y);
                float edgeInset = 6f * layoutScale;
                start = center + new Vector2(Mathf.Clamp(delta.x, -half.x + edgeInset, half.x - edgeInset), side * (half.y + layoutScale));
                elbow = start + new Vector2(0f, side * 8f);
            }
            else
            {
                float side = Mathf.Sign(delta.x);
                start = center + new Vector2(side * (half.x + layoutScale), 0f);
                elbow = start + new Vector2(side * 8f, 0f);
            }

            // 선은 대상 쪽에서 팝업 쪽으로 그려진다.
            float mainLength = Vector2.Distance(target, elbow);
            float outLength = Vector2.Distance(elbow, start);
            float drawn = (mainLength + outLength) * EaseOut(lineT);
            SetLine(lineMain, target, elbow, Mathf.Min(drawn, mainLength));
            SetLine(lineOut, elbow, start, Mathf.Max(0f, drawn - mainLength));

            dot.anchoredPosition = target;
            float cycle = Mathf.Repeat(Time.unscaledTime, 0.9f) / 0.9f;
            pulse.anchoredPosition = target;
            pulse.localScale = Vector3.one * (1f + 2.5f * cycle);
            pulseImage.color = new Color(Light.r, Light.g, Light.b, 0.7f * (1f - cycle));

            popup.anchoredPosition = center;
            popup.localScale = Vector3.one * (animatedScale * fitScale);
            popup.gameObject.SetActive(popT > 0f);
            group.alpha = popupGroup.alpha = 1f - fadeT;
        }

        private static void SetLine(RectTransform line, Vector2 from, Vector2 to, float length)
        {
            Vector2 dir = to - from;
            line.gameObject.SetActive(length > 0.01f);
            line.anchoredPosition = from;
            line.sizeDelta = new Vector2(length, 1f);
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        private static float EaseOut(float t) => 1f - Mathf.Pow(1f - t, 3f);

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return t <= 0f ? 0f : 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        // ---------- UI 생성 ----------

        private RectTransform Line(string name)
        {
            var rect = Block(layer, name, new Vector2(0f, 1f), Light);
            rect.pivot = new Vector2(0f, 0.5f);
            return rect;
        }

        private RectTransform Block(RectTransform parent, string name, Vector2 size, Color color)
        {
            var rect = Place(parent, name, Vector2.zero, Vector2.zero, size);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = solid;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private Text Label(RectTransform parent, string value, Color color, int size)
        {
            var rect = Place(parent, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, parent.sizeDelta);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var edge = label.gameObject.AddComponent<Outline>();
            edge.effectDistance = new Vector2(1f, -1f);
            edge.effectColor = Color.black;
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
    }
}
