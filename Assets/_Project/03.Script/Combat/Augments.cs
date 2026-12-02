using System.Collections.Generic;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    public enum AugmentKind { NewWeapon, FasterReload, BiggerMagazine }

    /// <summary>증강 카드 한 장. NewWeapon이면 Slot에 얻을 무기 슬롯 번호(0부터)가 들어 있다.</summary>
    public readonly struct AugmentCard
    {
        public readonly AugmentKind Kind;
        public readonly int Slot;

        public AugmentCard(AugmentKind kind, int slot = -1)
        {
            Kind = kind;
            Slot = slot;
        }
    }

    /// <summary>
    /// 스테이지 클리어 보상 카드 3장: [무기 추가] [재장전 시간 줄이기] [탄창 늘리기].
    /// 무기 추가는 아직 없는 무기 중 하나. 모든 무기를 가졌으면 그 자리에 나머지 둘 중 하나가 중복으로 나온다.
    /// </summary>
    public static class Augments
    {
        public static AugmentCard[] Roll(PlayerArsenal arsenal)
        {
            var missing = new List<int>();
            for (int i = 0; i < arsenal.SlotCount; i++)
                if (!arsenal.IsOwned(i)) missing.Add(i);

            var first = missing.Count > 0
                ? new AugmentCard(AugmentKind.NewWeapon, missing[Random.Range(0, missing.Count)])
                : new AugmentCard(Random.value < 0.5f ? AugmentKind.FasterReload : AugmentKind.BiggerMagazine);
            return new[]
            {
                first,
                new AugmentCard(AugmentKind.FasterReload),
                new AugmentCard(AugmentKind.BiggerMagazine),
            };
        }

        public static void Apply(PlayerArsenal arsenal, AugmentCard card)
        {
            switch (card.Kind)
            {
                case AugmentKind.NewWeapon: arsenal.Grant(card.Slot); break;
                case AugmentKind.FasterReload: arsenal.UpgradeReload(); break;
                case AugmentKind.BiggerMagazine: arsenal.UpgradeMagazine(); break;
            }
        }
    }
}
