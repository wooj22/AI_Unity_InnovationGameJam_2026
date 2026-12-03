using System;
using System.Collections;
using NightmareTeddy.Core;
using NightmareTeddy.Player;
using UnityEngine;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    /// <summary>
    /// Stage 1 입장 직후 곰인형의 독백 (NPC 대화가 아님). HUD 아래쪽 대화창에 한 줄씩 타이핑하고 Space로 넘긴다.
    /// 타이핑 중 Space는 그 줄을 바로 다 보여 주고, 다 나온 줄에서 Space는 다음 줄로 간다.
    /// 끝까지 보면 그 실행 동안 다시 나오지 않는다 (사망 후 재시작에도 다시 나오지 않음).
    /// RoomHud가 붙이고, RoomController.EntryInterlude로 Play를 돌린다. 연출은 실시간(unscaled)으로 돈다.
    /// </summary>
    public sealed class IntroMonologue : MonoBehaviour
    {
        private static readonly Color Dark = new Color32(25, 18, 25, 235);
        private static readonly Color Trim = new Color32(174, 137, 98, 255);
        private static readonly Color Light = new Color32(255, 230, 176, 255);
        private const float DialogueBottomMargin = 14f;
        private const float WaveCueBottomMargin = 48f;

        private static bool done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            done = false;
            cueDone = false;
            bossTalkDone = false;
        }

        private static bool cueDone;

        /// <summary>아직 독백을 보여 주지 않았는지.</summary>
        public static bool Pending => !done;

        /// <summary>아직 첫 웨이브 직전 대사('온다...')를 보여 주지 않았는지.</summary>
        public static bool CuePending => !cueDone;

        internal static void SkipOpening() => done = cueDone = true;

        private static bool bossTalkDone;

        /// <summary>아직 보스방 입장 대화를 보여 주지 않았는지 (그 실행 동안 한 번만).</summary>
        public static bool BossTalkPending => !bossTalkDone;

        [Serializable]
        public struct TalkLine
        {
            [Tooltip("켜면 보스(악몽의 장난감 왕)가 말한다. 끄면 테디")]
            public bool boss;
            [TextArea] public string text;
        }

        [SerializeField] private string speaker = "테디";
        [Header("보스방 입장 대화")]
        [SerializeField] private string bossSpeaker = "악몽의 장난감 왕";
        [SerializeField] private TalkLine[] bossTalk =
        {
            new TalkLine { boss = true, text = "……누가 내 악몽에 솜뭉치를 들여보냈지?" },
            new TalkLine { text = "주인님을 돌려줘." },
            new TalkLine { boss = true, text = "돌려 달라고? 그 아이는 이제 영원히 내 장난감이란다." },
            new TalkLine { text = "아니. 그 아이는 내 주인님이야." },
            new TalkLine { boss = true, text = "하찮은 곰인형 따위가! 솜 한 올 남김없이 찢어 주마!" },
            new TalkLine { text = "……해 봐." },
        };
        [SerializeField, TextArea] private string[] lines =
        {
            "……주인님의 울음소리가 들렸어.",
            "악몽의 왕이 그 아이를 장난감 성 깊은 곳으로 끌고 가 버렸어.",
            "나는 솜으로 채운 곰인형일 뿐이지만…",
            "오늘 밤만큼은, 내가 주인님을 지킬 차례야.",
            "기다려. 악몽 끝까지 가서라도 꼭 데리고 나올게.",
        };
        [Tooltip("Stage 1 조작 튜토리얼이 끝난 뒤, 첫 웨이브 직전에 나오는 대사")]
        [SerializeField, TextArea] private string[] waveCueLines = { "온다..." };
        [Tooltip("글자 하나가 찍히는 간격 (초)")]
        [SerializeField, Min(0.005f)] private float charInterval = 0.045f;
        [Tooltip("쉼표·마침표·말줄임표 뒤에 더 쉬는 시간 (초)")]
        [SerializeField, Min(0f)] private float punctuationPause = 0.18f;
        [Tooltip("대화창이 열리고 닫히는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float openTime = 0.25f;
        [Tooltip("화면을 어둡게 하는 정도")]
        [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.45f;

        private Font font;
        private Sprite portrait;
        private Sprite solid;
        private Canvas ownCanvas;
        private CanvasScaler ownScaler;
        private CanvasScaler sourceScaler;
        private RectTransform layer;
        private CanvasGroup group;
        private Image dim;
        private RectTransform box;
        private Text body;
        private Text nameLabel;
        private Image face;
        private RectTransform nextMark;
        private RectTransform rescuePrompt;

        /// <summary>
        /// 대화창은 HUD 캔버스와 따로 둔 자기 캔버스에 그린다 (HUD를 숨겨도 대화창은 보이게).
        /// hudScaler의 정수 배율을 매 프레임 따라간다.
        /// </summary>
        public void Setup(Font hudFont, Sprite portraitSprite, CanvasScaler hudScaler)
        {
            font = hudFont;
            portrait = portraitSprite;
            sourceScaler = hudScaler;
            solid = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero, 1);

            var root = new GameObject("Intro Monologue", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            ownCanvas = root.GetComponent<Canvas>();
            ownCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ownCanvas.sortingOrder = 40; // HUD(20)·조준(30) 위, 증강 카드(500)·페이드(1000) 아래
            ownScaler = root.GetComponent<CanvasScaler>();
            ownScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            ownScaler.scaleFactor = hudScaler != null ? hudScaler.scaleFactor : 1f;
            Build((RectTransform)root.transform);
        }

        private void LateUpdate()
        {
            if (ownScaler != null && sourceScaler != null && ownScaler.scaleFactor != sourceScaler.scaleFactor)
                ownScaler.scaleFactor = sourceScaler.scaleFactor;
        }

        private void OnDestroy()
        {
            if (ownCanvas != null) Destroy(ownCanvas.gameObject);
            if (solid != null) Destroy(solid);
        }

        /// <summary>독백 전체를 재생한다. 입력은 호출한 쪽(RoomController)이 막아 둔 상태여야 한다.</summary>
        public IEnumerator Play(PlayerInputReader input)
        {
            if (layer == null || done) yield break;
            yield return PlayLines(input, lines);
            done = true;
        }

        /// <summary>첫 웨이브 직전 대사('온다...')를 재생한다. 입력은 호출한 쪽이 막아 둔 상태여야 한다.</summary>
        public IEnumerator PlayWaveCue(PlayerInputReader input)
        {
            if (layer == null || cueDone) yield break;
            yield return PlayLines(input, waveCueLines, bottomMargin: WaveCueBottomMargin);
            cueDone = true;
        }

        /// <summary>보스방 입장 대화. 줄마다 화자 이름과 초상화(보스는 bossPortrait)를 바꾼다. 입력은 호출한 쪽이 막아 둔다.</summary>
        public IEnumerator PlayBossTalk(PlayerInputReader input, Sprite bossPortrait, Action<bool> onSpeaker)
        {
            if (layer == null || bossTalkDone) yield break;
            yield return PlayLines(input, Array.ConvertAll(bossTalk, l => l.text), i =>
            {
                bool boss = bossTalk[i].boss;
                onSpeaker?.Invoke(boss);
                nameLabel.text = boss ? bossSpeaker : speaker;
                face.sprite = boss && bossPortrait != null ? bossPortrait : portrait;
                face.enabled = face.sprite != null;
            });
            bossTalkDone = true;
        }

        internal IEnumerator PlayTimed(string line, float hold, string speakerName = null, bool keepVisible = false, Sprite speakerFace = null)
        {
            nameLabel.text = speakerName ?? speaker;
            face.sprite = speakerFace != null ? speakerFace : portrait;
            face.enabled = face.sprite != null;
            body.text = string.Empty;
            nextMark.gameObject.SetActive(false);
            layer.gameObject.SetActive(true);
            yield return Fade(0f, 1f);
            yield return TypeLine(line, null);
            yield return new WaitForSecondsRealtime(hold);
            if (keepVisible) yield break;
            yield return Fade(1f, 0f);
            layer.gameObject.SetActive(false);
        }

        internal void ShowRescuePrompt(Camera camera, Vector3 worldPosition, bool visible)
        {
            if (visible && rescuePrompt == null)
            {
                rescuePrompt = Place(ownCanvas.transform, "Rescue interaction", Vector2.one * 0.5f,
                    Vector2.zero, new Vector2(108f, 23f));
                Block(rescuePrompt, "Border", rescuePrompt.sizeDelta, Trim);
                Block(rescuePrompt, "Panel", rescuePrompt.sizeDelta - Vector2.one * 2f, Dark);
                Label(rescuePrompt, "[Space] 새장 열기", Light, 11).alignment = TextAnchor.MiddleCenter;
            }
            if (rescuePrompt == null) return;
            rescuePrompt.gameObject.SetActive(visible && camera != null);
            if (!rescuePrompt.gameObject.activeSelf) return;
            var canvasRect = (RectTransform)ownCanvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,
                camera.WorldToScreenPoint(worldPosition), null, out Vector2 point);
            rescuePrompt.anchoredPosition = point;
        }

        private IEnumerator PlayLines(PlayerInputReader input, string[] lines, Action<int> beforeLine = null,
            float bottomMargin = DialogueBottomMargin)
        {
            body.text = string.Empty;
            if (lines.Length > 0) beforeLine?.Invoke(0);
            layer.gameObject.SetActive(true);
            yield return Fade(0f, 1f, bottomMargin);

            for (int index = 0; index < lines.Length; index++)
            {
                string line = lines[index];
                beforeLine?.Invoke(index);
                body.text = string.Empty;
                nextMark.gameObject.SetActive(false);
                yield return null; // 이전 줄을 넘긴 Space가 이번 줄을 건너뛰지 않게

                yield return TypeLine(line, input);

                // 다 나온 줄: 깜빡이는 표시를 띄우고 Space를 기다린다.
                nextMark.gameObject.SetActive(true);
                float shown = Time.unscaledTime;
                while (Paused || !input.SkipPressed)
                {
                    float blink = Mathf.Repeat(Time.unscaledTime - shown, 0.8f);
                    nextMark.anchoredPosition = new Vector2(-8f, 5f + (blink < 0.4f ? 0f : -1f));
                    yield return null;
                }
                GameAudio.Play(Sfx.DialogueNext);
            }

            nextMark.gameObject.SetActive(false);
            yield return Fade(1f, 0f, bottomMargin);
            layer.gameObject.SetActive(false);
            yield return null; // 마지막 Space가 입력이 풀린 프레임에 대시로 나가지 않게
        }

        private IEnumerator TypeLine(string line, PlayerInputReader input)
        {
            float wait = 0f;
            for (int i = 1; i <= line.Length; i++)
            {
                body.text = line.Substring(0, i);
                char c = line[i - 1];
                // 글자마다 타이핑음 (공백·문장 부호는 소리 없이 쉰다).
                if (!char.IsWhiteSpace(c) && !char.IsPunctuation(c) && c != '…') GameAudio.Play(Sfx.DialogueBlip);
                wait += charInterval + (c == ',' || c == '.' || c == '…' || c == '?' || c == '!' ? punctuationPause : 0f);
                while (wait > 0f)
                {
                    yield return null;
                    if (Paused) continue;
                    if (input != null && input.SkipPressed)
                    {
                        body.text = line;
                        yield return null;
                        yield break;
                    }
                    wait -= Time.unscaledDeltaTime;
                }
            }
        }

        /// <summary>일시 정지(Esc) 중에는 독백을 넘기지 않는다.</summary>
        private static bool Paused => Time.timeScale == 0f;

        private IEnumerator Fade(float from, float to, float bottomMargin = DialogueBottomMargin)
        {
            for (float t = 0f; t < openTime; t += Time.unscaledDeltaTime)
            {
                Apply(Mathf.Lerp(from, to, t / openTime), bottomMargin);
                yield return null;
            }
            Apply(to, bottomMargin);
        }

        private void Apply(float t, float bottomMargin)
        {
            group.alpha = t;
            dim.color = new Color(0f, 0f, 0f, dimAlpha * t);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            box.anchoredPosition = new Vector2(0f, bottomMargin - 10f * (1f - eased));
        }

        // ---------- UI 생성 ----------

        private void Build(RectTransform canvasRoot)
        {
            layer = Place(canvasRoot, "Intro monologue", Vector2.zero, Vector2.zero, Vector2.zero);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.sizeDelta = Vector2.zero;
            group = layer.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            dim = Block(layer, "Dim", Vector2.zero, Color.clear);
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.sizeDelta = Vector2.zero;

            // 하단 중앙 대화창: 테두리 + 어두운 판 + 초상화 + 이름표 + 본문 + 넘김 표시
            var size = new Vector2(300f, 56f);
            box = Place(layer, "Dialogue box", new Vector2(0.5f, 0f), new Vector2(0f, DialogueBottomMargin), size);
            var border = Block(box, "Border", Vector2.zero, Trim).rectTransform;
            border.anchorMin = Vector2.zero;
            border.anchorMax = Vector2.one;
            border.sizeDelta = new Vector2(2f, 2f);
            var panel = Block(box, "Panel", Vector2.zero, Dark).rectTransform;
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.sizeDelta = Vector2.zero;

            var frame = Place(box, "Portrait frame", new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(44f, 44f));
            Block(frame, "Portrait back", new Vector2(44f, 44f), Trim).rectTransform.anchoredPosition = Vector2.zero;
            var back = Block(frame, "Portrait inner", new Vector2(42f, 42f), new Color32(52, 36, 44, 255));
            back.rectTransform.anchoredPosition = Vector2.zero;
            face = Block(frame, "Portrait", new Vector2(40f, 40f), Color.white);
            face.sprite = portrait;
            face.preserveAspect = true;
            face.enabled = portrait != null;

            var nameRect = Place(box, "Speaker", new Vector2(0f, 1f), new Vector2(56f, -5f), new Vector2(60f, 11f));
            nameLabel = Label(nameRect, speaker, Trim, 10);
            nameLabel.alignment = TextAnchor.UpperLeft;

            var bodyRect = Place(box, "Body", new Vector2(0f, 1f), new Vector2(56f, -18f), new Vector2(size.x - 70f, 34f));
            body = Label(bodyRect, string.Empty, Light, 11);
            body.alignment = TextAnchor.UpperLeft;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.1f;

            nextMark = Place(box, "Next", new Vector2(1f, 0f), new Vector2(-8f, 5f), new Vector2(40f, 9f));
            var hint = Label(nextMark, "[Space]", Trim, 9);
            hint.alignment = TextAnchor.LowerRight;
            nextMark.gameObject.SetActive(false);

            layer.gameObject.SetActive(false);
        }

        private Image Block(RectTransform parent, string name, Vector2 size, Color color)
        {
            var rect = Place(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = solid;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text Label(RectTransform parent, string value, Color color, int size)
        {
            var rect = Place(parent, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, parent.sizeDelta);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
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
