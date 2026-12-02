using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>FSM을 구동하고 상태들에 컴포넌트 참조를 제공한다 (문서 15).</summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMotor), typeof(PlayerFacing))]
    [RequireComponent(typeof(PlayerHealth), typeof(ComboTracker), typeof(ChainsawHitbox))]
    [RequireComponent(typeof(ChainsawWing), typeof(PlayerBattery))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private ViewConfig viewConfig;
        [SerializeField] private bool logStateTransitions;

        public PlayerInputReader Input { get; private set; }
        public PlayerMotor Motor { get; private set; }
        public PlayerFacing Facing { get; private set; }
        public PlayerHealth Health { get; private set; }
        public ComboTracker Combo { get; private set; }
        public ChainsawHitbox Hitbox { get; private set; }
        public ChainsawWing Wing { get; private set; }
        public PlayerBattery Battery { get; private set; }
        public PlayerStates States { get; private set; }
        public PlayerStateMachine Machine { get; private set; }

        private void Awake()
        {
            if (viewConfig != null) viewConfig.Apply();
            Input = GetComponent<PlayerInputReader>();
            Motor = GetComponent<PlayerMotor>();
            Facing = GetComponent<PlayerFacing>();
            Health = GetComponent<PlayerHealth>();
            Combo = GetComponent<ComboTracker>();
            Hitbox = GetComponent<ChainsawHitbox>();
            Wing = GetComponent<ChainsawWing>();
            Battery = GetComponent<PlayerBattery>();
            Machine = new PlayerStateMachine { LogTransitions = logStateTransitions };
            States = new PlayerStates(this);
            Health.Damaged -= OnDamaged; // 테스트에서 Awake를 다시 불러도 중복 구독되지 않게
            Health.Damaged += OnDamaged;
            Health.Died -= OnDied;
            Health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (Health == null) return;
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }

        private void Start() => Machine.ChangeState(States.Idle);

        private void Update() => Tick(Time.deltaTime);

        /// <summary>마지막 피격의 가해자 위치 (HurtState 넉백 방향).</summary>
        public Vector2 LastHitFrom { get; private set; }

        // 전역 전이 (문서 15): 어떤 상태든 피격 → Hurt, 사망 → Dead.
        // 차징 시퀀스였으면 포획 해제 + Facing 잠금 해제(EndWingSequence), 콤보는 끊는다. 쓴 배터리는 돌려주지 않는다.
        private void OnDamaged(Vector2 from)
        {
            LastHitFrom = from;
            ForceState(States.Hurt);
        }

        private void OnDied() => ForceState(States.Dead);

        private void ForceState(IPlayerState next)
        {
            EndWingSequence(next); // 포획이 없으면 해제는 아무 일도 하지 않는다
            Combo.Break();
        }

        /// <summary>한 프레임 진행: 무적·쿨타임·콤보 창 → 현재 상태. (테스트에서도 이걸 부른다)</summary>
        public void Tick(float dt)
        {
            Health.Tick(dt);
            Motor.Tick(dt);
            Combo.Tick(dt);
            Machine.Current?.Tick(dt);
            Input.EndFrame();
        }

        private void FixedUpdate() => Machine.Current?.FixedTick(Time.fixedDeltaTime);

        /// <summary>Idle/Move 공통: 대시 입력이 있고 쿨타임이 끝났으면 대시로 전환한다.</summary>
        public bool TryStartDash()
        {
            if (!Input.DashPressed || !Motor.CanDash) return false;
            Machine.ChangeState(States.Dash);
            return true;
        }

        /// <summary>Idle/Move 공통: 우클릭을 눌렀을 때 배터리 ≥ 10이면 차징, 부족하면 부족 연출만.</summary>
        public bool TryStartCharge()
        {
            if (!Input.ChargePressed) return false;
            if (!Battery.CanAfford(Hitbox.Data.batteryCost)) { Battery.ReportEmpty(); return false; }
            Machine.ChangeState(States.Charge);
            return true;
        }

        /// <summary>Charge/Wing/WingInterval을 나갈 때 (Idle·Dash·Hurt·Dead): 포획 해제 + Facing 고정 해제 후 전환.</summary>
        public void EndWingSequence(IPlayerState next)
        {
            Wing.ReleaseAll();
            Facing.Locked = false;
            Machine.ChangeState(next);
        }

        /// <summary>Idle/Move 공통: 좌클릭이면 콤보 베기로 전환한다.</summary>
        public bool TryStartSlash()
        {
            if (!Input.SlashPressed) return false;
            Machine.ChangeState(States.Slash);
            return true;
        }

        /// <summary>현재 커서를 플레이어의 XY 평면에 투영한 바닥 단위 벡터.</summary>
        public Vector2 SampleAttackAim()
        {
            var fallback = Direction8.ToGroundVector(Facing.Current);
            var camera = Camera.main;
            if (camera == null || !Input.TryGetAimPosition(out var screenPosition)) return fallback;

            var plane = new Plane(Vector3.forward, transform.position);
            var ray = camera.ScreenPointToRay(screenPosition);
            if (!plane.Raycast(ray, out float distance)) return fallback;

            var groundOffset = Direction8.ToGround(ray.GetPoint(distance) - transform.position);
            return groundOffset.sqrMagnitude > 0.00000001f ? groundOffset.normalized : fallback;
        }
    }
}
