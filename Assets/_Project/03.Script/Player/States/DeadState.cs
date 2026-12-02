namespace NightmareTeddy.Player.States
{
    /// <summary>
    /// 사망 (문서 09 §7-4). 입력을 막고 멈춘다. 나가는 전이 없음.
    /// PlayerVisual이 쓰러짐을 재생하고, RoomController가 사망 연출과 Stage 1 복귀를 진행한다.
    /// </summary>
    public class DeadState : IPlayerState
    {
        private readonly PlayerController ctx;

        public DeadState(PlayerController ctx) => this.ctx = ctx;

        public void Enter()
        {
            ctx.Input.SetEnabled(false);
            ctx.Motor.Stop();
        }

        public void Tick(float dt) { }

        public void FixedTick(float dt) => ctx.Motor.Stop();

        public void Exit() { }
    }
}
