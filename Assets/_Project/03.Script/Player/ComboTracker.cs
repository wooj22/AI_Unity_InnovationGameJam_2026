using NightmareTeddy.Combat;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>
    /// 콤보 단계와 콤보 허용 시간 (문서 04 §6-2). Slash가 끝나 Idle로 간 뒤에도 허용 시간 안에 누르면 다음 타.
    /// 3타 뒤에는 허용 시간 없이 1타로 돌아간다. 시간은 PlayerController가 Tick(deltaTime)으로 흘린다.
    /// </summary>
    public class ComboTracker : MonoBehaviour
    {
        [SerializeField] private ChainsawData data;

        private int nextStep;
        private float windowLeft;   // 0 이하면 창 닫힘
        private bool attacking;     // 공격 중에는 창이 줄지 않음

        /// <summary>지금 좌클릭하면 나갈 단계(0~2).</summary>
        public int PeekStep => attacking || windowLeft > 0f ? nextStep : 0;

        public void Tick(float dt)
        {
            if (!attacking && windowLeft > 0f) windowLeft -= dt;
        }

        /// <summary>단계를 시작한다. 허용 시간은 그 단계가 끝날 때 다시 연다.</summary>
        public int BeginStep()
        {
            int step = PeekStep;
            attacking = true;
            nextStep = step;
            return step;
        }

        /// <summary>단계의 후딜레이가 끝났을 때 호출. 다음 단계와 허용 시간을 정한다.</summary>
        public void EndStep(int step)
        {
            bool last = step >= data.slashSteps.Length - 1;
            attacking = false;
            nextStep = last ? 0 : step + 1;
            windowLeft = last ? 0f : data.comboWindow;
        }

        /// <summary>대시·피격 등으로 공격이 끊겼을 때.</summary>
        public void Break()
        {
            attacking = false;
            nextStep = 0;
            windowLeft = 0f;
        }
    }
}
