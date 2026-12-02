using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>FSM을 구동하고 상태들에 컴포넌트 참조를 제공한다 (문서 15).</summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMotor), typeof(PlayerFacing))]
    [RequireComponent(typeof(PlayerHealth), typeof(PlayerArsenal))]
    [RequireComponent(typeof(PlayerRailMode))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private ViewConfig viewConfig;
        [SerializeField] private bool logStateTransitions;

        public PlayerInputReader Input { get; private set; }
        public PlayerMotor Motor { get; private set; }
        public PlayerFacing Facing { get; private set; }
        public PlayerHealth Health { get; private set; }
        public PlayerArsenal Gun { get; private set; }
        public PlayerRailMode Rail { get; private set; }
        public PlayerStates States { get; private set; }
        public PlayerStateMachine Machine { get; private set; }
        public bool WantsToFire => !Rail.Engaged && Input.FireHeld && Gun.Magazine.CanFire;
        /// <summary>재장전 중에는 대시와 달리기를 막고 재장전 이동 속도로 걷는다.</summary>
        public bool IsReloading => Gun.Magazine.IsReloading;
        public bool IsRunning => Input.SprintHeld && !IsReloading;

        /// <summary>장전 중이라 대시 입력이 막혔을 때 (HUD '장전중' 알림).</summary>
        public event System.Action DashBlockedByReload;

        private CombatEffects effects;

        private void Awake()
        {
            if (viewConfig != null) viewConfig.Apply();
            Input = GetComponent<PlayerInputReader>();
            Motor = GetComponent<PlayerMotor>();
            Facing = GetComponent<PlayerFacing>();
            Health = GetComponent<PlayerHealth>();
            Gun = GetComponent<PlayerArsenal>();
            Rail = GetComponent<PlayerRailMode>();
            if (Rail == null) Rail = gameObject.AddComponent<PlayerRailMode>();
            Health.SetRailMode(Rail);
            effects = GetComponent<CombatEffects>();
            Machine = new PlayerStateMachine { LogTransitions = logStateTransitions };
            States = new PlayerStates(this);
            Health.Damaged -= OnDamaged; // 테스트에서 Awake를 다시 불러도 중복 구독되지 않게
            Health.Damaged += OnDamaged;
            Health.Died -= OnDied;
            Health.Died += OnDied;
            Gun.Fired -= OnFired;
            Gun.Fired += OnFired;
        }

        private void OnDestroy()
        {
            if (Gun != null) Gun.Fired -= OnFired;
            if (Health == null) return;
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }

        /// <summary>샷건·바주카 등 반동이 있는 무기는 쏜 반대 방향으로 플레이어를 밀고 카메라를 잠깐 줌아웃한다.</summary>
        private void OnFired(WeaponSpec spec, Vector2 screenDirection)
        {
            if (spec.PlayerRecoil > 0f) Motor.AddRecoil(-screenDirection * spec.PlayerRecoil);
            CameraZoomPunch.Play(spec.ZoomPunch, spec.ZoomPunchDuration);
        }

        private void Start() => Machine.ChangeState(States.Idle);

        private void OnDisable()
        {
            if (Rail != null && Rail.Engaged) Machine.ChangeState(States.Idle);
        }

        private void Update()
        {
            if (Time.timeScale > 0f) Tick(Time.deltaTime);
        }

        /// <summary>마지막 피격의 가해자 위치 (HurtState 넉백 방향).</summary>
        public Vector2 LastHitFrom { get; private set; }

        private void OnDamaged(Vector2 from)
        {
            LastHitFrom = from;
            Machine.ChangeState(States.Hurt);
        }

        private void OnDied() => Machine.ChangeState(States.Dead);

        /// <summary>한 프레임 진행: 무적·대시·연사 쿨타임 → 현재 상태. (테스트에서도 이걸 부른다)</summary>
        public void Tick(float dt)
        {
            Health.Tick(dt);
            Motor.Tick(dt);
            Rail.TickCooldown(dt);
            if (Input.CheatPressed) CheatMode.Toggle();
            bool enteringRail = dt > 0f && Input.RailPressed && Rail.CanStart
                && (Machine.Current == States.Idle || Machine.Current == States.Move || Machine.Current == States.Fire);
            if (enteringRail) Machine.ChangeState(States.Rail);

            bool canReload = Input.Enabled && !Health.IsDead && !Rail.Engaged;
            if (!canReload) Gun.Magazine.CancelReload();
            Gun.Tick(dt);
            int slot = Input.WeaponSlotPressed;
            if (slot >= 0 && !Health.IsDead) Gun.Select(slot);
            int scroll = Input.WeaponScroll;
            if (scroll != 0 && !Health.IsDead) Gun.SelectNext(scroll);
            if (canReload && (Gun.Magazine.Rounds == 0 || (Machine.Current != States.Hurt && Input.ReloadPressed)))
                Gun.TryStartReload();
            if (!enteringRail) Machine.Current?.Tick(dt);
            // 반동은 대시·피격 넉백·사망 중에는 적용되지 않으므로 그때는 먼지도 내지 않는다.
            var current = Machine.Current;
            bool sliding = !Rail.Engaged && current != States.Dash && current != States.Hurt && current != States.Dead;
            effects?.TickRecoilDust(transform.position, Motor.RecoilVelocity, sliding);
            Input.EndFrame();
        }

        private void FixedUpdate() => Machine.Current?.FixedTick(Time.fixedDeltaTime);

        /// <summary>Idle/Move 공통: 대시 입력이 있고 쿨타임이 끝났으면 대시로 전환한다. 재장전 중에는 불가.</summary>
        public bool TryStartDash(Vector2? attackAim = null)
        {
            if (Rail.Engaged || !Input.DashPressed) return false;
            if (IsReloading)
            {
                DashBlockedByReload?.Invoke();
                return false;
            }
            if (!Motor.CanDash) return false;
            States.Dash.SetAttackAim(attackAim);
            Machine.ChangeState(States.Dash);
            return true;
        }

        public bool TryStartFire()
        {
            if (!WantsToFire) return false;
            Machine.ChangeState(States.Fire);
            return true;
        }

        public void ResumeMovement()
        {
            if (TryStartFire()) return;
            if (Input.Move.sqrMagnitude > 0.0001f) Machine.ChangeState(States.Move);
            else Machine.ChangeState(States.Idle);
        }

        /// <summary>총의 중심에서 커서를 향하는 바닥 좌표 단위 벡터.</summary>
        public Vector2 SampleAttackAim()
        {
            var fallback = Direction8.ToGroundVector(Facing.Current);
            var camera = Camera.main;
            if (camera == null || !Input.TryGetAimPosition(out var screenPosition)) return fallback;

            var plane = new Plane(Vector3.forward, transform.position);
            var ray = camera.ScreenPointToRay(screenPosition);
            if (!plane.Raycast(ray, out float distance)) return fallback;

            var groundOffset = Direction8.ToGround((Vector2)ray.GetPoint(distance) - Gun.AimOrigin);
            return groundOffset.sqrMagnitude > 0.00000001f ? groundOffset.normalized : fallback;
        }
    }
}
