using System;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    public enum HitShape { Fan, Circle }

    /// <summary>베기 한 타의 수치 (문서 04 §6-1, 6-2, 6-5). 거리는 모두 바닥 기준.</summary>
    [Serializable]
    public class SlashStep
    {
        public string name = "1타 가로 베기";
        public AttackKind kind = AttackKind.Slash;
        public int damage = 10;
        public HitShape shape = HitShape.Fan;
        [Tooltip("부채꼴/원 반지름")] public float radius = 1.2f;
        [Tooltip("부채꼴 전체 각도 (Facing 기준 ±절반)")] public float angle = 120f;
        [Tooltip("원 중심이 Facing 방향으로 떨어진 거리")] public float offset = 0f;
        public float startup = 0.06f;
        public float active = 0.10f;
        public float recovery = 0.18f;
        public float knockback = 0.3f;
        public float hitStop = 0.04f;
    }

    /// <summary>전기톱 수치 (문서 04 §6-5). 차징·윙 필드는 차징 찌르기 작업에서 추가한다.</summary>
    [CreateAssetMenu(menuName = "NightmareTeddy/Chainsaw Data", fileName = "ChainsawData")]
    public class ChainsawData : ScriptableObject
    {
        [Header("베기 공통")]
        [Tooltip("후딜레이가 끝난 뒤 다음 타로 이어지는 시간")] public float comboWindow = 0.35f;
        [Tooltip("공격 중 이동 속도 (걷기 속도 대비)")] public float slashMoveMultiplier = 0.3f;
        [Tooltip("각 타 Active 동안 전진하는 거리")] public float slashStepDistance = 0.2f;

        [Header("베기 1~3타")]
        public SlashStep[] slashSteps =
        {
            new SlashStep(),
            new SlashStep { name = "2타 되베기" },
            new SlashStep
            {
                name = "3타 내리찍기", kind = AttackKind.Finisher, damage = 25, shape = HitShape.Circle,
                radius = 0.9f, offset = 0.8f, startup = 0.15f, active = 0.10f, recovery = 0.35f,
                knockback = 2.0f, hitStop = 0.08f,
            },
        };
    }
}
