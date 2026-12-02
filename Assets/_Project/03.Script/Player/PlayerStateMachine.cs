using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>현재 상태를 들고 전환만 한다. 전환은 반드시 여기서만 (로그 한 곳).</summary>
    public class PlayerStateMachine
    {
        public IPlayerState Current { get; private set; }
        public bool LogTransitions { get; set; }

        /// <summary>현재 상태와 같은 상태를 넘기면 Exit → Enter로 다시 시작한다 (콤보 다음 타).</summary>
        public void ChangeState(IPlayerState next)
        {
            if (next == null) return;
            if (LogTransitions) Debug.Log($"[PlayerFSM] {Current?.GetType().Name ?? "-"} -> {next.GetType().Name}");
            Current?.Exit();
            Current = next;
            Current.Enter();
        }
    }
}
