using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 씬 사이에 남는 값 (문서 09 §7-1). 방 입장 시 체력·배터리는 그대로, 다시 하기는 새 게임.
    /// 도메인 리로드가 꺼져 있으므로 플레이 시작마다 Started를 지워, 방 씬을 바로 재생하면 새 게임이 된다.
    /// </summary>
    public static class GameSession
    {
        public const int MaxHealth = 5;
        public const int StartBattery = 30;

        public static bool Started { get; private set; }
        public static int Health { get; set; } = MaxHealth;
        public static int Battery { get; set; } = StartBattery;
        public static int RoomIndex { get; set; } = 1;
        public static float PlayTime { get; set; }
        public static bool SawBatteryPickupHint { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Started = false;

        public static void NewGame()
        {
            Health = MaxHealth;
            Battery = StartBattery;
            RoomIndex = 1;
            PlayTime = 0f;
            SawBatteryPickupHint = false;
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
