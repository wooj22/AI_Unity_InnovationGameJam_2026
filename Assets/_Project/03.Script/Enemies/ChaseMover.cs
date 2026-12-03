using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    /// <summary>
    /// 추적형 이동 (병정, 인형. 문서 06 §3, §7-4). repathInterval마다 플레이어 쪽을 8방향으로 스냅해 이동.
    /// 첫 갱신 시점은 무작위로 어긋나게 해 떼가 똑같이 꺾이지 않게 한다. 바닥 거리 stopDistance 미만이면 멈춤.
    /// EnemyData.movePattern에 따라 (2026-12-03 몬스터 타입 차별화):
    /// - Chase: 곧장 추적.
    /// - WindUpSprint: 걷기(patternInterval) → 태엽 감기(windUpTime, 정지·떨림) → 질주(sprintTime, ×sprintMultiplier) → 걷기.
    /// - Blink: 걷기(patternInterval) → 예고(blinkWarnTime, 정지·깜빡임) → 플레이어 쪽 8방향으로 순간이동(벽 앞에서 멈춤) → 걷기.
    /// 피격 경직·넉백 등으로 행동이 끊기면 단계 타이머는 멈추고, 예고 연출은 원래대로 되돌린다.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public class ChaseMover : MonoBehaviour
    {
        private enum Phase { Walk, WindUp, Sprint, BlinkWarn }

        [SerializeField] private float repathInterval = 0.25f;
        [SerializeField] private float stopDistance = 0.1f;

        [Header("패턴 예고 연출")]
        [Tooltip("태엽 감기 중 스프라이트 떨림 폭 (유닛)")]
        [SerializeField] private float windUpShake = 0.04f;
        [Tooltip("순간이동 예고 중 깜빡임 횟수/초")]
        [SerializeField] private float blinkFlickerRate = 16f;
        [Tooltip("순간이동 예고 중 가장 흐릴 때의 알파")]
        [SerializeField] private float blinkMinAlpha = 0.2f;
        [Tooltip("순간이동이 막히는 레이어. 비우면 Wall 레이어")]
        [SerializeField] private LayerMask wallLayers;

        private Enemy enemy;
        private float repathLeft;
        private Vector2 direction;
        private Phase phase;
        private float phaseLeft;
        private Vector3 rendererBasePosition;
        private bool visualsDirty;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            if (wallLayers.value == 0) wallLayers = LayerMask.GetMask("Wall");
            if (enemy.Renderer != null) rendererBasePosition = enemy.Renderer.transform.localPosition;
        }

        private void OnEnable()
        {
            repathLeft = Random.Range(0f, repathInterval);
            direction = Vector2.zero;
            phase = Phase.Walk;
            // 같은 웨이브가 한꺼번에 패턴을 쓰지 않게 첫 걷기 시간을 흩뜨린다
            phaseLeft = enemy.Data != null ? Random.Range(0.5f, 1f) * enemy.Data.patternInterval : 0f;
        }

        private void OnDisable() => ResetVisuals();

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        public void Step(float dt)
        {
            if (!enemy.CanAct)
            {
                ResetVisuals();
                return;
            }
            var d = enemy.Data;
            Vector2 toTarget = (Vector2)enemy.Target.transform.position - enemy.Body.position;
            if (d.movePattern != EnemyData.MovePattern.Chase) TickPattern(d, toTarget, dt);

            if (phase == Phase.WindUp || phase == Phase.BlinkWarn)
            {
                enemy.Body.linearVelocity = Vector2.zero;
                return;
            }

            repathLeft -= dt;
            if (repathLeft <= 0f)
            {
                repathLeft += repathInterval;
                direction = Direction8.SnapWorld(toTarget);
                enemy.FaceMovement(direction);
            }
            float speed = d.moveSpeed * (phase == Phase.Sprint ? d.sprintMultiplier : 1f);
            bool close = Direction8.ToGround(toTarget).sqrMagnitude < stopDistance * stopDistance;
            enemy.Body.linearVelocity = close ? Vector2.zero : direction * speed;
        }

        private void TickPattern(EnemyData d, Vector2 toTarget, float dt)
        {
            phaseLeft -= dt;
            if (phaseLeft > 0f)
            {
                UpdateWarningVisuals();
                return;
            }
            switch (phase)
            {
                case Phase.Walk:
                    if (d.movePattern == EnemyData.MovePattern.WindUpSprint) { Enter(Phase.WindUp, d.windUpTime); GameAudio.Play(Sfx.SoldierWindup); }
                    else Enter(Phase.BlinkWarn, d.blinkWarnTime);
                    UpdateWarningVisuals();
                    break;
                case Phase.WindUp:
                    ResetVisuals();
                    Enter(Phase.Sprint, d.sprintTime);
                    repathLeft = 0f; // 질주 시작 순간 플레이어 쪽으로 다시 꺾는다
                    break;
                case Phase.BlinkWarn:
                    ResetVisuals();
                    Teleport(d, toTarget);
                    GameAudio.Play(Sfx.DollBlink);
                    Enter(Phase.Walk, d.patternInterval);
                    break;
                default:
                    Enter(Phase.Walk, d.patternInterval);
                    break;
            }
        }

        private void Enter(Phase next, float duration)
        {
            phase = next;
            phaseLeft = duration;
        }

        private void Teleport(EnemyData d, Vector2 toTarget)
        {
            Vector2 dir = Direction8.SnapWorld(toTarget);
            if (dir == Vector2.zero) return;
            float groundGap = Direction8.ToGround(toTarget).magnitude;
            float groundDistance = Mathf.Min(d.blinkDistance, groundGap - d.blinkKeepDistance);
            if (groundDistance <= 0f) return;

            // 8방향 단위 벡터(화면) 한 칸이 바닥에서 몇 유닛인지로 화면 이동 거리를 구한다
            float groundPerScreen = Direction8.ToGround(dir).magnitude;
            float screenDistance = groundDistance / Mathf.Max(groundPerScreen, 0.0001f);
            Vector2 center = enemy.Body.position + new Vector2(0f, d.bodyRadius - 0.1f);
            var hit = Physics2D.CircleCast(center, d.bodyRadius, dir, screenDistance, wallLayers);
            if (hit.collider != null) screenDistance = Mathf.Max(0f, hit.distance - 0.05f);

            enemy.Body.position += dir * screenDistance;
            enemy.FaceMovement(dir);
            direction = dir;
        }

        private void UpdateWarningVisuals()
        {
            var r = enemy.Renderer;
            if (r == null) return;
            if (phase == Phase.WindUp)
            {
                visualsDirty = true;
                r.transform.localPosition = rendererBasePosition + (Vector3)(Random.insideUnitCircle * windUpShake);
            }
            else if (phase == Phase.BlinkWarn)
            {
                visualsDirty = true;
                var c = enemy.Data.tint;
                bool dim = Mathf.FloorToInt(Time.time * blinkFlickerRate) % 2 == 0;
                c.a *= dim ? blinkMinAlpha : 1f;
                r.color = c;
            }
        }

        private void ResetVisuals()
        {
            if (!visualsDirty || enemy == null || enemy.Renderer == null) return;
            visualsDirty = false;
            enemy.Renderer.transform.localPosition = rendererBasePosition;
            if (enemy.Data != null) enemy.Renderer.color = enemy.Data.tint;
        }
    }
}
