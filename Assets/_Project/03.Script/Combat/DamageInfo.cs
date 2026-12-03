using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    public enum AttackKind { Slash, Finisher, Wing, Bullet, Explosion, Rail }

    /// <summary>
    /// 데미지 정보. 넉백은 바닥 기준이다: KnockbackDirection은 바닥 좌표 단위 벡터, KnockbackDistance는 바닥 거리.
    /// 화면에서 밀려날 변위는 KnockbackOffset (= ToScreen(방향 × 거리)).
    /// </summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly Vector2 KnockbackDirection;
        public readonly float KnockbackDistance;
        public readonly AttackKind Kind;
        public readonly WeaponKind? Weapon;
        public readonly Vector2? ImpactPoint;
        public readonly bool SuppressImpactEffects;

        public DamageInfo(int amount, Vector2 knockbackDirection, float knockbackDistance, AttackKind kind,
            WeaponKind? weapon = null, Vector2? impactPoint = null, bool suppressImpactEffects = false)
        {
            Amount = amount;
            KnockbackDirection = knockbackDirection;
            KnockbackDistance = knockbackDistance;
            Kind = kind;
            Weapon = weapon;
            ImpactPoint = impactPoint;
            SuppressImpactEffects = suppressImpactEffects;
        }

        /// <summary>화면(월드) 좌표에서의 넉백 변위.</summary>
        public Vector2 KnockbackOffset => Direction8.ToScreen(KnockbackDirection * KnockbackDistance);
    }
}
