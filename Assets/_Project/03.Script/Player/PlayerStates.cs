using NightmareTeddy.Player.States;

namespace NightmareTeddy.Player
{
    /// <summary>상태 인스턴스 모음. Awake에서 한 번 만들고 재사용한다.</summary>
    public class PlayerStates
    {
        public readonly IdleState Idle;
        public readonly MoveState Move;
        public readonly DashState Dash;
        public readonly RailModeState Rail;
        public readonly FireState Fire;
        public readonly HurtState Hurt;
        public readonly DeadState Dead;

        public PlayerStates(PlayerController ctx)
        {
            Idle = new IdleState(ctx);
            Move = new MoveState(ctx);
            Dash = new DashState(ctx);
            Rail = new RailModeState(ctx);
            Fire = new FireState(ctx);
            Hurt = new HurtState(ctx);
            Dead = new DeadState(ctx);
        }
    }
}
