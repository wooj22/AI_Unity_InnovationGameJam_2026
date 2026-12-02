using System;
using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 테스트용 치트 모드 (P 키). 켜져 있으면 플레이어 체력이 닳지 않고 4종 무기를 모두 쓸 수 있다.
    /// 씬을 넘어가도 유지되며, 실제 소지 무기·증강 기록은 건드리지 않는다.
    /// </summary>
    public static class CheatMode
    {
        public static bool Enabled { get; private set; }

        public static event Action Changed;

        public static void Toggle()
        {
            Enabled = !Enabled;
            Changed?.Invoke();
        }

        // 도메인 리로드를 끈 에디터 설정에서도 플레이마다 꺼진 상태로 시작한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Enabled = false;
            Changed = null;
        }
    }
}
