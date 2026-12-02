using System.Collections;
using NightmareTeddy.Effects;
using NightmareTeddy.Player;
using NightmareTeddy.UI;
using Unity.Cinemachine;
using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 한 씬(Castle)에 북동쪽으로 이어 둔 Stage들을 차례로 진행한다.
    /// 각 Stage 루트는 그림·벽(Room_Diamond)·문을 담고, 그 아래 RoomController 오브젝트는 꺼진 채 저장된다.
    /// 현재 Stage만 켜고, 카메라는 그 Stage 배경 범위 안에 가둔다. 증강 카드 뒤(RoomController.StageExit)
    /// 문 자리 벽에 틈을 열고, 플레이어가 벽 선을 넘으면 다음 Stage를 켜서 카메라·그림을 옮기고
    /// 몇 걸음 자동으로 걸어 들어간 뒤 틈을 닫고 다음 Stage의 RoomController를 켠다.
    /// </summary>
    public class StageSequence : MonoBehaviour
    {
        private class StagePart
        {
            public GameObject Root;
            public RoomController Room;
            public EdgeCollider2D Walls;
            public Vector2[] WallPoints;
            public Transform ExitHint;
            public Rect Bounds;
            public SpriteRenderer Background;
            public CastleGate Gate;
            public WallOverlay Overlay;
            public Vector2 GateCenter;
            public int ExitSegment;
            public SpriteRenderer[] Renderers;
            public float[] BaseAlpha;
        }

        [Tooltip("Stage 루트. 순서대로 Stage 1, 2, 3, Boss")]
        [SerializeField] private GameObject[] stages;
        [SerializeField] private StageCameraBounds cameraBounds;
        [SerializeField] private PlayerHealth player;
        [Header("Gate")]
        [Tooltip("대문 폭 (문틀 포함) / 북동쪽 벽 길이")]
        [SerializeField, Range(0.1f, 0.6f)] private float gateWallFraction = 0.25f;
        [SerializeField, Min(1f)] private float gateHeight = 3.2f;
        [Tooltip("문틀 기둥 두께 (벽을 따라). 벽 틈은 대문 폭에서 이 값을 뺀 열린 폭이다")]
        [SerializeField, Min(0.05f)] private float gateFrame = 0.3f;
        [SerializeField, Min(0.1f)] private float gateOpenTime = 0.7f;
        [Tooltip("대문이 배경(Floor 0) 위에 그려질 순서. 문 안쪽 +0, 문짝 +1, 문틀 +2, 잘라 낸 벽 +3")]
        [SerializeField] private int gateSortingOrder = 1;
        [Tooltip("대문까지 자동으로 걸어가다 이 시간(실시간)이 지나면 문 안으로 옮긴다")]
        [SerializeField, Min(1f)] private float autoWalkTimeout = 5f;

        [Header("Transition")]
        [Tooltip("벽 선을 넘은 뒤 자동으로 걸어 들어가는 깊이")]
        [SerializeField, Min(0.5f)] private float entryDepth = 1.4f;
        [Tooltip("카메라 범위 이동과 Stage 그림 교체 시간 (실시간)")]
        [SerializeField, Min(0f)] private float transitionTime = 0.6f;
        [SerializeField, Min(0.5f)] private float walkTimeout = 2f;
        [Tooltip("테스트용 시작 Stage (1부터). 플레이에서는 1")]
        [SerializeField, Min(1)] private int startStage = 1;

        private static readonly Vector2 InwardInput = new Vector2(1f, 1f); // 북동쪽 (아이소 대각선)

        private StagePart[] parts;
        private PlayerInputReader input;
        private CombatEffects effects;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerHealth>();
            input = player.GetComponent<PlayerInputReader>();
            effects = player.GetComponent<CombatEffects>();

            parts = new StagePart[stages.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                parts[i] = Collect(stages[i]);
                if (i < stages.Length - 1) BuildGate(parts[i]);
            }

            int start = Mathf.Clamp(startStage, 1, parts.Length) - 1;
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].Room.gameObject.SetActive(false);
                parts[i].Root.SetActive(i == start);
                int index = i;
                if (i < parts.Length - 1) parts[i].Room.StageExit = () => StartCoroutine(Advance(index));
            }
        }

        /// <summary>플레이어 입력 등 다른 오브젝트의 Awake·OnEnable이 끝난 뒤 첫 Stage를 시작한다.</summary>
        private void Start()
        {
            int start = Mathf.Clamp(startStage, 1, parts.Length) - 1;
            if (start > 0) PlaceAtEntry(start);
            cameraBounds.SetBounds(parts[start].Bounds, 0f);
            parts[start].Room.gameObject.SetActive(true);
        }

        private static StagePart Collect(GameObject root)
        {
            var part = new StagePart
            {
                Root = root,
                Room = root.GetComponentInChildren<RoomController>(true),
            };
            var wallObject = root.transform.Find("Room_Diamond");
            part.Walls = wallObject != null ? wallObject.GetComponent<EdgeCollider2D>() : root.GetComponentInChildren<EdgeCollider2D>(true);
            part.WallPoints = part.Walls.points;
            var door = root.GetComponentInChildren<ExitDoor>(true);
            if (door != null)
            {
                var doorSprite = door.transform.Find("Door");
                part.ExitHint = doorSprite != null ? doorSprite : door.transform;
            }

            var background = root.transform.Find("Room Background");
            var backgroundRenderer = background != null ? background.GetComponent<SpriteRenderer>() : null;
            part.Background = backgroundRenderer;
            part.Bounds = backgroundRenderer != null ? WorldRect(backgroundRenderer) : new Rect(root.transform.position, Vector2.zero);

            part.Renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            part.BaseAlpha = new float[part.Renderers.Length];
            for (int i = 0; i < part.Renderers.Length; i++) part.BaseAlpha[i] = part.Renderers[i].color.a;
            return part;
        }

        /// <summary>북동쪽 벽(문 자리)에 대문과, 문짝을 가릴 잘라 낸 벽을 만든다. 예전 문 그림은 숨긴다.</summary>
        private void BuildGate(StagePart part)
        {
            if (part.ExitHint == null || part.Background == null) return;
            part.GateCenter = NearestOnWalls(part, part.ExitHint.position, out part.ExitSegment);

            Vector2[] world = WorldWalls(part);
            Vector2 a = world[part.ExitSegment], b = world[part.ExitSegment + 1];
            float halfWidth = Vector2.Distance(a, b) * gateWallFraction * 0.5f;

            var gateObject = new GameObject("Castle Gate");
            gateObject.transform.SetParent(part.Root.transform, false);
            gateObject.transform.position = Vector3.zero;
            part.Gate = gateObject.AddComponent<CastleGate>();
            part.Gate.Build(part.GateCenter, b - a, OutwardNormal(part, part.ExitSegment), halfWidth, gateHeight, gateFrame,
                part.Background.sharedMaterial, part.Background.sortingLayerID, gateSortingOrder);
            part.Overlay = WallOverlay.Create(part.Background, world, part.Gate, gateSortingOrder + 3);

            var oldDoor = part.ExitHint.GetComponent<SpriteRenderer>();
            if (oldDoor != null) oldDoor.enabled = false;
        }

        private static Vector2[] WorldWalls(StagePart part)
        {
            Transform t = part.Walls.transform;
            var world = new Vector2[part.WallPoints.Length];
            for (int i = 0; i < world.Length; i++) world[i] = t.TransformPoint(part.WallPoints[i] + part.Walls.offset);
            return world;
        }

        /// <summary>꺼진 오브젝트에서도 쓸 수 있게 스프라이트 자체 범위로 계산한다.</summary>
        private static Rect WorldRect(SpriteRenderer renderer)
        {
            Bounds local = renderer.sprite.bounds;
            Vector3 min = renderer.transform.TransformPoint(local.min);
            Vector3 max = renderer.transform.TransformPoint(local.max);
            return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        private void PlaceAtEntry(int index)
        {
            Vector2 entry = NearestOnWalls(parts[index], parts[index - 1].ExitHint.position, out int segment);
            Vector2 inward = -OutwardNormal(parts[index], segment);
            Vector3 from = player.transform.position;
            Vector3 to = entry + inward * entryDepth;
            player.transform.position = to;
            var vcam = cameraBounds.GetComponent<CinemachineCamera>();
            if (vcam != null) vcam.OnTargetObjectWarped(player.transform, to - from);
        }

        private IEnumerator Advance(int index)
        {
            StagePart from = parts[index];
            StagePart to = parts[index + 1];

            int exitSegment;
            Vector2 gap;
            if (from.Gate != null)
            {
                exitSegment = from.ExitSegment;
                gap = from.GateCenter;
            }
            else gap = NearestOnWalls(from, from.ExitHint.position, out exitSegment);
            Vector2 outward = OutwardNormal(from, exitSegment);
            Vector2[] world = WorldWalls(from);
            Vector2 along = (world[exitSegment + 1] - world[exitSegment]).normalized;
            // 벽에 수직으로 걷는 화면 방향 (바닥에서 수직 → 화면에서는 (2,1) 쪽)
            Vector2 alongGround = Direction8.ToGround(along);
            Vector2 walk = Direction8.ToScreen(new Vector2(-alongGround.y, alongGround.x)).normalized;
            if (Vector2.Dot(walk, outward) < 0f) walk = -walk;
            float halfOpen = from.Gate != null ? from.Gate.OpeningHalfWidth : 1.5f;

            // 카드 UI가 사라진 뒤 대문이 양옆으로 열린다
            if (from.Gate != null) yield return from.Gate.Open(gateOpenTime);
            OpenGap(from, exitSegment, gap, halfOpen);

            // 대문 앞으로 줄을 맞춘 뒤 문 밖으로 자동으로 걸어 나간다
            input.SetEnabled(true);
            input.Scripted = true;
            float walkStarted = Time.unscaledTime;
            while (Vector2.Dot((Vector2)player.transform.position - gap, outward) < 0.05f)
            {
                if (player.IsDead)
                {
                    input.ScriptMove = Vector2.zero;
                    input.Scripted = false;
                    yield break;
                }
                Vector2 p = player.transform.position;
                float lateral = Vector2.Dot(p - gap, along);
                Vector2 target = Mathf.Abs(lateral) > Mathf.Min(0.3f, halfOpen * 0.5f) ? gap - walk * 0.8f : gap + walk * 2f;
                input.ScriptMove = BestInput(target - p);
                if (Time.unscaledTime - walkStarted > autoWalkTimeout)
                {
                    Warp(gap + walk * 0.2f);
                    break;
                }
                UpdateOcclusion(from, gap, outward);
                yield return null;
            }

            input.ScriptMove = InwardInput;

            to.Root.SetActive(true);
            NearestOnWalls(to, gap, out int entrySegment);
            OpenGap(to, entrySegment, gap, halfOpen);
            SetAlpha(to, 0f);
            var oldHud = from.Room.GetComponent<RoomHud>();
            if (oldHud != null) oldHud.enabled = false;
            effects?.ClearParticles();
            cameraBounds.SetBounds(to.Bounds, transitionTime);

            float started = Time.unscaledTime;
            while (true)
            {
                float elapsed = Time.unscaledTime - started;
                float k = transitionTime > 0f ? Mathf.Clamp01(elapsed / transitionTime) : 1f;
                SetAlpha(from, 1f - k);
                SetAlpha(to, k);
                UpdateOcclusion(from, gap, outward);
                bool inside = Vector2.Dot((Vector2)player.transform.position - gap, outward) >= entryDepth;
                if (k >= 1f && (inside || elapsed >= walkTimeout)) break;
                yield return null;
            }

            input.ScriptMove = Vector2.zero;
            input.Scripted = false;
            input.SetEnabled(false);
            to.Walls.points = to.WallPoints;
            Destroy(from.Root);
            to.Room.gameObject.SetActive(true); // HUD·이름 배너·웨이브 시작
        }

        /// <summary>플레이어가 벽 선 너머(벽 뒤)로 나가면 벽을 캐릭터 위로 올려 반투명하게 한다.</summary>
        private void UpdateOcclusion(StagePart part, Vector2 gap, Vector2 outward)
        {
            if (part.Overlay == null) return;
            part.Overlay.SetOccluding(Vector2.Dot((Vector2)player.transform.position - gap, outward) > -0.1f);
        }

        /// <summary>8방향 키 입력 중 화면 방향 direction에 가장 가까운 것.</summary>
        private static Vector2 BestInput(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0004f) return Vector2.zero;
            direction.Normalize();
            Vector2 best = Vector2.zero;
            float bestDot = float.MinValue;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    if (x == 0 && y == 0) continue;
                    var candidate = new Vector2(x, y);
                    float dot = Vector2.Dot(Direction8.SnapInput(candidate), direction);
                    if (dot > bestDot)
                    {
                        bestDot = dot;
                        best = candidate;
                    }
                }
            return best;
        }

        private void Warp(Vector2 position)
        {
            Vector3 from = player.transform.position;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = position;
            player.transform.position = position;
            var vcam = cameraBounds.GetComponent<CinemachineCamera>();
            if (vcam != null) vcam.OnTargetObjectWarped(player.transform, (Vector3)position - from);
        }

        private static void SetAlpha(StagePart part, float alpha)
        {
            if (part.Gate != null) part.Gate.SetAlpha(alpha);
            if (part.Overlay != null) part.Overlay.SetStageAlpha(alpha);
            for (int i = 0; i < part.Renderers.Length; i++)
            {
                var renderer = part.Renderers[i];
                if (renderer == null) continue;
                var color = renderer.color;
                color.a = part.BaseAlpha[i] * alpha;
                renderer.color = color;
            }
        }

        /// <summary>벽(닫힌 꺾은선)에서 point에 가장 가까운 점과 그 선분 번호.</summary>
        private static Vector2 NearestOnWalls(StagePart part, Vector2 point, out int segment)
        {
            Transform t = part.Walls.transform;
            Vector2 offset = part.Walls.offset;
            Vector2[] p = part.WallPoints;
            Vector2 best = point;
            float bestDistance = float.MaxValue;
            segment = 0;
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector2 a = t.TransformPoint(p[i] + offset);
                Vector2 b = t.TransformPoint(p[i + 1] + offset);
                Vector2 ab = b - a;
                float along = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
                Vector2 candidate = a + ab * along;
                float distance = (candidate - point).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                    segment = i;
                }
            }
            return best;
        }

        /// <summary>선분의 방 바깥쪽 법선 (월드).</summary>
        private static Vector2 OutwardNormal(StagePart part, int segment)
        {
            Transform t = part.Walls.transform;
            Vector2 offset = part.Walls.offset;
            Vector2 a = t.TransformPoint(part.WallPoints[segment] + offset);
            Vector2 b = t.TransformPoint(part.WallPoints[segment + 1] + offset);
            Vector2 direction = (b - a).normalized;
            Vector2 normal = new Vector2(direction.y, -direction.x);
            Vector2 center = t.position;
            return Vector2.Dot(normal, center - a) > 0f ? -normal : normal;
        }

        /// <summary>닫힌 벽 꺾은선을 gap 자리에서 끊어, 틈 양쪽이 끝점인 열린 꺾은선으로 바꾼다.</summary>
        private static void OpenGap(StagePart part, int segment, Vector2 worldGap, float gapHalfWidth)
        {
            Transform t = part.Walls.transform;
            Vector2 offset = part.Walls.offset;
            Vector2[] p = part.WallPoints;
            Vector2 gap = (Vector2)t.InverseTransformPoint(worldGap) - offset;
            Vector2 direction = (p[segment + 1] - p[segment]).normalized;

            int n = p.Length; // p[n-1] == p[0]
            var open = new Vector2[n + 1];
            int k = 0;
            open[k++] = gap + direction * gapHalfWidth;
            for (int i = segment + 1; i < n; i++) open[k++] = p[i];
            for (int i = 1; i <= segment; i++) open[k++] = p[i];
            open[k] = gap - direction * gapHalfWidth;
            part.Walls.points = open;
        }
    }
}
