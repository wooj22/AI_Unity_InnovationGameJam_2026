using System;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>총 모양(그림)과 HUD 구분용.</summary>
    public enum WeaponKind { AssaultRifle, MachineGun, Shotgun, Bazooka }

    /// <summary>
    /// 무기 한 종류의 수치. 한 번 쏠 때 pellets발을 spreadAngle(바닥 기준 전체 각도) 안에 고르게 흩뿌린다.
    /// explosionRadius가 0보다 크면 탄이 처음 닿은 곳(또는 사거리 끝)에서 터져 범위 피해를 준다.
    /// </summary>
    [Serializable]
    public sealed class WeaponSpec
    {
        [SerializeField] private string label;
        [SerializeField] private WeaponKind kind;
        [SerializeField, Min(1)] private int damage;
        [SerializeField, Min(0.01f)] private float shotInterval;
        [SerializeField, Min(1)] private int pellets;
        [SerializeField, Range(0f, 90f)] private float spreadAngle;
        [SerializeField, Range(0f, 1f)] private float spreadJitter;
        [SerializeField, Min(0.1f)] private float groundRange;
        [SerializeField, Min(0.1f)] private float bulletSpeed;
        [SerializeField, Min(0.02f)] private float bulletSize;
        [SerializeField] private Color bulletColor;
        [SerializeField, Min(0f)] private float explosionRadius;
        [SerializeField, Min(0f)] private float explosionKnockback;
        [SerializeField, Range(0.1f, 1f)] private float moveMultiplier;
        [SerializeField, Min(0.1f)] private float kick;
        [SerializeField] private WeaponMagazine magazine;

        public string Label => label;
        public WeaponKind Kind => kind;
        public int Damage => damage;
        public float ShotInterval => shotInterval;
        public int Pellets => pellets;
        public float SpreadAngle => spreadAngle;
        public float SpreadJitter => spreadJitter;
        public float GroundRange => groundRange;
        public float BulletSpeed => bulletSpeed;
        public float BulletSize => bulletSize;
        public Color BulletColor => bulletColor;
        public float ExplosionRadius => explosionRadius;
        public float ExplosionKnockback => explosionKnockback;
        public bool Explodes => explosionRadius > 0f;
        /// <summary>총구 섬광·반동·화면 흔들림 배율.</summary>
        public float Kick => kick;
        public float MoveMultiplier => moveMultiplier;
        public WeaponMagazine Magazine => magazine;

        /// <summary>슬롯 1~4 기본 무기: AR, 기관총, 샷건, 바주카.</summary>
        public static WeaponSpec[] DefaultLoadout() => new[]
        {
            new WeaponSpec
            {
                label = "AR", kind = WeaponKind.AssaultRifle, damage = 3, shotInterval = 0.1f, pellets = 1,
                spreadAngle = 0f, spreadJitter = 0f, groundRange = 18f, bulletSpeed = 32f, bulletSize = 0.16f,
                bulletColor = new Color32(255, 236, 175, 255), moveMultiplier = 0.8f, kick = 1f,
                magazine = new WeaponMagazine(50, 1.5f)
            },
            new WeaponSpec
            {
                label = "MG", kind = WeaponKind.MachineGun, damage = 2, shotInterval = 0.09f, pellets = 3,
                spreadAngle = 16f, spreadJitter = 0.6f, groundRange = 16f, bulletSpeed = 28f, bulletSize = 0.13f,
                bulletColor = new Color32(255, 206, 93, 255), moveMultiplier = 0.65f, kick = 1.15f,
                magazine = new WeaponMagazine(100, 2.4f)
            },
            new WeaponSpec
            {
                label = "SG", kind = WeaponKind.Shotgun, damage = 4, shotInterval = 0.75f, pellets = 8,
                spreadAngle = 38f, spreadJitter = 0.8f, groundRange = 6f, bulletSpeed = 26f, bulletSize = 0.14f,
                bulletColor = new Color32(255, 150, 90, 255), moveMultiplier = 0.75f, kick = 2.2f,
                magazine = new WeaponMagazine(6, 1.8f)
            },
            new WeaponSpec
            {
                label = "BZ", kind = WeaponKind.Bazooka, damage = 14, shotInterval = 1f, pellets = 1,
                spreadAngle = 0f, spreadJitter = 0f, groundRange = 18f, bulletSpeed = 13f, bulletSize = 0.42f,
                bulletColor = new Color32(140, 255, 120, 255), explosionRadius = 2.4f, explosionKnockback = 0.8f,
                moveMultiplier = 0.6f, kick = 3f, magazine = new WeaponMagazine(3, 2.2f)
            },
        };
    }
}
