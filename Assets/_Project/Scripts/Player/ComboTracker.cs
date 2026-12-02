using NightmareTeddy.Combat;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>
    /// 콤보 단계와 콤보 허용 시간 (문서 04 §1). Slash가 끝나 Idle로 간 뒤에도 허용 시간 안에 누르면 다음 타.
    /// 3타 뒤에는 허용 시간 없이 1타로 돌아간다.
    /// </summary>
    public class ComboTracker : MonoBehaviour
    {
        [SerializeField] private ChainsawData data;

        private int nextStep;
        private float windowEnd;

        /// <summary>지금 좌클릭하면 나갈 단계(0~2).</summary>
        public int PeekStep => Time.time <= windowEnd ? nextStep : 0;

        /// <summary>단계를 시작한다. 허용 시간은 그 단계가 끝날 때 다시 연다.</summary>
        public int BeginStep()
        {
            int step = PeekStep;
            windowEnd = float.MaxValue; // 공격 중에는 끊기지 않음
            nextStep = step;
            return step;
        }

        /// <summary>단계의 후딜레이가 끝났을 때 호출. 다음 단계와 허용 시간을 정한다.</summary>
        public void EndStep(int step)
        {
            bool last = step >= data.slashSteps.Length - 1;
            nextStep = last ? 0 : step + 1;
            windowEnd = last ? -1f : Time.time + data.comboWindow;
        }

        /// <summary>대시·피격 등으로 공격이 끊겼을 때.</summary>
        public void Break()
        {
            nextStep = 0;
            windowEnd = -1f;
        }
    }
}
