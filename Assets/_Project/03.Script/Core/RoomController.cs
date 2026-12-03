using System;
using System.Collections;
using System.Collections.Generic;
using NightmareTeddy.Combat;
using NightmareTeddy.Effects;
using NightmareTeddy.Enemies;
using NightmareTeddy.Player;
using NightmareTeddy.UI;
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
        [Tooltip("GameSession 방 번호. Castle에서 Stage 1~6, Boss는 7")]
        [SerializeField] private int roomIndex = 1;
        [SerializeField] private Wave[] waves;
        [SerializeField] private ExitDoor exitDoor;
        [SerializeField] private PlayerHealth player;

        [Header("타이밍 (문서 08 §6-4)")]
        [SerializeField] private float firstWaveDelay = 1f;
        [Tooltip("배너가 사라진 뒤 첫 웨이브까지의 추가 대기 시간")]
        [SerializeField, Min(0f)] private float extraFirstWaveDelay = 3f;
        [Tooltip("Stage 2부터 첫 웨이브의 추가 대기 시간에서 뺄 시간")]
        [SerializeField, Min(0f)] private float laterStageFirstWaveAdvance = 2f;
        [SerializeField] private float nextWaveDelay = 1f;
        [SerializeField] private float spawnStagger = 0.08f;
        [Tooltip("같은 지점에서 나오는 몬스터의 등장 연출 간격")]
        [SerializeField, Min(0f)] private float entranceStagger = 0.1f;
        [SerializeField, Min(1)] private int enemiesPerSpawn = 1;
        [SerializeField, Min(0.1f)] private float formationSpacing = 0.9f;
        [Tooltip("이 바닥 거리 안에 플레이어가 있으면 반대편 지점에 낸다")]
        [SerializeField] private float safeSpawnDistance = 3f;
        [SerializeField, Range(0.01f, 1f)] private float clearSlowScale = 0.09f;
        [SerializeField, Min(0f)] private float clearSlowTime = 0.85f;
        [Header("사망 연출 (문서 09 §7-4)")]
        [SerializeField, Range(0.01f, 1f)] private float deathSlowScale = 0.5f;
        [SerializeField, Min(0f)] private float deathSlowTime = 1f;
        [SerializeField, Min(0.1f)] private float deathCollectSpeed = 6f;
        [SerializeField, Min(0.1f)] private float deathCarrySpeed = 4.5f;

        public string RoomName => roomName;
        public int RoomIndex => roomIndex;
        public bool IsBossRoom => waves.Length == 0;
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
        /// <summary>문을 지난 뒤 페이드 아웃 전에 끼워 넣는 연출 (증강 카드 선택). 일반 Stage에서만 쓴다.</summary>
        public Func<IEnumerator> ExitInterlude { get; set; }
        /// <summary>이어진 맵(StageSequence)에서 다음 Stage로 걸어가는 전환. 없으면 다음 방 씬을 불러온다.</summary>
        public Action StageExit { get; set; }
        internal PlayerDeathSequence.Exit? DeathExit { get; set; }
        /// <summary>입장 직후 입력을 막은 채 끼워 넣는 연출 (Stage 1 독백). 끝나면 입력을 풀고 OnEntered를 부른다.</summary>
        public Func<IEnumerator> EntryInterlude { get; set; }
        /// <summary>입장 후 첫 웨이브까지 최소 대기 (중앙 지역 이름 배너가 사라질 때까지). firstWaveDelay와 큰 쪽을 쓴다.</summary>
        public float EntryHold { get; set; }
        /// <summary>첫 웨이브 대기가 끝난 뒤, 첫 웨이브 직전에 끼워 넣는 연출 (Stage 1 '온다...'). 끝나면 바로 첫 웨이브가 나온다.</summary>
        public Func<IEnumerator> PreWaveInterlude { get; set; }

        private readonly HashSet<Enemy> alive = new HashSet<Enemy>();
        private PlayerInputReader input;
        private PlayerArsenal gun;
        private PlayerVisual playerVisual;
        private CombatEffects combatEffects;
        private LayerMask spawnBlockers;
        private LayerMask wallMask;
        private Coroutine deathRoutine;
        private PlayerDeathSequence deathSequence;
        private bool stopped;
        private bool leaving;
        private bool continuesWithPlayer;
        private bool showingExitInterlude;
        private bool armLossHandled;
        private bool armRestorePending;
        private bool finalWaveSpawned;
        private bool ownsClearSlow;
        private float timeScaleBeforeClear;
        private double finalKillUntil;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerHealth>();
            input = player.GetComponent<PlayerInputReader>();
            gun = player.GetComponent<PlayerArsenal>();
            playerVisual = player.GetComponentInChildren<PlayerVisual>();
            combatEffects = player.GetComponent<CombatEffects>();
            spawnBlockers = LayerMask.GetMask("Wall", "Enemy");
            wallMask = LayerMask.GetMask("Wall");
        }

        private void OnEnable()
        {
            armLossHandled = player.HasLostArm;
            player.Died += OnPlayerDied;
            player.Damaged += OnPlayerDamaged;
            player.OnChanged += OnPlayerHealthChanged;
            if (exitDoor != null) exitDoor.Passed += OnDoorPassed;
        }

        private void OnDisable()
        {
            RestoreClearTimeScale();
            player.Died -= OnPlayerDied;
            player.Damaged -= OnPlayerDamaged;
            player.OnChanged -= OnPlayerHealthChanged;
            if (armRestorePending) ReleaseArmRestoration();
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
            if (!continuesWithPlayer)
            {
                player.Set(GameSession.Health);
                armLossHandled = player.HasLostArm;
                gun.Restore(GameSession.MagazineRounds, GameSession.WeaponSlot, GameSession.OwnedWeapons,
                    GameSession.MagazineUpgrades, GameSession.ReloadUpgrades);
            }
            StartCoroutine(Run());
        }

        private PlayerDeathSequence DeathSequence => deathSequence != null
            ? deathSequence : deathSequence = gameObject.AddComponent<PlayerDeathSequence>();

        internal void FadeDetachedArm(float alpha) => deathSequence?.FadeDetachedArm(alpha);

        internal void EnterWithCurrentPlayer()
        {
            continuesWithPlayer = true;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!leaving && !player.IsDead && input.Enabled)
                GameSession.PlayTime += Time.unscaledDeltaTime;
        }

        private IEnumerator Run()
        {
            if (!continuesWithPlayer) input.SetEnabled(false);
            // Stage 1 입장(독백·조작 연출 전)은 오르골 도입부만. 다른 Stage는 앞 Stage 곡이 작게 이어지고 있다.
            if (roomIndex == 1) GameAudio.PlayBgmIntro(Bgm.Area1);
            while (SceneFlow.IsBusy) yield return null; // 페이드 인이 끝나면 입력 허용
            if (stopped) yield break;
            if (EntryInterlude != null) yield return EntryInterlude();
            if (stopped) yield break;
            input.SetEnabled(true);
            // 지역 배너가 뜨는 순간 그 Stage 곡의 비트 구간(본편)이 원래 볼륨으로 들어간다.
            GameAudio.EnterStage(roomIndex);
            OnEntered?.Invoke();
            // The boss encounter starts independently of the ordinary waves.
            if (IsBossRoom) yield break;

            // 웨이브 1의 선발 상자는 배너 이후의 웨이브 대기 없이 입장과 함께 나온다.
            foreach (var e in waves[0].entries)
                if (e.mode == SpawnMode.Hidden) SpawnGroup(e);
            WaveIndex = 0;

            float extraDelay = roomIndex > 1
                ? Mathf.Max(0f, extraFirstWaveDelay - laterStageFirstWaveAdvance)
                : extraFirstWaveDelay;
            yield return new WaitForSeconds(Mathf.Max(firstWaveDelay, EntryHold) + extraDelay);
            if (PreWaveInterlude != null && !stopped) yield return PreWaveInterlude();

            for (int w = 0; w < waves.Length; w++)
            {
                if (stopped) yield break;
                WaveIndex = w;
                OnWaveStarted?.Invoke(w);
                GameAudio.Play(Sfx.WaveStart);
                var entries = waves[w].entries;
                int finalGroup = w == waves.Length - 1 ? Array.FindLastIndex(entries,
                    entry => (w != 0 || entry.mode != SpawnMode.Hidden) &&
                        entry.data != null && entry.data.prefab != null && entry.point != null) : -1;
                for (int i = 0; i < entries.Length; i++)
                {
                    var e = entries[i];
                    if (w == 0 && e.mode == SpawnMode.Hidden) continue; // 이미 배치함
                    if (stopped) yield break;
                    SpawnGroup(e);
                    if (i == finalGroup)
                    {
                        finalWaveSpawned = true;
                        break;
                    }
                    if (spawnStagger > 0f) yield return new WaitForSeconds(spawnStagger);
                }
                if (w == waves.Length - 1) finalWaveSpawned = true;
                while (alive.Count > 0 && !stopped) yield return null;
                if (stopped) yield break;
                if (w < waves.Length - 1) yield return new WaitForSeconds(nextWaveDelay);
            }

            if (!stopped) yield return Clear();
        }

        private void SpawnGroup(SpawnEntry entry)
        {
            if (entry.data == null || entry.data.prefab == null || entry.point == null) return;

            Vector2 center = transform.position;
            Vector2 pos = SafeAnchor(entry.point.position, entry.data.bodyRadius);

            Spawn(entry, pos, 0);
            Vector2 inward = (center - pos).normalized;
            if (inward == Vector2.zero) inward = Vector2.up;
            for (int i = 1; i < enemiesPerSpawn; i++)
                Spawn(entry, FindFormationPosition(pos, inward, entry.data.bodyRadius, i), i);
        }

        private Vector2 FindFormationPosition(Vector2 anchor, Vector2 inward, float radius, int index)
        {
            float side = index % 2 == 1 ? 1f : -1f;
            float spacing = formationSpacing * ((index + 1) / 2);
            Vector2 preferred = anchor + (Vector2)(Quaternion.Euler(0f, 0f, side * 65f) * inward) * spacing;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                Vector2 candidate = preferred + inward * (attempt * formationSpacing * 0.5f);
                if (IsSafeFromPlayer(candidate) && IsOpen(candidate, radius)) return candidate;
            }

            // 안전한 빈자리가 없으면 플레이어 가까이에 내지 않고 안전한 기준점에 겹쳐 낸다 (물리로 서로 밀려난다).
            return anchor;
        }

        /// <summary>
        /// 플레이어 반경(safeSpawnDistance, 바닥 거리) 밖의 스폰 기준점. 원래 지점 → 방 중심 반대편 →
        /// 플레이어에게서 바깥으로 밀어낸 지점(여러 방향) 순으로 방 안의 빈자리를 찾는다.
        /// </summary>
        private Vector2 SafeAnchor(Vector2 desired, float radius)
        {
            if (IsSafeFromPlayer(desired)) return desired;
            Vector2 center = transform.position;
            Vector2 mirrored = center - (desired - center); // 반대편 (−u, −v)
            if (IsSafeFromPlayer(mirrored) && IsInsideRoom(mirrored) && IsOpen(mirrored, radius)) return mirrored;

            Vector2 playerPos = player.transform.position;
            Vector2 away = Direction8.ToGround(desired - playerPos);
            if (away.sqrMagnitude < 0.0001f) away = Direction8.ToGround(center - playerPos);
            if (away.sqrMagnitude < 0.0001f) away = Vector2.right;
            away.Normalize();
            float distance = safeSpawnDistance + 0.5f;
            for (int i = 0; i < 16; i++)
            {
                // 0, +22.5, −22.5, +45, … 순으로 원래 방향에서 점점 벌어진다 (바닥 좌표 기준).
                float angle = (i + 1) / 2 * 22.5f * (i % 2 == 1 ? 1f : -1f);
                Vector2 ground = (Vector2)(Quaternion.Euler(0f, 0f, angle) * away) * distance;
                Vector2 candidate = playerPos + Direction8.ToScreen(ground);
                if (IsInsideRoom(candidate) && IsOpen(candidate, radius)) return candidate;
            }
            return mirrored;
        }

        private bool IsSafeFromPlayer(Vector2 position) =>
            Direction8.ToGround(position - (Vector2)player.transform.position).sqrMagnitude >= safeSpawnDistance * safeSpawnDistance;

        private bool IsOpen(Vector2 foot, float radius)
        {
            Vector2 center = foot + Vector2.up * (radius - 0.1f);
            if (Physics2D.OverlapCircle(center, radius + 0.04f, spawnBlockers) != null) return false;

            // 등장 중에는 충돌체가 꺼져 있으므로 편대의 자리를 따로 확인한다.
            foreach (var enemy in alive)
            {
                if (!enemy.IsSpawning || enemy.Body.simulated) continue;
                float otherRadius = enemy.Data.bodyRadius;
                Vector2 otherCenter = enemy.Body.position + Vector2.up * (otherRadius - 0.1f);
                float separation = radius + otherRadius + 0.04f;
                if ((center - otherCenter).sqrMagnitude < separation * separation) return false;
            }
            return true;
        }

        /// <summary>방 중심에서 그 지점까지 벽을 지나지 않으면 방 안이다.</summary>
        private bool IsInsideRoom(Vector2 position) =>
            Physics2D.Linecast(transform.position, position, wallMask).collider == null;

        private void Spawn(SpawnEntry entry, Vector2 pos, int formationIndex)
        {
            var enemy = Instantiate(entry.data.prefab, pos, Quaternion.identity, transform);
            enemy.Init(entry.data);
            enemy.SetTarget(player);

            bool animated = roomIndex >= 1 && roomIndex <= 6 &&
                enemy.PlayWaveEntrance(formationIndex * entranceStagger, combatEffects, Camera.main);
            var dasher = enemy.GetComponent<AmbushDasher>();
            if (dasher != null) dasher.SetStartHidden(!animated && entry.mode != SpawnMode.Popped);
            if (!animated && entry.mode == SpawnMode.Hidden) enemy.SkipSpawn();

            alive.Add(enemy);
            enemy.Damaged += OnEnemyDamaged;
            enemy.Died += OnEnemyDied;
            OnRemainingChanged?.Invoke(alive.Count);
        }

        /// <summary>
        /// 보스 소환 부하 (문서 07 §7-1·7-3). 피격·사망 연출은 일반 몬스터와 같고, 남은 적 수에는 넣지 않는다.
        /// 플레이어가 죽었으면 내지 않는다.
        /// </summary>
        public Enemy SpawnSummon(EnemyData data, Vector2 position, float warningTime)
        {
            if (stopped || player == null || player.IsDead || data == null || data.prefab == null) return null;
            var enemy = Instantiate(data.prefab, position, Quaternion.identity, transform);
            enemy.Init(data);
            enemy.SetTarget(player);
            enemy.PlayWaveEntrance(0f, combatEffects, Camera.main, warningTime, fromShadow: true);
            if (enemy.TryGetComponent<AmbushDasher>(out var dasher)) dasher.SetStartHidden(false);
            enemy.Damaged += OnEnemyDamaged;
            enemy.Died += OnSummonDied;
            return enemy;
        }

        private void OnSummonDied(Enemy e)
        {
            e.Damaged -= OnEnemyDamaged;
            e.Died -= OnSummonDied;
            combatEffects?.EnemyDeath(e);
        }

        private void OnEnemyDamaged(Enemy enemy, DamageInfo damage)
        {
            if (damage.SuppressImpactEffects && enemy.Health > 0f) return;
            Vector2 direction = Direction8.ToScreen(damage.KnockbackDirection).normalized;
            combatEffects?.Hit(enemy.transform.position, direction, enemy.Health <= 0f);
        }

        private void OnEnemyDied(Enemy e)
        {
            e.Damaged -= OnEnemyDamaged;
            e.Died -= OnEnemyDied;
            if (!alive.Remove(e)) return;
            bool finalKill = finalWaveSpawned && alive.Count == 0 && !stopped && !player.IsDead && clearSlowTime > 0f;
            if (finalKill) BeginFinalKill(e);
            combatEffects?.EnemyDeath(e, finalKill ? clearSlowTime : 0f);
            OnRemainingChanged?.Invoke(alive.Count);
        }

        private void BeginFinalKill(Enemy enemy)
        {
            finalKillUntil = Time.unscaledTimeAsDouble + clearSlowTime;
            timeScaleBeforeClear = Time.timeScale;
            ownsClearSlow = true;
            Time.timeScale = Mathf.Min(timeScaleBeforeClear, clearSlowScale);
            input.SetEnabled(false);
            GameAudio.Play(Sfx.LastKill);
            Vector2 focus = enemy.transform.position;
            if (enemy.GoreSprite != null) focus = enemy.GoreSprite.bounds.center;
            StageCameraBounds.ForCamera(Camera.main, player.transform)?.Focus(focus, clearSlowTime, 0.82f);
        }

        private void RestoreClearTimeScale()
        {
            if (!ownsClearSlow) return;
            ownsClearSlow = false;
            Time.timeScale = timeScaleBeforeClear;
        }

        private IEnumerator Clear()
        {
            Cleared = true;
            while (ownsClearSlow && Time.unscaledTimeAsDouble < finalKillUntil && !stopped) yield return null;
            RestoreClearTimeScale();
            if (stopped) yield break;
            if (!IsBossRoom)
            {
                GameAudio.Play(Sfx.StageClear);
                // 증강 선택 ~ 다음 Stage 배너까지 같은 곡을 작게 유지한다.
                GameAudio.DuckBgm();
            }
            OnRoomCleared?.Invoke();
            if (StageExit != null)
            {
                // Castle: 플레이어 위치와 상관없이 바로 증강 카드 → StageSequence가 대문을 열어 보여 준다
                if (leaving || player.IsDead) yield break;
                leaving = true;
                input.SetEnabled(false);
                yield return Leave();
            }
            else
            {
                input.SetEnabled(true);
                if (exitDoor != null) exitDoor.Open();
            }
        }

        /// <summary>피격 연출: 적→플레이어 방향으로 피·솜 분출, 화면 비네트.</summary>
        private void OnPlayerDamaged(Vector2 from)
        {
            Vector2 position = player.transform.position;
            combatEffects?.PlayerHit(position, position - from);
            if (!player.HasLostArm || armLossHandled) return;
            armLossHandled = true;
            DeathSequence.DropArm(player, wallMask, position - from);
        }

        private void OnPlayerHealthChanged(int current, int max)
        {
            if (player.HasLostArm || !armLossHandled) return;
            armLossHandled = false;
            deathSequence?.RemoveDetachedArm();
            if (showingExitInterlude)
            {
                armRestorePending = true;
                if (playerVisual != null) playerVisual.HoldArmRestoration = true;
            }
            else PlayArmRestoration();
        }

        private void ReleaseArmRestoration()
        {
            armRestorePending = false;
            if (playerVisual != null) playerVisual.HoldArmRestoration = false;
        }

        private void PlayArmRestoration()
        {
            ReleaseArmRestoration();
            combatEffects?.PlayerArmRestored(PlayerDeathSequence.LeftShoulder(player));
        }

        private void OnPlayerDied()
        {
            if (stopped) return;
            stopped = true;
            if (armRestorePending) ReleaseArmRestoration();
            RestoreClearTimeScale();
            input.SetEnabled(false);
            gun.ClearProjectiles();
            deathRoutine = StartCoroutine(RestartAfterDeath());
        }

        private IEnumerator RestartAfterDeath()
        {
            while (SceneFlow.IsBusy) yield return null;
            var sequence = DeathSequence;
            var deathExit = DeathExit;
            if (!deathExit.HasValue && exitDoor != null && exitDoor.isActiveAndEnabled)
            {
                Vector2 center = (exitDoor.transform.Find("Door") ?? exitDoor.transform).position;
                Vector2 outward = (center - (Vector2)transform.position).normalized;
                deathExit = new PlayerDeathSequence.Exit(center, outward, 0.5f, exitDoor.OpenForDeath);
            }

            Time.timeScale = deathSlowScale;
            combatEffects?.PlayerDeath();
            yield return sequence.Burst(player, wallMask, deathSlowTime);
            Time.timeScale = 1f;

            if (deathExit.HasValue)
                yield return sequence.Carry(GetComponentsInChildren<Enemy>(), deathExit.Value,
                    deathCollectSpeed, deathCarrySpeed);

            // 사망 파열음(PlayerDie)과 운반이 끝난 뒤, 검은 페이드 직전.
            GameAudio.Play(Sfx.GameOver);
            deathRoutine = null;
            ControlsTutorial.SkipBasicSteps();
            IntroMonologue.SkipOpening();
            GameSession.RestartAfterDeath();
            SceneFlow.Load(GameSession.CurrentRoomScene);
        }

        private void OnDoorPassed()
        {
            if (leaving || player.IsDead) return;
            leaving = true;
            input.SetEnabled(false);
            StartCoroutine(Leave());
        }

        /// <summary>증강 카드 선택 뒤 다음 Stage로 넘어간다. 새 씬을 로드할 때만 플레이어 상태를 저장한다.</summary>
        private IEnumerator Leave()
        {
            if (!IsBossRoom && ExitInterlude != null)
            {
                showingExitInterlude = true;
                yield return ExitInterlude();
                showingExitInterlude = false;
            }
            if (player.IsDead) yield break;
            if (armRestorePending)
            {
                if (player.HasLostArm) ReleaseArmRestoration();
                else
                {
                    PlayArmRestoration();
                    if (combatEffects != null)
                        yield return new WaitForSeconds(CombatEffects.ArmRestorationDuration);
                }
            }
            if (StageExit != null)
            {
                StageExit();
                yield break;
            }

            GameSession.Health = player.Current;
            GameSession.MagazineRounds = gun.SaveRounds();
            GameSession.WeaponSlot = gun.CurrentIndex;
            GameSession.OwnedWeapons = gun.SaveOwned();
            GameSession.MagazineUpgrades = gun.MagazineUpgrades;
            GameSession.ReloadUpgrades = gun.ReloadUpgrades;
            GameSession.RoomIndex = roomIndex + 1;
            SceneFlow.Load(GameSession.CurrentRoomScene);
        }
    }
}
