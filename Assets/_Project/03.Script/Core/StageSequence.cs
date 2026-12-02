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
            public SpriteRenderer[] Renderers;
            public float[] BaseAlpha;
        }

        [Tooltip("Stage 루트. 순서대로 Stage 1, 2, 3, Boss")]
        [SerializeField] private GameObject[] stages;
        [SerializeField] private StageCameraBounds cameraBounds;
        [SerializeField] private PlayerHealth player;
        [Tooltip("문 자리 벽 틈의 절반 폭 (벽을 따라 잰 월드 단위). 벽이 26.57° 기울어 있어 오른쪽(D)만 눌러 들어갈 때 " +
                 "틈의 세로 폭은 이 값×0.9 정도다. 플레이어 지름(0.5)보다 넉넉해야 대각선이 아니어도 통과한다.")]
        [SerializeField, Min(0.3f)] private float gapHalfWidth = 1.5f;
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
            for (int i = 0; i < stages.Length; i++) parts[i] = Collect(stages[i]);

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
            part.Bounds = backgroundRenderer != null ? WorldRect(backgroundRenderer) : new Rect(root.transform.position, Vector2.zero);

            part.Renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            part.BaseAlpha = new float[part.Renderers.Length];
            for (int i = 0; i < part.Renderers.Length; i++) part.BaseAlpha[i] = part.Renderers[i].color.a;
            return part;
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

            Vector2 gap = NearestOnWalls(from, from.ExitHint.position, out int exitSegment);
            Vector2 outward = OutwardNormal(from, exitSegment);
            OpenGap(from, exitSegment, gap);
            input.SetEnabled(true);

            // 플레이어가 직접 문 틈으로 걸어 나갈 때까지
            while (Vector2.Dot((Vector2)player.transform.position - gap, outward) < 0.05f)
            {
                if (player.IsDead) yield break;
                yield return null;
            }

            input.Scripted = true;
            input.ScriptMove = InwardInput;

            to.Root.SetActive(true);
            NearestOnWalls(to, gap, out int entrySegment);
            OpenGap(to, entrySegment, gap);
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

        private static void SetAlpha(StagePart part, float alpha)
        {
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
        private void OpenGap(StagePart part, int segment, Vector2 worldGap)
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
