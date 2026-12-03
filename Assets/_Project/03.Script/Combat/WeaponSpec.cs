using System;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>총 모양(그림)과 HUD 구분용.</summary>
    public enum WeaponKind { AssaultRifle, MachineGun, Shotgun, Bazooka }

    /// <summary>탄 모양: 원형 탄 또는 진행 방향으로 길게 늘어난 레이저 줄기.</summary>
    public enum BulletShape { Round, Laser }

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
        [Tooltip("탄마다 속도를 ±이 비율만큼 흔든다. 산탄이 한 줄로 날아가지 않고 불규칙하게 흩어진다.")]
        [SerializeField, Range(0f, 0.9f)] private float pelletSpeedJitter;
        [Tooltip("탄마다 보이는 크기를 ±이 비율만큼 흔든다 (판정 크기는 그대로).")]
        [SerializeField, Range(0f, 0.9f)] private float pelletSizeJitter;
        [SerializeField, Min(0.1f)] private float groundRange;
        [SerializeField, Min(0.1f)] private float bulletSpeed;
        [SerializeField, Min(0.02f)] private float bulletSize;
        [SerializeField] private Color bulletColor;
        [SerializeField] private BulletShape bulletShape;
        [Tooltip("레이저 줄기 최대 길이 (화면 유닛). bulletSize는 판정 지름이고 레이저 두께는 그 절반.")]
        [SerializeField, Min(0f)] private float laserLength;
        [Tooltip("둥근 탄 뒤에 끌리는 꼬리 최대 길이 (화면 유닛). 0이면 꼬리 없음.")]
        [SerializeField, Min(0f)] private float trailLength;
        [Tooltip("쏠 때 플레이어를 조준 반대로 밀어내는 초기 속도 (유닛/초). 0이면 반동 없음.")]
        [SerializeField, Min(0f)] private float playerRecoil;
        [Tooltip("쏠 때 카메라가 잠깐 줌아웃했다가 돌아오는 정도 (0.08 = 화면 8% 넓어짐). 0이면 없음.")]
        [SerializeField, Range(0f, 0.5f)] private float zoomPunch;
        [SerializeField, Min(0.05f)] private float zoomPunchDuration = 0.3f;
        [SerializeField, Min(0f)] private float explosionRadius;
        [SerializeField, Min(0f)] private float explosionKnockback;
        [SerializeField, Range(0.1f, 1f)] private float moveMultiplier;
        [SerializeField, Min(0.1f)] private float kick;
        [SerializeField] private WeaponMagazine magazine;

        public string Label => kind == WeaponKind.MachineGun && label == "MG" ? "SMG" : label;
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
        public BulletShape BulletShape => bulletShape;
        public float LaserLength => laserLength;
        public float TrailLength => trailLength;
        public float PlayerRecoil => playerRecoil;
        public float PelletSpeedJitter => pelletSpeedJitter;
        public float PelletSizeJitter => pelletSizeJitter;
        public float ZoomPunch => zoomPunch;
        public float ZoomPunchDuration => zoomPunchDuration;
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
                magazine = new WeaponMagazine(50, 0.96f)
            },
            new WeaponSpec
            {
                label = "SMG", kind = WeaponKind.MachineGun, damage = 2, shotInterval = 0.09f, pellets = 3,
                spreadAngle = 16f, spreadJitter = 0.6f, groundRange = 16f, bulletSpeed = 28f, bulletSize = 0.13f,
                bulletColor = new Color32(255, 120, 70, 255), bulletShape = BulletShape.Laser, laserLength = 0.9f,
                moveMultiplier = 0.65f, kick = 1.15f,
                magazine = new WeaponMagazine(100, 1.536f)
            },
            new WeaponSpec
            {
                label = "SG", kind = WeaponKind.Shotgun, damage = 4, shotInterval = 0.75f, pellets = 12,
                spreadAngle = 38f, spreadJitter = 1f, pelletSpeedJitter = 0.35f, pelletSizeJitter = 0.45f,
                groundRange = 15f, bulletSpeed = 26f, bulletSize = 0.14f,
                bulletColor = new Color32(255, 150, 90, 255), trailLength = 1.1f, moveMultiplier = 0.75f, kick = 2.5f, playerRecoil = 14.5f,
                zoomPunch = 0.105f, zoomPunchDuration = 0.4f,
                magazine = new WeaponMagazine(6, 1.152f)
            },
            new WeaponSpec
            {
                label = "BZ", kind = WeaponKind.Bazooka, damage = 14, shotInterval = 1f, pellets = 1,
                spreadAngle = 0f, spreadJitter = 0f, groundRange = 18f, bulletSpeed = 13f, bulletSize = 0.42f,
                bulletColor = new Color32(140, 255, 120, 255), explosionRadius = 2.4f, explosionKnockback = 0.8f,
                moveMultiplier = 0.6f, kick = 3f, playerRecoil = 14f, zoomPunch = 0.1f, zoomPunchDuration = 0.4f, magazine = new WeaponMagazine(3, 1.408f)
            },
        };
    }
}
