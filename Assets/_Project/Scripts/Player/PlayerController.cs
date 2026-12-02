using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>FSM을 구동하고 상태들에 컴포넌트 참조를 제공한다 (문서 15).</summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMotor), typeof(PlayerFacing))]
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private ViewConfig viewConfig;
        [SerializeField] private bool logStateTransitions;

        public PlayerInputReader Input { get; private set; }
        public PlayerMotor Motor { get; private set; }
        public PlayerFacing Facing { get; private set; }
        public PlayerHealth Health { get; private set; }
        public PlayerStates States { get; private set; }
        public PlayerStateMachine Machine { get; private set; }

        private void Awake()
        {
            if (viewConfig != null) viewConfig.Apply();
            Input = GetComponent<PlayerInputReader>();
            Motor = GetComponent<PlayerMotor>();
            Facing = GetComponent<PlayerFacing>();
            Health = GetComponent<PlayerHealth>();
            Machine = new PlayerStateMachine { LogTransitions = logStateTransitions };
            States = new PlayerStates(this);
        }

        private void Start() => Machine.ChangeState(States.Idle);

        private void Update() => Machine.Current?.Tick(Time.deltaTime);

        private void FixedUpdate() => Machine.Current?.FixedTick(Time.fixedDeltaTime);

        /// <summary>Idle/Move 공통: 대시 입력이 있고 쿨타임이 끝났으면 대시로 전환한다.</summary>
        public bool TryStartDash()
        {
            if (!Input.DashPressed || !Motor.CanDash) return false;
            Machine.ChangeState(States.Dash);
            return true;
        }
    }
}
