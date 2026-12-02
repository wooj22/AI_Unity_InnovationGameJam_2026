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

        [Header("기습 돌진형 전용 (거리는 바닥 기준)")]
        public float detectRadius = 4f;
        public float popTime = 0.5f;
        public float aimTime = 0.4f;
        public float dashSpeed = 8f;
        public float dashTime = 0.5f;
        public float restTime = 1f;

        [Header("스폰")]
        [Tooltip("RoomController가 이 프리팹을 만들고 Init(this)한다")]
        public Enemy prefab;

        [Header("표시")]
        public Color tint = Color.white;
        public SpriteAnimationSet spriteSet;
    }
}
