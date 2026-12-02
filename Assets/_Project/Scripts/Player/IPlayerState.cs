namespace NightmareTeddy.Player
{
    /// <summary>플레이어 상태. 상태는 "언제, 다음에 어디로"만 정하고 실제 일은 컴포넌트가 한다 (문서 15).</summary>
    public interface IPlayerState
    {
        void Enter();
        void Tick(float dt);       // Update: 입력 확인, 타이머, 전이 판단
        void FixedTick(float dt);  // FixedUpdate: 물리 이동
        void Exit();
    }
}
