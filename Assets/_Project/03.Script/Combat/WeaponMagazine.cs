using System;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    [Serializable]
    public sealed class WeaponMagazine
    {
        [SerializeField, Min(1)] private int capacity;
        [SerializeField, Min(0.01f)] private float reloadDuration;

        private float reloadRemaining;
        // 증강 보정. 직렬화하지 않는다 (PlayerArsenal이 방 입장마다 GameSession 값으로 다시 넣는다).
        private int bonusCapacity;
        private float reloadScale;

        /// <summary>증강 전 기본 탄창 크기.</summary>
        public int BaseCapacity => capacity;
        /// <summary>증강 전 기본 장전 시간.</summary>
        public float BaseReloadDuration => reloadDuration;
        public int Capacity => capacity + bonusCapacity;
        public float ReloadDuration => reloadDuration * (reloadScale > 0f ? reloadScale : 1f);
        public int Rounds { get; private set; }
        public float ReloadRemaining => reloadRemaining;
        public bool IsReloading => reloadRemaining > 0f;
        public bool CanFire => Rounds > 0 && !IsReloading;
        /// <summary>장전 진행도 0~1 (장전 중이 아니면 0). 재장전 애니메이션용.</summary>
        public float ReloadProgress => IsReloading ? 1f - reloadRemaining / ReloadDuration : 0f;
        public event Action Changed;

        public WeaponMagazine(int capacity, float reloadDuration)
        {
            this.capacity = capacity;
            this.reloadDuration = reloadDuration;
        }

        public void Reset(int? rounds = null)
        {
            reloadRemaining = 0f;
            Rounds = Mathf.Clamp(rounds ?? Capacity, 0, Capacity);
            Changed?.Invoke();
        }

        /// <summary>증강 보정 적용. 탄창이 늘어난 만큼 남은 탄도 더 채운다.</summary>
        public void SetUpgrades(int extraCapacity, float reloadMultiplier)
        {
            extraCapacity = Mathf.Max(0, extraCapacity);
            int gained = extraCapacity - bonusCapacity;
            bonusCapacity = extraCapacity;
            reloadScale = reloadMultiplier;
            Rounds = Mathf.Clamp(Rounds + Mathf.Max(0, gained), 0, Capacity);
            Changed?.Invoke();
        }

        public bool TrySpendRound()
        {
            if (!CanFire) return false;
            Rounds--;
            Changed?.Invoke();
            return true;
        }

        public bool TryStartReload()
        {
            if (IsReloading || Rounds == Capacity) return false;
            reloadRemaining = ReloadDuration;
            Changed?.Invoke();
            return true;
        }

        public bool Tick(float dt)
        {
            if (!IsReloading) return false;
            reloadRemaining = Mathf.Max(0f, reloadRemaining - dt);
            if (IsReloading) return false;
            Reset();
            return true;
        }

        public void CancelReload()
        {
            if (!IsReloading) return;
            reloadRemaining = 0f;
            Changed?.Invoke();
        }
    }
}
