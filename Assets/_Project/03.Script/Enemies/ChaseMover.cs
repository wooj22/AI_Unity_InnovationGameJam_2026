using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    /// <summary>
    /// 추적형 이동 (병정, 인형. 문서 06 §3, §7-4). repathInterval마다 플레이어 쪽을 8방향으로 스냅해 이동.
    /// 첫 갱신 시점은 무작위로 어긋나게 해 떼가 똑같이 꺾이지 않게 한다. 바닥 거리 stopDistance 미만이면 멈춤.
    /// EnemyData.movePattern에 따라 (2026-12-03 몬스터 타입 차별화, 2026-12-04 인형 돌진):
    /// - Chase: 곧장 추적.
    /// - WindUpSprint: 걷기(patternInterval) → 태엽 감기(windUpTime, 정지·떨림) → 질주(sprintTime, ×sprintMultiplier) → 걷기.
    /// - ChaseDash: 걷기(patternInterval) → 조준(aimTime, 정지·떨림) → 플레이어 쪽 8방향 돌진(dashSpeed, dashTime) → 걷기.
    /// EnemyData.spinWhileMoving이면 걷는 동안 얼굴 방향을 8방향으로 차례로 돌린다 (발레리나 회전).
    /// 피격 경직·넉백 등으로 행동이 끊기면 단계 타이머는 멈추고, 예고 연출은 원래대로 되돌린다.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public class ChaseMover : MonoBehaviour
    {
        private enum Phase { Walk, WindUp, Sprint, Aim, Dash }

        [SerializeField] private float repathInterval = 0.25f;
        [SerializeField] private float stopDistance = 0.1f;

        [Header("패턴 예고 연출")]
        [Tooltip("태엽 감기·돌진 조준 중 스프라이트 떨림 폭 (유닛)")]
        [SerializeField] private float windUpShake = 0.04f;

        [Header("돌진 자세 (ChaseDash)")]
        [Tooltip("돌진하는 동안 고정해 보여 줄 walk 클립 프레임 (다리를 가장 높이 든 장면)")]
        [SerializeField] private int dashPoseFrame = 3;
        [Tooltip("돌진 방향으로 몸을 기울이는 최대 각도 (도, 발 기준 회전)")]
        [SerializeField] private float dashLean = 30f;
        [Tooltip("돌진 중 몸이 떠오르는 높이 (유닛)")]
        [SerializeField] private float dashLift = 0.1f;
        [Tooltip("돌진 시작·끝에서 기울기가 붙고 풀리는 구간 비율 (0~0.5)")]
        [SerializeField, Range(0.01f, 0.5f)] private float dashLeanEase = 0.2f;

        private Enemy enemy;
        private float repathLeft;
        private Vector2 direction;
        private Phase phase;
        private float phaseLeft;
        private float spinClock;
        private Vector3 rendererBasePosition;
        private bool visualsDirty;

        /// <summary>돌진 중이면 Enemy가 walk(다리 들기) 클립을 쓴다.</summary>
        public bool IsDashing => phase == Phase.Dash && enabled;
        public int DashPoseFrame => dashPoseFrame;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            if (enemy.Renderer != null) rendererBasePosition = enemy.Renderer.transform.localPosition;
        }

        private void OnEnable()
        {
            repathLeft = Random.Range(0f, repathInterval);
            direction = Vector2.zero;
            phase = Phase.Walk;
            spinClock = Random.Range(0f, 1f);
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

            if (phase == Phase.WindUp || phase == Phase.Aim)
            {
                if (phase == Phase.Aim) enemy.FaceMovement(toTarget);
                enemy.Body.linearVelocity = Vector2.zero;
                return;
            }
            if (phase == Phase.Dash)
            {
                enemy.Body.linearVelocity = direction * d.dashSpeed;
                UpdateDashPose(d);
                return;
            }

            repathLeft -= dt;
            if (repathLeft <= 0f)
            {
                repathLeft += repathInterval;
                direction = Direction8.SnapWorld(toTarget);
                if (!d.spinWhileMoving) enemy.FaceMovement(direction);
            }
            if (d.spinWhileMoving) Spin(d, dt);
            float speed = d.moveSpeed * (phase == Phase.Sprint ? d.sprintMultiplier : 1f);
            bool close = Direction8.ToGround(toTarget).sqrMagnitude < stopDistance * stopDistance;
            enemy.Body.linearVelocity = close ? Vector2.zero : direction * speed;
        }

        private void Spin(EnemyData d, float dt)
        {
            spinClock += dt * d.spinRate;
            enemy.Facing = (Dir8)(Mathf.FloorToInt(spinClock) % 8);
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
                    else Enter(Phase.Aim, d.aimTime);
                    UpdateWarningVisuals();
                    break;
                case Phase.WindUp:
                    ResetVisuals();
                    Enter(Phase.Sprint, d.sprintTime);
                    repathLeft = 0f; // 질주 시작 순간 플레이어 쪽으로 다시 꺾는다
                    break;
                case Phase.Dash:
                    ResetVisuals();
                    repathLeft = 0f;
                    Enter(Phase.Walk, d.patternInterval);
                    break;
                case Phase.Aim:
                    ResetVisuals();
                    direction = Direction8.SnapWorld(toTarget);
                    enemy.FaceMovement(direction);
                    GameAudio.Play(Sfx.DollBlink);
                    Enter(Phase.Dash, d.dashTime);
                    break;
                default:
                    repathLeft = 0f;
                    Enter(Phase.Walk, d.patternInterval);
                    break;
            }
        }

        private void Enter(Phase next, float duration)
        {
            phase = next;
            phaseLeft = duration;
        }

        private void UpdateWarningVisuals()
        {
            var r = enemy.Renderer;
            if (r == null || (phase != Phase.WindUp && phase != Phase.Aim)) return;
            visualsDirty = true;
            r.transform.localPosition = rendererBasePosition + (Vector3)(Random.insideUnitCircle * windUpShake);
        }

        /// <summary>다리 든 프레임(Enemy가 고정)을 발 기준으로 돌진 방향에 기울이고 살짝 띄운다. 시작·끝에서 부드럽게 붙고 풀린다.</summary>
        private void UpdateDashPose(EnemyData d)
        {
            var r = enemy.Renderer;
            if (r == null) return;
            visualsDirty = true;
            float p = d.dashTime > 0f ? 1f - Mathf.Clamp01(phaseLeft / d.dashTime) : 1f;
            float k = Mathf.Clamp01(p / dashLeanEase) * Mathf.Clamp01((1f - p) / dashLeanEase);
            k = Mathf.SmoothStep(0f, 1f, k);
            r.transform.localRotation = Quaternion.Euler(0f, 0f, -dashLean * direction.x * k);
            r.transform.localPosition = rendererBasePosition + Vector3.up * (dashLift * k);
        }

        private void ResetVisuals()
        {
            if (!visualsDirty || enemy == null || enemy.Renderer == null) return;
            visualsDirty = false;
            enemy.Renderer.transform.localPosition = rendererBasePosition;
            enemy.Renderer.transform.localRotation = Quaternion.identity;
        }
    }
}
