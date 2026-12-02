using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 씬 사이에 남는 값 (문서 09 §7-1). 방 입장 시 체력과 탄수는 그대로, 다시 하기는 새 게임.
    /// 도메인 리로드가 꺼져 있으므로 플레이 시작마다 Started를 지워, 방 씬을 바로 재생하면 새 게임이 된다.
    /// </summary>
    public static class GameSession
    {
        public const int MaxHealth = 5;

        public static bool Started { get; private set; }
        public static int Health { get; set; } = MaxHealth;
        /// <summary>무기 슬롯별 남은 탄수. null이면 모두 가득.</summary>
        public static int[] MagazineRounds { get; set; }
        public static int WeaponSlot { get; set; }
        /// <summary>소지한 무기 슬롯. null이면 AR만 (새 게임).</summary>
        public static bool[] OwnedWeapons { get; set; }
        /// <summary>증강 카드로 받은 탄창 늘리기 / 재장전 시간 줄이기 횟수.</summary>
        public static int MagazineUpgrades { get; set; }
        public static int ReloadUpgrades { get; set; }
        public static int RoomIndex { get; set; } = 1;
        public static float PlayTime { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Started = false;

        public static void NewGame()
        {
            Health = MaxHealth;
            MagazineRounds = null;
            WeaponSlot = 0;
            OwnedWeapons = null;
            MagazineUpgrades = 0;
            ReloadUpgrades = 0;
            RoomIndex = 1;
            PlayTime = 0f;
            Started = true;
        }

        /// <summary>타이틀을 거치지 않고 방 씬을 바로 재생했을 때(테스트): 새 게임 + 그 방 번호.</summary>
        public static void EnsureStarted(int roomIndex)
        {
            if (Started) return;
            NewGame();
            RoomIndex = roomIndex;
        }

        public static string RoomScene(int index) => index switch
        {
            1 => "Room1_Entrance",
            2 => "Room2_Hall",
            3 => "Room3_Tower",
            4 => "Room4_Boss",
            _ => "Ending",
        };

        public static string CurrentRoomScene => RoomScene(RoomIndex);
    }
}
