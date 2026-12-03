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
        /// <summary>대시하면 진행 중인 재장전이 취소된다.</summary>
        public bool IsReloading => Gun.Magazine.IsReloading;
        public bool IsRunning => Input.SprintHeld;
        internal Vector2 MoveInput => Motor.IsRecoiling ? Vector2.zero : Input.Move;
        internal Vector2? RecoilAim => Motor.IsRecoiling ? recoilAim : null;

        private CombatEffects effects;
        private StageCameraBounds framing;
        private Vector2 recoilAim;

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
            if (spec.PlayerRecoil > 0f && (Machine.Current == States.Idle
                || Machine.Current == States.Move || Machine.Current == States.Fire))
            {
                recoilAim = Direction8.ToGround(screenDirection).normalized;
                Facing.UpdateFrom(recoilAim);
                Motor.StartRecoil(-screenDirection * spec.PlayerRecoil);
            }
            CameraZoomPunch.Play(spec.ZoomPunch, spec.ZoomPunchDuration);
        }

        private void Start() => Machine.ChangeState(States.Idle);

        private void OnDisable()
        {
            framing?.SetAim(Vector2.zero);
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
            GameAudio.Play(Sfx.PlayerHurt);
            Motor.StopImmediately();
            Machine.ChangeState(States.Hurt);
        }

        private void OnDied()
        {
            Motor.StopImmediately();
            Machine.ChangeState(States.Dead);
        }

        /// <summary>한 프레임 진행: 무적·대시·연사 쿨타임 → 현재 상태. (테스트에서도 이걸 부른다)</summary>
        public void Tick(float dt)
        {
            Health.Tick(dt);
            Motor.Tick(dt);
            Rail.TickCooldown(dt);
            if (Input.CheatPressed) CheatMode.Toggle();
            // 튜토리얼 팝업이 Ctrl로 닫힌 프레임은 deltaTime이 0일 수 있어 dt 대신 timeScale로 일시 정지를 거른다.
            bool enteringRail = Time.timeScale > 0f && Input.RailPressed && Rail.CanStart && !Motor.IsRecoiling
                && (Machine.Current == States.Idle || Machine.Current == States.Move || Machine.Current == States.Fire);
            if (enteringRail) Machine.ChangeState(States.Rail);

            bool blocksReload = Input.MovementOnly || Health.IsDead || Rail.Engaged;
            // A temporary input lock blocks new reloads but preserves the current reload.
            if (blocksReload) Gun.Magazine.CancelReload();
            bool canReload = Input.Enabled && !blocksReload;
            Gun.Tick(dt);
            int slot = Input.WeaponSlotPressed;
            if (slot >= 0 && !Health.IsDead) Gun.Select(slot);
            int scroll = Input.WeaponScroll;
            if (scroll != 0 && !Health.IsDead) Gun.SelectNext(scroll);
            // 대시 중에는 재장전하지 않는다. 탄창이 비어 있으면 대시가 끝난 뒤 자동으로 시작한다.
            bool dashing = Machine.Current == States.Dash;
            if (canReload && !dashing && (Gun.Magazine.Rounds == 0 || (Machine.Current != States.Hurt && Input.ReloadPressed)))
                Gun.TryStartReload();
            if (!enteringRail) Machine.Current?.Tick(dt);
            UpdateAimCamera();
            Input.EndFrame();
        }

        private void UpdateAimCamera()
        {
            var camera = Camera.main;
            var active = StageCameraBounds.ForCamera(camera, transform);
            if (active != framing) framing?.SetAim(Vector2.zero);
            framing = active;
            if (framing == null) return;

            bool shooting = Machine.Current == States.Fire
                || (Machine.Current == States.Dash && States.Dash.AttackAim.HasValue);
            if (shooting && WantsToFire && Input.Enabled && !Input.Scripted
                && Input.TryGetAimPosition(out var cursor) && camera.pixelRect.Contains(cursor))
            {
                Vector2 origin = Gun.AimOrigin;
                framing.SetAim(camera, cursor, new Vector3(origin.x, origin.y, transform.position.z));
            }
            else framing.SetAim(Vector2.zero);
        }

        private void FixedUpdate()
        {
            var current = Machine.Current;
            effects?.TickRecoilScuffs(Motor.Position, Motor.RecoilVelocity);
            bool recoiling = Motor.ApplyRecoil(Time.fixedDeltaTime);
            bool walking = (current == States.Move || current == States.Fire)
                && !recoiling && MoveInput.sqrMagnitude > 0.0001f;
            effects?.TickFootprints(Motor.Position, walking);
            // 구르기는 제외: 걷기·달리기, 사격 백대시, 피격 넉백·발사 반동, 레일 주행만 피가 튄다.
            bool splashing = walking || recoiling || current == States.Hurt || Rail.Engaged
                || (current == States.Dash && States.Dash.AttackAim.HasValue);
            effects?.TickBloodSplash(Motor.Position, splashing, Rail.Engaged);
            if (!recoiling) current?.FixedTick(Time.fixedDeltaTime);
        }

        /// <summary>Idle/Move 공통: 대시 입력이 있고 쿨타임이 끝났으면 대시로 전환한다. 진행 중인 재장전은 취소된다.</summary>
        public bool TryStartDash(Vector2? attackAim = null)
        {
            if (Rail.Engaged || Motor.IsRecoiling || !Input.DashPressed || !Motor.CanDash) return false;
            Gun.Magazine.CancelReload();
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

        internal void DashWake(Vector2 direction, bool shooting, bool landing) =>
            effects?.DashWake(transform.position, direction, shooting, landing);

        public void ResumeMovement()
        {
            if (TryStartFire()) return;
            if (MoveInput.sqrMagnitude > 0.0001f) Machine.ChangeState(States.Move);
            else Machine.ChangeState(States.Idle);
        }

        internal void StopForRescue()
        {
            Machine.ChangeState(States.Idle);
            Motor.StopImmediately();
            Gun.Magazine.CancelReload();
            Gun.ClearProjectiles();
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
