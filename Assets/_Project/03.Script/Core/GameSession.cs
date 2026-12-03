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
        public static int DamageUpgrades { get; set; }
        public static int FireRateUpgrades { get; set; }
        public static int RangeUpgrades { get; set; }
        public static int MovementUpgrades { get; set; }
        public static int DashCooldownUpgrades { get; set; }
        public static int MaxHealthUpgrades { get; set; }
        public static bool RailModeUnlocked { get; set; }
        public static int RoomIndex { get; set; } = 1;
        public static float PlayTime { get; set; }
        private static bool deathRestart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Started = false;
            RailModeUnlocked = false;
            deathRestart = false;
        }

        public static void NewGame()
        {
            deathRestart = false;
            Health = MaxHealth;
            MagazineRounds = null;
            WeaponSlot = 0;
            OwnedWeapons = null;
            MagazineUpgrades = 0;
            ReloadUpgrades = 0;
            DamageUpgrades = 0;
            FireRateUpgrades = 0;
            RangeUpgrades = 0;
            MovementUpgrades = 0;
            DashCooldownUpgrades = 0;
            MaxHealthUpgrades = 0;
            RailModeUnlocked = false;
            RoomIndex = 1;
            PlayTime = 0f;
            Started = true;
        }

        internal static void RestartAfterDeath()
        {
            NewGame();
            deathRestart = true;
        }

        internal static bool ConsumeDeathRestart()
        {
            bool restart = deathRestart;
            deathRestart = false;
            return restart;
        }

        /// <summary>타이틀을 거치지 않고 방 씬을 바로 재생했을 때(테스트): 새 게임 + 그 방 번호.</summary>
        public static void EnsureStarted(int roomIndex)
        {
            if (Started) return;
            NewGame();
            RoomIndex = roomIndex;
        }

        /// <summary>Stage 1~6·Boss는 모두 한 씬(Castle)에 이어져 있다. Castle은 항상 Stage 1부터 시작한다.</summary>
        public static string RoomScene(int index) => index is >= 1 and <= 7 ? "Castle" : TitleScene;

        public const string TitleScene = "Title";

        /// <summary>아이 구출(게임 클리어). 진행 기록을 비워, 타이틀에서 이어지는 값이 남지 않게 한다.</summary>
        public static void CompleteGame()
        {
            PlayerPrefs.SetInt(EndingSeenKey, 1);
            PlayerPrefs.Save();
            NewGame();
            Started = false;
        }

        public static string CurrentRoomScene => RoomScene(RoomIndex);

        private const string EndingSeenKey = "NightmareTeddy.EndingSeen";
        /// <summary>엔딩을 한 번이라도 봤는지 (실행을 넘어 저장). 타이틀의 테디가 악몽 색으로 바뀐다.</summary>
        public static bool EndingSeen => PlayerPrefs.GetInt(EndingSeenKey, 0) != 0;

        /// <summary>타이틀의 악몽 감염 리셋: 엔딩 기록을 지운다.</summary>
        public static void ResetEndingSeen()
        {
            PlayerPrefs.DeleteKey(EndingSeenKey);
            PlayerPrefs.Save();
        }
    }
}
