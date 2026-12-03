using System;
using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>효과음 id. 파일 이름은 sfx_ + snake_case (예: ArFire → sfx_ar_fire).</summary>
    public enum Sfx
    {
        ArFire, MgFire, ShotgunFire, BazookaFire, Explosion,
        ReloadStart, ReloadComplete, DashRoll, PlayerHurt, PlayerDie,
        EnemyHit, GoreBurst, SoldierDie, BoxOpen, BoxDie, DollDie,
        BossAppear, BossSummon, BossPhase, BossDie,
        StageClear, GateOpen, CardPick, UiClick,
        // 새 id는 끝에만 붙인다 (SoundBank 에셋이 정수로 저장한다).
        CardAppear, CardFlip, CardHover,
        DialogueBlip, DialogueNext,
        BossSmokeOut, BossSmokeIn, CrownDrop, CageOpen, PortalOpen, ChildWake,
        WeaponSwitch, DryFire, BulletWall,
        RailDeploy, RailLoop, RailRetract, RailRam, RailReady,
        SoldierSpawn, BoxLand, DollSpawn,
        // 남은 사운드 (세션별 분담): 흐름·UI / 플레이어·무기 / 몬스터·보스·환경
        StageBanner, WaveStart, GameOver, UiMove, UiPause, TutorialPop, LastKill, LowHealth,
        ReloadInsert, ShotgunPump, Casing, Footstep, DashShoot,
        SoldierWindup, BoxDash, DollBlink, BossShadow, AmbCastle,
        GameStart, ShotgunHit,
        BossPhaseCharge, BossPhaseAftershock,
    }

    /// <summary>BGM id. 파일 이름은 bgm_ + snake_case. Area1 = Stage 1·2, Area2 = 3·4, Area3 = 5·6.</summary>
    public enum Bgm { None, Title, Area1, Area2, Area3, Boss, Ending }

    /// <summary>
    /// Resources/SoundBank 에셋 하나를 GameAudio가 읽는다.
    /// 메뉴 Nightmare Teddy/Audio/Build Sound Bank가 08.Audio의 파일을 이름으로 채운다 (볼륨 값은 유지).
    /// </summary>
    [CreateAssetMenu(menuName = "Nightmare Teddy/Sound Bank", fileName = "SoundBank")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public class SfxEntry
        {
            public Sfx id;
            public AudioClip clip;
            [Range(0f, 1.5f)] public float volume = 1f;
            [Tooltip("같은 소리를 다시 내기까지 최소 간격 (초). 연사·산탄이 겹쳐 터지지 않게")]
            public float minInterval = 0.03f;
            [Tooltip("재생마다 피치를 이 범위 안에서 흔든다")]
            public Vector2 pitch = new Vector2(0.95f, 1.05f);
            [Tooltip("앞에서 잘라 낼 시간 (초). 생성음 앞의 무음을 없앤다")]
            [Min(0f)] public float trimStart;
            [Tooltip("trimStart부터 쓸 길이 (초). 0이면 끝까지. 잘린 끝은 짧게 페이드한다")]
            [Min(0f)] public float trimLength;
        }

        [Serializable]
        public class BgmEntry
        {
            public Bgm id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("0보다 크면 [0, introEnd)초는 도입부(오르골만)로 따로 돈다. 본편에 들어가면 [introEnd, 끝)만 반복한다.")]
            public float introEnd;
        }

        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Range(0f, 1f)] public float bgmVolume = 0.45f;
        [Tooltip("증강 선택 ~ 다음 Stage 지역 배너까지 BGM 볼륨 배율")]
        [Range(0f, 1f)] public float duckVolume = 0.35f;
        [Tooltip("볼륨을 줄이고 되돌리는 시간 (초)")]
        public float duckTime = 0.6f;
        [Tooltip("BGM이 바뀔 때 페이드 시간 (초)")]
        public float bgmFade = 1f;
        public SfxEntry[] sfx = Array.Empty<SfxEntry>();
        public BgmEntry[] bgm = Array.Empty<BgmEntry>();

        public SfxEntry Find(Sfx id)
        {
            foreach (var e in sfx) if (e.id == id) return e;
            return null;
        }

        public BgmEntry Find(Bgm id)
        {
            foreach (var e in bgm) if (e.id == id) return e;
            return null;
        }
    }
}
