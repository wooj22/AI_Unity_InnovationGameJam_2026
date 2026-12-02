namespace NightmareTeddy.Player.States
{
    /// <summary>
    /// 사망 (문서 09 §7-4). 입력을 막고 멈춘다. 나가는 전이 없음.
    /// 사망 연출(쓰러짐·솜·슬로모션)과 게임오버 패널은 PlayerHealth.Died를 구독하는 쪽(게임 흐름·타격감 작업)이 한다.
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
