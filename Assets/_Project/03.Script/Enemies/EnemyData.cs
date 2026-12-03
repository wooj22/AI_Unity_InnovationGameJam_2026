using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    /// <summary>몬스터 타입별 수치 (문서 06 §6, §7-1). 타입 차이는 이 에셋으로만 둔다.</summary>
    [CreateAssetMenu(menuName = "Nightmare Teddy/Enemy Data", fileName = "Enemy_")]
    public class EnemyData : ScriptableObject
    {
        public string displayName;
        public float maxHealth = 20f;
        [Tooltip("추적 이동 속도 (화면 유닛/초)")]
        public float moveSpeed = 2f;
        [Tooltip("몸통 데미지 (하트 수)")]
        public int contactDamage = 1;
        [Tooltip("0이면 드랍 없음")]
        public int batteryDrop;
        [Range(0f, 1f)]
        [Tooltip("받는 넉백 거리에 (1 - 값)을 곱한다")]
        public float knockbackResist;
        [Tooltip("몸 충돌체 반지름. 공격 판정 여유에도 쓴다")]
        public float bodyRadius = 0.25f;
        public float mass = 1f;

        public enum MovePattern
        {
            /// <summary>곧장 추적 (빨강 병정, 흰 인형)</summary>
            Chase,
            /// <summary>걷기 → 태엽 감기(정지·떨림) → 질주 반복 (파랑 병정)</summary>
            WindUpSprint,
            /// <summary>걷기 → 깜빡임 예고 → 플레이어 쪽 순간이동 반복 (금색 인형)</summary>
            Blink
        }

        [Header("추적형 이동 패턴 (ChaseMover)")]
        public MovePattern movePattern = MovePattern.Chase;
        [Tooltip("패턴 사이에 평범하게 걷는 시간 (초)")]
        public float patternInterval = 2.5f;
        [Tooltip("태엽 감기: 멈춰서 떠는 시간 (초)")]
        public float windUpTime = 0.5f;
        [Tooltip("태엽 감기: 질주 시간 (초)")]
        public float sprintTime = 1f;
        [Tooltip("태엽 감기: 질주 속도 = moveSpeed × 이 값")]
        public float sprintMultiplier = 2f;
        [Tooltip("순간이동: 멈춰서 깜빡이는 예고 시간 (초)")]
        public float blinkWarnTime = 0.4f;
        [Tooltip("순간이동: 한 번에 이동하는 최대 바닥 거리")]
        public float blinkDistance = 2f;
        [Tooltip("순간이동: 플레이어와 최소한 이만큼 바닥 거리를 남긴다")]
        public float blinkKeepDistance = 1f;

        [Header("기습 돌진형 전용 (거리는 바닥 기준)")]
        public float detectRadius = 4f;
        public float popTime = 0.5f;
        public float aimTime = 0.4f;
        public float dashSpeed = 8f;
        public float dashTime = 0.5f;
        public float restTime = 1f;
        [Tooltip("휴식 전까지 연달아 하는 돌진 횟수 (보라 상자 3)")]
        [Min(1)] public int dashCount = 1;
        [Tooltip("연속 돌진 사이 재조준 시간 (초)")]
        public float chainAimTime = 0.15f;

        [Header("스폰")]
        [Tooltip("RoomController가 이 프리팹을 만들고 Init(this)한다")]
        public Enemy prefab;

        public enum ImpactMaterial { Generic, Wood, Spring, Cloth }

        [Header("표시")]
        public ImpactMaterial impactMaterial;
        public Color tint = Color.white;
        public SpriteAnimationSet spriteSet;
    }
}
