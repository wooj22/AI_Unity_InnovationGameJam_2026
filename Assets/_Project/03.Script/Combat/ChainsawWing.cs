using System.Collections.Generic;
using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>
    /// 차징 찌르기의 윙 횟수와 포획(꼬치) 관리 (문서 04 §6-4, 15).
    /// Strike: 직사각형 안 적을 가까운 순으로 포획(최대 4, 보스·죽은 적 제외) → 포획된 적 + 범위 안 나머지 적에게 데미지 1회
    /// → 죽은 적은 목록에서 뺀다. 포획된 적은 pullTime 동안 자기 자리로 끌려오고, 이후 매 물리 프레임 자리에 고정된다.
    /// 시퀀스를 나갈 때 ReleaseAll.
    /// </summary>
    public class ChainsawWing : MonoBehaviour
    {
        [SerializeField] private ChainsawHitbox hitbox;

        private class Captured
        {
            public ICapturable target;
            public Vector2 pullFrom;
            public float pullElapsed;
        }

        private readonly List<Captured> captured = new List<Captured>(8);
        private readonly List<Collider2D> hits = new List<Collider2D>(16);
        private readonly HashSet<IDamageable> struck = new HashSet<IDamageable>();
        private Dir8 facing = Dir8.SE;

        public int WingCount { get; private set; }
        public int CapturedCount => captured.Count;
        private ChainsawData Data => hitbox.Data;

        /// <summary>차징 진입 시 0으로.</summary>
        public void ResetCount() => WingCount = 0;

        public bool CanWingAgain(PlayerBattery battery) =>
            WingCount < Data.maxWings && battery.CanAfford(Data.batteryCost);

        /// <summary>윙 1회 (배터리 소모 뒤 호출). 맞힌 대상 수를 돌려준다.</summary>
        public int Strike(Dir8 wingFacing)
        {
            facing = wingFacing;
            WingCount++;
            PruneDead();

            // 포획: 범위 안 적 중 아직 안 잡힌 적을 가까운 순으로
            hitbox.QueryWing(facing, hits);
            Vector2 g0 = Direction8.ToGround(transform.position);
            hits.Sort((a, b) =>
                (Direction8.ToGround(a.transform.position) - g0).sqrMagnitude
                    .CompareTo((Direction8.ToGround(b.transform.position) - g0).sqrMagnitude));
            foreach (var c in hits)
            {
                if (captured.Count >= Data.maxCaptured) break;
                var cap = c.GetComponentInParent<ICapturable>();
                if (cap == null || !cap.CanBeCaptured || IsCaptured(cap)) continue;
                cap.BeginCapture();
                captured.Add(new Captured { target = cap, pullFrom = cap.Transform.position });
            }
            SortByDistance();

            // 데미지: 포획된 적 전부 + 범위 안 나머지 (보스, 4 초과분). 넉백 0.
            struck.Clear();
            var info = new DamageInfo(Data.wingDamage, Direction8.ToGroundVector(facing), 0f, AttackKind.Wing);
            foreach (var cap in captured)
                if (cap.target is IDamageable d && struck.Add(d)) d.TakeDamage(info);
            foreach (var c in hits)
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d != null && struck.Add(d)) d.TakeDamage(info);
            }

            PruneDead(); // 죽음 처리 우선
            return struck.Count;
        }

        /// <summary>시퀀스 종료(Idle·Hurt·Dash·Dead): 살아 있는 포획 대상을 Facing 방향으로 넉백 + 경직.</summary>
        public void ReleaseAll()
        {
            Vector2 dir = Direction8.ToGroundVector(facing);
            foreach (var cap in captured)
                if (IsAlive(cap.target)) cap.target.EndCapture(dir, Data.releaseKnockback, Data.releaseStun);
            captured.Clear();
        }

        /// <summary>i번째 꼬치 자리 (화면 좌표). 바닥 좌표에서 플레이어 + Facing × (firstSlot + spacing × i).</summary>
        public Vector2 SlotPosition(int i) =>
            HitQuery.PointAhead(transform.position, Direction8.ToGroundVector(facing), Data.firstSlot + Data.slotSpacing * i);

        private void FixedUpdate() => Pin(Time.fixedDeltaTime);

        /// <summary>끌어오기 보간 후 자리 고정. (테스트에서도 직접 부른다)</summary>
        public void Pin(float dt)
        {
            if (captured.Count == 0) return;
            PruneDead();
            for (int i = 0; i < captured.Count; i++)
            {
                var cap = captured[i];
                Vector2 slot = SlotPosition(i);
                cap.pullElapsed += dt;
                float t = Data.pullTime <= 0f ? 1f : Mathf.Clamp01(cap.pullElapsed / Data.pullTime);
                cap.target.SetCapturedPosition(Vector2.Lerp(cap.pullFrom, slot, t));
            }
        }

        private bool IsCaptured(ICapturable target)
        {
            foreach (var c in captured) if (c.target == target) return true;
            return false;
        }

        private void SortByDistance()
        {
            Vector2 g0 = Direction8.ToGround(transform.position);
            captured.Sort((a, b) =>
                (Direction8.ToGround(a.target.Transform.position) - g0).sqrMagnitude
                    .CompareTo((Direction8.ToGround(b.target.Transform.position) - g0).sqrMagnitude));
        }

        private void PruneDead() => captured.RemoveAll(c => !IsAlive(c.target));

        // 파괴된 MonoBehaviour는 인터페이스로 들고 있어도 Unity null 비교가 필요하다.
        private static bool IsAlive(ICapturable target) =>
            target is Object o ? o != null && target.CanBeCaptured : target != null && target.CanBeCaptured;
    }
}
