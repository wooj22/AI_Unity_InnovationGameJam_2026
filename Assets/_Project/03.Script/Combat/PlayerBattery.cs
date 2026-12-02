using System;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>
    /// 전기톱 배터리 (문서 05 §7-1). 정수, 10 단위로만 증감한다.
    /// 시작값은 인스펙터 값(새 게임 30). 씬 사이 유지(GameSession)는 방 진행 작업에서 연결한다.
    /// </summary>
    public class PlayerBattery : MonoBehaviour
    {
        [SerializeField] private int max = 100;
        [SerializeField] private int startValue = 30;

        public int Current { get; private set; }
        public int Max => max;

        /// <summary>(Current, Max). HUD BatteryGauge가 구독.</summary>
        public event Action<int, int> OnChanged;
        /// <summary>배터리 부족 연출 (게이지 빨간 깜빡임 2번 + sfx_battery_empty).</summary>
        public event Action OnEmptyAttempt;
        public event Action OnPickedUp;

        private void Awake() => Current = Mathf.Clamp(startValue, 0, max);

        public bool CanAfford(int cost) => Current >= cost;

        /// <summary>부족하면 false + OnEmptyAttempt. 충분하면 빼고 true.</summary>
        public bool TryConsume(int cost)
        {
            if (!CanAfford(cost))
            {
                OnEmptyAttempt?.Invoke();
                return false;
            }
            Current -= cost;
            OnChanged?.Invoke(Current, max);
            return true;
        }

        /// <summary>Max까지만 더하고 실제로 더한 양을 돌려준다.</summary>
        public int Add(int amount)
        {
            int added = Mathf.Clamp(amount, 0, max - Current);
            if (added == 0) return 0;
            Current += added;
            OnChanged?.Invoke(Current, max);
            return added;
        }

        public void Collect(int amount)
        {
            if (Add(amount) > 0) OnPickedUp?.Invoke();
        }

        /// <summary>값을 직접 지정 (새 게임, 씬 진입 시 GameSession 값).</summary>
        public void Set(int value)
        {
            Current = Mathf.Clamp(value, 0, max);
            OnChanged?.Invoke(Current, max);
        }

        /// <summary>우클릭을 눌렀는데 부족할 때 소모 없이 부족 연출만.</summary>
        public void ReportEmpty() => OnEmptyAttempt?.Invoke();
    }
}
