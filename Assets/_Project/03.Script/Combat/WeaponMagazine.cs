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

        public int Capacity => capacity;
        public int Rounds { get; private set; }
        public bool IsReloading => reloadRemaining > 0f;
        public bool CanFire => Rounds > 0 && !IsReloading;
        /// <summary>장전 진행도 0~1 (장전 중이 아니면 0). 재장전 애니메이션용.</summary>
        public float ReloadProgress => IsReloading ? 1f - reloadRemaining / reloadDuration : 0f;
        public event Action Changed;

        public WeaponMagazine(int capacity, float reloadDuration)
        {
            this.capacity = capacity;
            this.reloadDuration = reloadDuration;
        }

        public void Reset(int? rounds = null)
        {
            reloadRemaining = 0f;
            Rounds = Mathf.Clamp(rounds ?? capacity, 0, capacity);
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
            if (IsReloading || Rounds == capacity) return false;
            reloadRemaining = reloadDuration;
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
