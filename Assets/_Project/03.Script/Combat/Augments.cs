using System.Collections.Generic;
using NightmareTeddy.Core;
using NightmareTeddy.Player;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    public enum AugmentKind
    {
        NewWeapon, FasterReload, BiggerMagazine, RailMode,
        HigherDamage, FasterFire, LongerRange, FasterMovement, FasterDashRecovery, ExtraHealth
    }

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
    /// 미습득 무기와 레일 모드를 먼저 넣고 남은 자리는 서로 다른 강화로 채운다.
    /// </summary>
    public static class Augments
    {
        public const int OfferCount = 4;

        private static readonly AugmentKind[] UpgradeKinds =
        {
            AugmentKind.FasterReload, AugmentKind.BiggerMagazine, AugmentKind.HigherDamage,
            AugmentKind.FasterFire, AugmentKind.LongerRange, AugmentKind.FasterMovement,
            AugmentKind.FasterDashRecovery, AugmentKind.ExtraHealth,
        };

        public static AugmentCard[] Roll(PlayerArsenal arsenal)
        {
            var missing = new List<int>();
            for (int i = 0; i < arsenal.SlotCount; i++)
                if (!arsenal.IsOwned(i)) missing.Add(i);

            var cards = new AugmentCard[OfferCount];
            int next = 0;
            int weaponCount = missing.Count > 1 ? Random.Range(1, 3) : missing.Count;
            for (; next < weaponCount; next++)
            {
                int index = Random.Range(0, missing.Count);
                cards[next] = new AugmentCard(AugmentKind.NewWeapon, missing[index]);
                missing.RemoveAt(index);
            }

            // 레일 모드는 기존과 같은 네 번째 칸에 둔다.
            int upgradeEnd = GameSession.RailModeUnlocked ? OfferCount : OfferCount - 1;
            if (!GameSession.RailModeUnlocked)
                cards[OfferCount - 1] = new AugmentCard(AugmentKind.RailMode);

            var upgrades = new List<AugmentKind>(UpgradeKinds);
            for (; next < upgradeEnd; next++)
            {
                int index = Random.Range(0, upgrades.Count);
                cards[next] = new AugmentCard(upgrades[index]);
                upgrades.RemoveAt(index);
            }
            return cards;
        }

        public static void Apply(PlayerArsenal arsenal, PlayerHealth health, AugmentCard card)
        {
            switch (card.Kind)
            {
                case AugmentKind.NewWeapon: arsenal.Grant(card.Slot); break;
                case AugmentKind.FasterReload: arsenal.UpgradeReload(); break;
                case AugmentKind.BiggerMagazine: arsenal.UpgradeMagazine(); break;
                case AugmentKind.RailMode: GameSession.RailModeUnlocked = true; break;
                case AugmentKind.HigherDamage: GameSession.DamageUpgrades++; break;
                case AugmentKind.FasterFire: GameSession.FireRateUpgrades++; break;
                case AugmentKind.LongerRange: GameSession.RangeUpgrades++; break;
                case AugmentKind.FasterMovement: GameSession.MovementUpgrades++; break;
                case AugmentKind.FasterDashRecovery: GameSession.DashCooldownUpgrades++; break;
                case AugmentKind.ExtraHealth: health.UpgradeMaxHealth(); break;
            }
        }
    }
}
