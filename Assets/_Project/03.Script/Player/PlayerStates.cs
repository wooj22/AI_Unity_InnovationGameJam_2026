using NightmareTeddy.Player.States;

namespace NightmareTeddy.Player
{
    /// <summary>상태 인스턴스 모음. Awake에서 한 번 만들고 재사용한다.</summary>
    public class PlayerStates
    {
        public readonly IdleState Idle;
        public readonly MoveState Move;
        public readonly DashState Dash;
        public readonly SlashState Slash;
        public readonly ChargeState Charge;
        public readonly WingState Wing;
        public readonly WingIntervalState WingInterval;
        public readonly HurtState Hurt;
        public readonly DeadState Dead;

        public PlayerStates(PlayerController ctx)
        {
            Charge = new ChargeState(ctx);
            Wing = new WingState(ctx);
            WingInterval = new WingIntervalState(ctx);
            Idle = new IdleState(ctx);
            Move = new MoveState(ctx);
            Dash = new DashState(ctx);
            Slash = new SlashState(ctx);
            Hurt = new HurtState(ctx);
            Dead = new DeadState(ctx);
        }
    }
}
