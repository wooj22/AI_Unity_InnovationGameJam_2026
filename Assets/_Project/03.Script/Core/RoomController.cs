using System;
using System.Collections;
using System.Collections.Generic;
using NightmareTeddy.Combat;
using NightmareTeddy.Effects;
using NightmareTeddy.Enemies;
using NightmareTeddy.Player;
using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 방 진행 (문서 08 §6-4, 09 §7-1). 웨이브를 차례로 내고, 남은 수가 0이면 다음 웨이브,
    /// 마지막 웨이브를 다 잡으면 방 클리어(슬로모션 + 문 열림). 문을 지나면 GameSession에 저장하고 다음 방.
    /// 이 오브젝트는 방 중심(월드 0,0)에 둔다 — 스폰 반대편 지점 계산의 기준.
    /// </summary>
    public class RoomController : MonoBehaviour
    {
        public enum SpawnMode { Normal, Hidden, Popped }

        [Serializable]
        public class SpawnEntry
        {
            public EnemyData data;
            public Transform point;
            public SpawnMode mode;
        }

        [Serializable]
        public class Wave
        {
            public SpawnEntry[] entries;
        }

        [SerializeField] private string roomName = "1. 성문 입구";
        [Tooltip("1~4. 방 씬을 바로 재생했을 때 GameSession 방 번호")]
        [SerializeField] private int roomIndex = 1;
        [SerializeField] private Wave[] waves;
        [SerializeField] private ExitDoor exitDoor;
        [SerializeField] private PlayerHealth player;

        [Header("타이밍 (문서 08 §6-4)")]
        [SerializeField] private float firstWaveDelay = 1f;
        [SerializeField] private float nextWaveDelay = 1f;
        [SerializeField] private float spawnStagger = 0.08f;
        [Tooltip("이 바닥 거리 안에 플레이어가 있으면 반대편 지점에 낸다")]
        [SerializeField] private float safeSpawnDistance = 3f;
        [SerializeField] private float clearSlowScale = 0.3f;
        [SerializeField] private float clearSlowTime = 0.4f;
        [Header("사망 연출 (문서 09 §7-4)")]
        [SerializeField, Range(0.01f, 1f)] private float deathSlowScale = 0.5f;
        [SerializeField, Min(0f)] private float deathSlowTime = 1f;

        public string RoomName => roomName;
        public int RoomIndex => roomIndex;
        public PlayerHealth Player => player;
        public int WaveIndex { get; private set; } = -1;
        public int Remaining => alive.Count;
        public bool Cleared { get; private set; }

        /// <summary>HUD 남은 적.</summary>
        public event Action<int> OnRemainingChanged;
        /// <summary>웨이브 번호(0부터) 스폰 시작. 방 1 조작 안내가 구독.</summary>
        public event Action<int> OnWaveStarted;
        public event Action OnEntered;
        public event Action OnRoomCleared;

        private readonly HashSet<Enemy> alive = new HashSet<Enemy>();
        private PlayerInputReader input;
        private CombatEffects combatEffects;
        private Coroutine deathRoutine;
        private bool stopped;
        private bool leaving;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerHealth>();
            input = player.GetComponent<PlayerInputReader>();
            combatEffects = player.GetComponent<CombatEffects>();
        }

        private void OnEnable()
        {
            player.Died += OnPlayerDied;
            if (exitDoor != null) exitDoor.Passed += OnDoorPassed;
        }

        private void OnDisable()
        {
            player.Died -= OnPlayerDied;
            if (exitDoor != null) exitDoor.Passed -= OnDoorPassed;
            if (deathRoutine != null)
            {
                StopCoroutine(deathRoutine);
                deathRoutine = null;
                Time.timeScale = 1f;
            }
        }

        private void Start()
        {
            GameSession.EnsureStarted(roomIndex);
            GameSession.RoomIndex = roomIndex;
            player.Set(GameSession.Health);
            StartCoroutine(Run());
        }

        private void Update()
        {
            if (!leaving && !player.IsDead && input.Enabled)
                GameSession.PlayTime += Time.unscaledDeltaTime;
        }

        private IEnumerator Run()
        {
            input.SetEnabled(false);
            while (SceneFlow.IsBusy) yield return null; // 페이드 인이 끝나면 입력 허용
            if (stopped) yield break;
            input.SetEnabled(true);
            OnEntered?.Invoke();
            // The boss encounter starts independently of the ordinary waves.
            if (waves.Length == 0) yield break;

            // 웨이브 1의 숨은 상자는 등장 연출 없이 미리 배치
            foreach (var e in waves[0].entries)
                if (e.mode == SpawnMode.Hidden) Spawn(e);
            WaveIndex = 0;

            yield return new WaitForSeconds(firstWaveDelay);

            for (int w = 0; w < waves.Length; w++)
            {
                if (stopped) yield break;
                WaveIndex = w;
                OnWaveStarted?.Invoke(w);
                foreach (var e in waves[w].entries)
                {
                    if (w == 0 && e.mode == SpawnMode.Hidden) continue; // 이미 배치함
                    if (stopped) yield break;
                    Spawn(e);
                    if (spawnStagger > 0f) yield return new WaitForSeconds(spawnStagger);
                }
                while (alive.Count > 0 && !stopped) yield return null;
                if (stopped) yield break;
                if (w < waves.Length - 1) yield return new WaitForSeconds(nextWaveDelay);
            }

            if (!stopped) yield return Clear();
        }

        private void Spawn(SpawnEntry entry)
        {
            if (entry.data == null || entry.data.prefab == null || entry.point == null) return;

            Vector2 pos = entry.point.position;
            Vector2 center = transform.position;
            float dist = Direction8.ToGround((Vector2)player.transform.position - pos).magnitude;
            if (dist < safeSpawnDistance) pos = center - (pos - center); // 반대편 (−u, −v)

            var enemy = Instantiate(entry.data.prefab, pos, Quaternion.identity);
            enemy.Init(entry.data);
            enemy.SetTarget(player);

            var dasher = enemy.GetComponent<AmbushDasher>();
            if (dasher != null) dasher.SetStartHidden(entry.mode != SpawnMode.Popped);
            if (entry.mode == SpawnMode.Hidden) enemy.SkipSpawn();

            alive.Add(enemy);
            enemy.Damaged += OnEnemyDamaged;
            enemy.Died += OnEnemyDied;
            OnRemainingChanged?.Invoke(alive.Count);
        }

        private void OnEnemyDamaged(Enemy enemy, DamageInfo damage)
        {
            if (enemy.Health <= 0f) return;
            Vector2 direction = Direction8.ToScreen(damage.KnockbackDirection).normalized;
            combatEffects?.Hit(enemy.transform.position, direction);
        }

        private void OnEnemyDied(Enemy e)
        {
            e.Damaged -= OnEnemyDamaged;
            e.Died -= OnEnemyDied;
            combatEffects?.Death(e.transform.position, false);
            if (alive.Remove(e)) OnRemainingChanged?.Invoke(alive.Count);
        }

        private IEnumerator Clear()
        {
            Cleared = true;
            Time.timeScale = clearSlowScale;
            yield return new WaitForSecondsRealtime(clearSlowTime);
            if (stopped) yield break;
            Time.timeScale = 1f;
            OnRoomCleared?.Invoke();
            if (exitDoor != null) exitDoor.Open();
        }

        private void OnPlayerDied()
        {
            if (stopped) return;
            stopped = true;
            input.SetEnabled(false);
            deathRoutine = StartCoroutine(RestartAfterDeath());
        }

        private IEnumerator RestartAfterDeath()
        {
            while (SceneFlow.IsBusy) yield return null;
            Time.timeScale = deathSlowScale;
            combatEffects?.Death(player.transform.position, true);
            yield return new WaitForSecondsRealtime(deathSlowTime);
            Time.timeScale = 1f;
            deathRoutine = null;

            GameSession.NewGame();
            SceneFlow.Load(GameSession.CurrentRoomScene);
        }

        private void OnDoorPassed()
        {
            if (leaving || player.IsDead) return;
            leaving = true;
            input.SetEnabled(false);
            GameSession.Health = player.Current;
            GameSession.RoomIndex = roomIndex + 1;
            SceneFlow.Load(GameSession.CurrentRoomScene);
        }
    }
}
