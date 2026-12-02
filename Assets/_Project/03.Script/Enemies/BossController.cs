using System;
using System.Collections;
using System.Collections.Generic;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using NightmareTeddy.Player;
using NightmareTeddy.UI;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    /// <summary>
    /// 보스: 악몽의 장난감 왕 (문서 07 §7). 몸통 데미지 + 일정 시간마다 부하 소환, 체력 50% 이하에서 간격·속도 강화.
    /// Enemy를 쓰지 않는 독립 컴포넌트(IDamageable). 기관총 레이가 맞도록 루트는 Enemy 레이어 + 몸 원 충돌체.
    /// 몸통 데미지는 자식 Contact 트리거(EnemyContact 레이어) 콜백이 Rigidbody 루트로 전달되는 것을 받는다.
    /// 보스와 소환 부하는 RoomController 남은 적 수에 들어가지 않는다. 클리어는 여기서 처리한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class BossController : MonoBehaviour, IDamageable
    {
        public enum State { Waiting, Intro, Chase, Summon, Dying, Dead }

        [Serializable]
        public class SummonGroup
        {
            public EnemyData data;
            public int count = 1;
            [Tooltip("깜짝 상자를 튀어나온 상태로 낸다")]
            public bool popped;
        }

        [Serializable]
        public class SummonRound
        {
            public SummonGroup[] groups;
        }

        [SerializeField] private EnemyData data;
        [SerializeField] private string bossName = "악몽의 장난감 왕";
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private RoomController room;
        [SerializeField] private RoomHud hud;
        [SerializeField] private Transform[] summonPoints;
        [SerializeField] private SummonRound[] rounds;

        [Header("타이밍 (문서 07 §7-2·7-3)")]
        [SerializeField] private float introTime = 1.5f;
        [SerializeField] private float repathInterval = 0.25f;
        [SerializeField] private float firstSummonDelay = 3f;
        [SerializeField] private float summonInterval = 8f;
        [SerializeField] private float summonCast = 1f;
        [SerializeField] private int maxMinions = 8;

        [Header("후반 (§7-4)")]
        [SerializeField, Range(0f, 1f)] private float phase2Ratio = 0.5f;
        [SerializeField] private float phase2Speed = 1.5f;
        [SerializeField] private float phase2Interval = 5f;

        [Header("처치 (§7-5)")]
        [SerializeField] private float deathSlowScale = 0.3f;
        [SerializeField] private float deathSlowTime = 1.5f;
        [SerializeField] private float clearDelay = 2f;
        [SerializeField] private float endingFade = 1f;

        [Header("표시")]
        [SerializeField] private Color baseColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        [SerializeField] private float hitFlashTime = 0.08f;
        [SerializeField] private float phaseFlashTime = 0.3f;

        public State Current { get; private set; } = State.Waiting;
        public float Health { get; private set; }
        public float MaxHealth => data != null ? data.maxHealth : 1f;
        public bool InPhase2 { get; private set; }
        public int RoundIndex { get; private set; }
        public int MinionCount => minions.Count;
        public float SummonTimer => summonLeft;
        public Dir8 Facing { get; private set; } = Dir8.SE;

        public event Action<string> OnIntroStart;
        public event Action<float, float> OnHealthChanged;
        public event Action OnPhase2;
        public event Action OnDefeated;

        private readonly HashSet<Enemy> minions = new HashSet<Enemy>();
        private Rigidbody2D body;
        private PlayerHealth player;
        private CombatEffects effects;
        private float stateTime, repathLeft, summonLeft, flashLeft;
        private Color flashColor;
        private Vector2 moveDir;
        private float animTime;

        private float Speed => InPhase2 ? phase2Speed : data.moveSpeed;
        private float Interval => InPhase2 ? phase2Interval : summonInterval;
        private bool ContactActive => Current == State.Chase || Current == State.Summon;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            DropShadow.Ensure(gameObject, spriteRenderer);
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            if (data != null) body.mass = data.mass;
            if (room == null) room = FindAnyObjectByType<RoomController>();
            if (hud == null && room != null) hud = room.GetComponent<RoomHud>();
            Health = MaxHealth;

            player = room != null && room.Player != null ? room.Player : FindAnyObjectByType<PlayerHealth>();
            if (player != null) effects = player.GetComponent<CombatEffects>();
            // 페이드 인이 끝나 입력이 열리는 순간. RoomController.Start에서 바로 올 수 있으므로 Awake에서 구독.
            if (room != null) room.OnEntered += BeginIntro;
        }

        private void OnDestroy()
        {
            if (room != null) room.OnEntered -= BeginIntro;
        }

        /// <summary>보스 HUD는 RoomHud가 Start에서 만들므로 인트로 시점에 묶는다.</summary>
        private void BindHud()
        {
            var bar = hud != null ? hud.BossBar : null;
            if (bar == null) return;
            OnIntroStart += bar.Show;
            OnHealthChanged += bar.SetHealth;
            OnPhase2 += bar.FlashPhase;
            OnDefeated += bar.Hide;
        }

        public void BeginIntro()
        {
            if (Current != State.Waiting) return;
            BindHud();
            SetState(State.Intro);
            OnIntroStart?.Invoke(bossName);
            OnHealthChanged?.Invoke(Health, MaxHealth);
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        /// <summary>테스트에서 직접 부를 수 있게 분리.</summary>
        public void Step(float dt)
        {
            stateTime += dt;
            UpdateVisual(dt);

            bool playerAlive = player != null && !player.IsDead;
            switch (Current)
            {
                case State.Intro:
                    body.linearVelocity = Vector2.zero;
                    if (stateTime >= introTime)
                    {
                        summonLeft = firstSummonDelay;
                        SetState(State.Chase);
                    }
                    break;

                case State.Chase:
                    if (!playerAlive) { body.linearVelocity = Vector2.zero; break; }
                    repathLeft -= dt;
                    if (repathLeft <= 0f)
                    {
                        repathLeft += repathInterval;
                        Vector2 toPlayer = (Vector2)player.transform.position - body.position;
                        moveDir = Direction8.SnapWorld(toPlayer);
                        Facing = Direction8.ToFacing(moveDir, Facing);
                    }
                    body.linearVelocity = moveDir * Speed;

                    summonLeft -= dt;
                    if (summonLeft <= 0f)
                    {
                        PruneMinions();
                        if (minions.Count >= maxMinions) summonLeft = Interval; // 건너뛰기, 회차 유지
                        else SetState(State.Summon);
                    }
                    break;

                case State.Summon:
                    body.linearVelocity = Vector2.zero;
                    if (stateTime >= summonCast)
                    {
                        if (playerAlive) SummonRoundNow();
                        summonLeft = Interval;
                        SetState(State.Chase);
                    }
                    break;

                default:
                    body.linearVelocity = Vector2.zero;
                    break;
            }
        }

        private void SetState(State next)
        {
            Current = next;
            stateTime = 0f;
            animTime = 0f;
            // TODO D-11: Summon 진입 시 sfx_boss_summon
        }

        private void SummonRoundNow()
        {
            if (rounds == null || rounds.Length == 0 || room == null) return;
            var round = rounds[RoundIndex % rounds.Length];
            RoundIndex++;

            // 플레이어에게서 바닥 거리가 먼 지점부터
            var points = new List<Transform>();
            foreach (var p in summonPoints) if (p != null) points.Add(p);
            if (points.Count == 0) return;
            Vector2 playerPos = player.transform.position;
            points.Sort((a, b) =>
                Direction8.ToGround((Vector2)b.position - playerPos).sqrMagnitude
                    .CompareTo(Direction8.ToGround((Vector2)a.position - playerPos).sqrMagnitude));

            int slot = 0;
            foreach (var g in round.groups)
            {
                if (g.data == null) continue;
                for (int i = 0; i < g.count; i++)
                {
                    var enemy = room.SpawnSummon(g.data, points[slot % points.Count].position, g.popped);
                    slot++;
                    if (enemy == null) continue;
                    minions.Add(enemy);
                    enemy.Died += OnMinionDied;
                }
            }
        }

        private void OnMinionDied(Enemy e)
        {
            e.Died -= OnMinionDied;
            minions.Remove(e);
        }

        private void PruneMinions() => minions.RemoveWhere(e => e == null || e.IsDead);

        // ---- IDamageable ----
        public void TakeDamage(DamageInfo info)
        {
            if (Current == State.Waiting || Current == State.Intro || Current == State.Dying || Current == State.Dead) return;
            Health = Mathf.Max(0f, Health - info.Amount);
            Flash(Color.white, hitFlashTime);
            OnHealthChanged?.Invoke(Health, MaxHealth);

            Vector2 dir = Direction8.ToScreen(info.KnockbackDirection).normalized;
            effects?.Hit(transform.position, dir, false);

            if (Health <= 0f) { StartCoroutine(Die()); return; }

            if (!InPhase2 && Health <= MaxHealth * phase2Ratio)
            {
                InPhase2 = true;
                if (summonLeft > phase2Interval) summonLeft = phase2Interval;
                Flash(new Color(1f, 0.35f, 0.35f, 1f), phaseFlashTime);
                effects?.Hit(transform.position, Vector2.up, true); // 강한 흔들림 (Kill 우선순위)
                OnPhase2?.Invoke();
            }
        }

        private IEnumerator Die()
        {
            SetState(State.Dying);
            body.linearVelocity = Vector2.zero;
            if (player != null)
            {
                player.GrantInvulnerability(999f);
                var input = player.GetComponent<PlayerInputReader>();
                if (input != null) input.SetEnabled(false);
            }

            Flash(Color.white, 0.2f);
            Time.timeScale = deathSlowScale;

            // 살아 있는 부하 동시 처치 (드랍 없음)
            PruneMinions();
            foreach (var m in new List<Enemy>(minions))
            {
                var drop = m.GetComponent<EnemyBatteryDrop>();
                if (drop != null) drop.enabled = false;
                m.SkipSpawn();
                m.TakeDamage(new DamageInfo(99999, Vector2.zero, 0f, AttackKind.Bullet));
            }

            yield return new WaitForSecondsRealtime(deathSlowTime);
            Time.timeScale = 1f;

            effects?.Death(transform.position, true); // 큰 폭발 (플레이어 규모 분출)
            effects?.Hit(transform.position, Vector2.up, true);
            // TODO D-10/D-11: 왕관 스프라이트 떨굼, sfx_boss_die
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            Current = State.Dead;
            OnDefeated?.Invoke();

            yield return new WaitForSecondsRealtime(clearDelay);
            // 종료 화면은 기획 중 (CLAUDE.md). Ending 씬이 빌드에 없으면 SceneFlow가 경고만 한다.
            SceneFlow.Load(GameSession.RoomScene(5), SceneFlow.FadeColor.White, endingFade);
        }

        // ---- 몸통 데미지: 자식 Contact 트리거 콜백이 Rigidbody 루트로 온다 ----
        private void OnTriggerStay2D(Collider2D other) => TryContact(other);
        private void OnTriggerEnter2D(Collider2D other) => TryContact(other);

        private void TryContact(Collider2D other)
        {
            if (!ContactActive || data == null) return;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health != null) health.TakeDamage(data.contactDamage, transform.position);
        }

        // ---- 표시: Anim_Boss (walk / summon / dead), SE·NE + 반전 ----
        private void Flash(Color color, float time)
        {
            flashColor = color;
            flashLeft = Mathf.Max(flashLeft, time);
        }

        private void UpdateVisual(float dt)
        {
            if (spriteRenderer == null) return;
            animTime += dt;
            if (flashLeft > 0f) flashLeft -= dt;
            spriteRenderer.color = flashLeft > 0f ? flashColor : baseColor;

            var set = data != null ? data.spriteSet : null;
            if (set == null) return;
            string clipName = Current == State.Summon ? "summon" : Current >= State.Dying ? "dead" : "walk";
            var clip = set.Find(clipName);
            if (clip == null) return;
            Dir8 dir = Direction8.ToSpriteDir(Facing, out bool flip);
            var frames = clip.Frames(dir);
            if (frames == null || frames.Length == 0) return;
            bool moving = Current == State.Chase && body.linearVelocity.sqrMagnitude > 0.001f;
            int frame = clip.fps <= 0f ? 0 : Mathf.FloorToInt(animTime * clip.fps);
            if (Current == State.Intro || (Current == State.Chase && !moving)) frame = 0;
            frame = clip.loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1);
            spriteRenderer.sprite = frames[frame];
            spriteRenderer.flipX = flip;
        }
    }
}
