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
    /// 보스: 악몽의 장난감 왕. 몸통 데미지와 체력 페이즈별 부하 소환.
    /// Enemy를 쓰지 않는 독립 컴포넌트(IDamageable). 기관총 레이가 맞도록 루트는 Enemy 레이어 + 몸 원 충돌체.
    /// 몸통 데미지는 자식 Contact 트리거(EnemyContact 레이어)에서 받는다.
    /// 보스와 소환 부하는 RoomController 남은 적 수에 들어가지 않는다. 클리어는 여기서 처리한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class BossController : MonoBehaviour, IDamageable
    {
        public enum State { Waiting, Intro, Chase, Summon, Dying, Dead, Teleport, PhaseTransition }

        [Serializable]
        public class SummonGroup
        {
            public EnemyData data;
            public int count = 1;
        }

        [Serializable]
        private sealed class StaffTipTrack
        {
            public Vector2[] tips;
        }

        private const float SummonRelease = 0.54f;
        private const int StaffDirections = 8;

        [SerializeField] private EnemyData data;
        [SerializeField] private string bossName = "악몽의 장난감 왕";
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private RoomController room;
        [SerializeField] private BossRescue rescue;
        [SerializeField] private RoomHud hud;
        [SerializeField] private Transform[] summonPoints;
        [SerializeField, Min(0.1f)] private float railFootRadius = 0.8f;

        [Header("타이밍 (문서 07 §7-2·7-3)")]
        [SerializeField] private float introTime = 1.5f;
        [SerializeField] private float repathInterval = 0.25f;
        [SerializeField] private float firstSummonDelay = 2f;
        [SerializeField] private float summonCast = 1f;
        [SerializeField] private int maxMinions = 8;

        [Header("부하 소환")]
        [SerializeField, Min(0.1f)] private float summonWarningTime = 0.65f;
        [SerializeField, Min(0f)] private float summonPlayerClearance = 3f;
        [SerializeField, Min(0.1f)] private float summonPreferredRange = 7f;

        [Header("1페이즈")]
        [SerializeField, Min(0.1f)] private float summonInterval = 4f;
        [SerializeField] private SummonGroup[] phase1Groups;

        [Header("2페이즈")]
        [SerializeField, Range(0f, 1f)] private float phase2Ratio = 2f / 3f;
        [SerializeField, Min(0.1f)] private float phase2Interval = 3f;
        [SerializeField] private SummonGroup[] phase2Groups;
        [SerializeField] private float phase2Speed = 1.5f;

        [Header("3페이즈")]
        [SerializeField, Range(0f, 1f)] private float phase3Ratio = 1f / 3f;
        [SerializeField, Min(0.1f)] private float phase3Interval = 2.5f;
        [SerializeField] private SummonGroup[] phase3Groups;

        [Header("연기 순간이동")]
        [SerializeField, Min(0.1f)] private float teleportInterval = 9f;
        [SerializeField, Min(0.1f)] private float teleportDissolveTime = 0.55f;
        [SerializeField, Min(0.1f)] private float teleportTravelTime = 0.36f;
        [SerializeField, Min(0.1f)] private float teleportReformTime = 0.68f;
        [SerializeField, Min(0f)] private float teleportPlayerClearance = 4f;
        [Tooltip("복원 연출이 플레이어 화면에 들어오도록 우선 탐색할 바닥 거리")]
        [SerializeField, Min(0.1f)] private float teleportPreferredRange = 6.5f;
        [SerializeField, Min(0.1f)] private float teleportMinDistance = 5f;

        [Header("처치 (§7-5)")]
        [SerializeField] private float deathSlowScale = 0.3f;
        [SerializeField] private float deathSlowTime = 1.5f;
        [SerializeField, Min(0.1f)] private float deathDuration = 2.6f;
        [SerializeField] private AudioClip deathSound;
        [SerializeField] private float clearDelay = 2f;
        [SerializeField] private float endingFade = 1f;

        [Header("받는 피해")]
        [Tooltip("보스가 바주카(폭발)에 받는 피해 배율. 일반 몬스터에는 적용하지 않는다")]
        [SerializeField, Min(0f)] private float bazookaDamageMultiplier = 3f;

        [Header("표시")]
        [SerializeField] private Color baseColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.3f, 0.3f, 1f);
        [SerializeField] private float hitFlashTime = 0.08f;
        [SerializeField, Min(0f)] private float hitBloodInterval = 0.075f;

        [Header("페이즈 전환 연출")]
        [SerializeField, Min(0.1f)] private float phaseCameraIn = 0.55f;
        [SerializeField, Range(0.1f, 1f)] private float phaseCameraZoom = 0.65f;
        [SerializeField, Min(0.1f)] private float phaseChargeTime = 1.45f;
        [SerializeField, Min(0.1f)] private float phaseImpactHold = 1.35f;
        [SerializeField, Min(0.1f)] private float phaseCameraOut = 0.65f;
        [SerializeField, Min(0.1f)] private float phase2WaveRadius = 5f;
        [Tooltip("포효 때 몸이 떨리는 최대 폭(유닛)")]
        [SerializeField, Min(0f)] private float phaseRoarTremble = 0.07f;
        [SerializeField] private Color phaseRageColor = new Color(1f, 0.42f, 0.36f, 1f);

        [Header("레일 밀림")]
        [SerializeField, Min(0f)] private float railPushSpeed = 1.4f;
        [Tooltip("마지막 레일 타격 뒤 밀림·피격 자세를 유지하는 시간")]
        [SerializeField, Min(0.02f)] private float railPushHold = 0.12f;
        [Tooltip("stagger 클립이 없을 때 대신 멈춰 보일 dead 클립 위치(0~1)")]
        [SerializeField, Range(0f, 1f)] private float railHitPose = 0.15f;
        [SerializeField, Min(0.02f)] private float railBloodInterval = 0.06f;
        [SerializeField, Min(0.05f)] private float phaseSeepInterval = 0.24f;

        public State Current { get; private set; } = State.Waiting;
        public float Health { get; private set; }
        public float MaxHealth => data != null ? data.maxHealth : 1f;
        public int Phase { get; private set; } = 1;
        public int RoundIndex { get; private set; }
        public int MinionCount => minions.Count;
        public float SummonTimer => summonLeft;
        public Dir8 Facing { get; private set; } = Dir8.SE;

        public event Action<string> OnIntroStart;
        public event Action<float, float> OnHealthChanged;
        public event Action OnPhaseChanged;
        public event Action OnDefeated;

        private readonly HashSet<Enemy> minions = new HashSet<Enemy>();
        private readonly List<Vector2> summonPositions = new List<Vector2>();
        private readonly List<(EnemyData data, Vector2 point, BossPatternEffects.Smoke cloud)> pendingSummons = new();
        private BossPatternEffects.Smoke summonCharge;
        private Vector2[] staffTips;
        private Vector2 summonOrigin;
        private bool summonReleased;
        private Rigidbody2D body;
        private CircleCollider2D bodyCollider;
        private CircleCollider2D railFeet;
        private bool railBlocking;
        private DropShadow shadow;
        private BossArena arena;
        private BossPatternEffects.Smoke smoke;
        private BossDefeatEffects deathEffects;
        private Coroutine deathRoutine;
        private float timeScaleBeforeDeath;
        private bool ownsSlowMotion;
        private Coroutine phaseRoutine;
        private CameraIntroFocus phaseCamera;
        private PlayerInputReader phaseInput;
        private bool phaseInputWasEnabled;
        private float timeScaleBeforePhase;
        private Transform phaseSprite;
        private Vector3 phaseSpriteScale, phaseSpritePos;
        private PlayerHealth player;
        private CombatEffects effects;
        private float stateTime, repathLeft, summonLeft, teleportLeft, flashLeft;
        private bool introFramed, destinationMarked;
        private bool talking;
        private SpriteRenderer crackOverlay;
        private MaterialPropertyBlock crackProperties;
        private float nextHitBloodAt;
        private float seepAt;
        private Vector2 teleportOrigin, teleportDestination;
        private Color flashColor;
        private float flashDuration;
        private Vector2 moveDir;
        private float animTime;
        private Vector2 railPush;
        private float railPushLeft;

        private bool Enraged => Phase >= 2;
        private float Speed => Enraged ? phase2Speed : data.moveSpeed;
        private float Interval => Phase switch { 3 => phase3Interval, 2 => phase2Interval, _ => summonInterval };
        private bool ContactActive => Current == State.Chase || Current == State.Summon;
        private float SummonProgress => Mathf.Clamp01(stateTime / Mathf.Max(0.01f, summonCast));
        internal CircleCollider2D RailFeet => railFeet;
        internal Vector2 RailFootCenter => body.position;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CircleCollider2D>();
            if (spriteRenderer != null)
            {
                spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
                spriteRenderer.sortingOrder = ActorDepth.OrderAt(transform.position.y);
            }
            var feet = new GameObject("Boss rail feet") { layer = LayerMask.NameToLayer("BossRailFeet") };
            feet.transform.SetParent(transform, false);
            railFeet = feet.AddComponent<CircleCollider2D>();
            railFeet.radius = railFootRadius;
            railFeet.includeLayers = LayerMask.GetMask("Player");
            railFeet.excludeLayers = ~railFeet.includeLayers.value;
            railFeet.layerOverridePriority = 10;
            railFeet.enabled = false;
            shadow = DropShadow.Ensure(gameObject, spriteRenderer);
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            if (data != null) body.mass = data.mass;
            if (room == null) room = FindAnyObjectByType<RoomController>();
            if (hud == null && room != null) hud = room.GetComponent<RoomHud>();
            Health = MaxHealth;
            var tipTrack = Resources.Load<TextAsset>("ToyKingStaffTips");
            if (tipTrack != null) staffTips = JsonUtility.FromJson<StaffTipTrack>(tipTrack.text)?.tips;

            player = room != null && room.Player != null ? room.Player : FindAnyObjectByType<PlayerHealth>();
            if (player != null) effects = player.GetComponent<CombatEffects>();
            // 페이드 인이 끝나 입력이 열리는 순간. RoomController.Start에서 바로 올 수 있으므로 Awake에서 구독.
            if (room != null) room.OnEntered += BeginIntro;
        }

        private void OnDestroy()
        {
            if (room != null) room.OnEntered -= BeginIntro;
        }

        private void OnDisable()
        {
            if (phaseRoutine != null)
            {
                StopCoroutine(phaseRoutine);
                FinishPhaseTransition();
            }
            if (crackOverlay != null) crackOverlay.enabled = false;
            ClearSummon();
            if (smoke != null) FinishTeleport();
            if (deathRoutine != null) StopCoroutine(deathRoutine);
            deathRoutine = null;
            deathEffects?.Finish(false);
            deathEffects = null;
            RestoreDeathTimeScale();
        }

        /// <summary>보스 HUD는 RoomHud가 Start에서 만들므로 인트로 시점에 묶는다.</summary>
        private void BindHud()
        {
            var bar = hud != null ? hud.BossBar : null;
            if (bar == null) return;
            OnIntroStart += bar.Show;
            OnHealthChanged += bar.SetHealth;
            OnPhaseChanged += () => bar.FlashPhase(Phase, phaseImpactHold + phaseCameraOut + 0.25f);
            OnDefeated += bar.Hide;
        }

        public void BeginIntro()
        {
            if (Current != State.Waiting) return;
            var stage = room != null ? room.transform.parent : transform.parent;
            var walls = stage != null ? stage.Find("Room_Diamond")?.GetComponent<EdgeCollider2D>() : null;
            if (walls == null)
            {
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    if (root.TryGetComponent(out walls) && walls.gameObject.layer == LayerMask.NameToLayer("Wall")) break;
                    walls = null;
                }
            }
            if (walls != null) arena = new BossArena(walls);
            BindHud();
            SetState(State.Intro);
            GameAudio.Play(Sfx.BossAppear);
            GameAudio.PlayBgm(Bgm.Boss);
            if (player != null) FaceMovement((Vector2)player.transform.position - body.position);
            OnIntroStart?.Invoke(bossName);
            OnHealthChanged?.Invoke(Health, MaxHealth);
            if (hud != null) StartCoroutine(Talk());
        }

        /// <summary>등장 연출 동안 입력을 막고, 이어서 테디와 대화를 주고받은 뒤에야 추격(보스전)을 시작한다.</summary>
        private IEnumerator Talk()
        {
            talking = true;
            // 초상화는 등장 연출이 끝난 시점의 스프라이트를 쓰도록 hud가 대화 직전에 읽는다.
            yield return hud.PlayBossTalk(transform, spriteRenderer, introTime);
            talking = false;
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        private void LateUpdate()
        {
            if (spriteRenderer != null) spriteRenderer.sortingOrder = ActorDepth.OrderAt(transform.position.y);
            if (Current == State.Summon) DrawSummon();
            if (!Enraged || Current is State.Dying or State.Dead) return;
            if (effects == null || spriteRenderer == null || Current != State.Chase ||
                body.linearVelocity.sqrMagnitude < 0.1f || Time.time < seepAt) return;
            seepAt = Time.time + phaseSeepInterval;
            effects.BossSeep(new Vector2(spriteRenderer.bounds.center.x, spriteRenderer.bounds.center.y), body.position);
        }

        private void DrawBossSurface(ref SpriteRenderer overlay, ref MaterialPropertyBlock properties,
            string label, GoreVisual visual, float progress, int order, float pulse = 0f)
        {
            if (spriteRenderer == null || spriteRenderer.sprite == null) return;
            if (overlay == null)
            {
                var material = Resources.Load<Material>("CombatGore");
                if (material == null) return;
                overlay = new GameObject(label).AddComponent<SpriteRenderer>();
                overlay.transform.SetParent(spriteRenderer.transform, false);
                overlay.sharedMaterial = material;
                properties = new MaterialPropertyBlock();
            }
            overlay.enabled = spriteRenderer.enabled && spriteRenderer.color.a > 0.01f;
            if (!overlay.enabled) return;
            overlay.sprite = spriteRenderer.sprite;
            overlay.flipX = spriteRenderer.flipX;
            overlay.flipY = spriteRenderer.flipY;
            overlay.sortingLayerID = spriteRenderer.sortingLayerID;
            overlay.sortingOrder = spriteRenderer.sortingOrder + order;
            overlay.color = new Color(1f, 1f, 1f, spriteRenderer.color.a);
            GoreSurface.Draw(overlay, properties, visual, progress, default, pulse: pulse);
        }

        /// <summary>테스트에서 직접 부를 수 있게 분리.</summary>
        public void Step(float dt)
        {
            if (Current is State.Dying or State.Dead or State.PhaseTransition) return;
            stateTime += dt;
            UpdateVisual(dt);

            bool playerAlive = player != null && !player.IsDead;
            switch (Current)
            {
                case State.Intro:
                    body.linearVelocity = Vector2.zero;
                    if (!introFramed && playerAlive && StageCameraBounds.ForCamera(Camera.main, player.transform) is { } framing)
                    {
                        introFramed = true;
                        Vector2 frameCenter = Vector2.Lerp(player.transform.position, body.position, 0.5f) + Vector2.up * 0.65f;
                        framing.Focus(frameCenter, Mathf.Max(0.15f, introTime - stateTime), 1f);
                        CameraZoomPunch.Play(0.09f, Mathf.Max(0.15f, introTime - stateTime));
                    }
                    if (stateTime >= introTime && !talking)
                    {
                        summonLeft = firstSummonDelay;
                        teleportLeft = teleportInterval;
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
                        FaceMovement(moveDir);
                    }
                    body.linearVelocity = moveDir * Speed;

                    summonLeft -= dt;
                    teleportLeft -= dt;
                    if (summonLeft <= 0f)
                    {
                        PruneMinions();
                        if (minions.Count >= maxMinions) summonLeft = Interval; // 건너뛰기, 회차 유지
                        else SetState(State.Summon);
                    }
                    if (Current == State.Chase && teleportLeft <= 0f) BeginTeleport();
                    break;

                case State.Summon:
                    body.linearVelocity = Vector2.zero;
                    teleportLeft -= dt;
                    if (playerAlive && !summonReleased && SummonProgress >= SummonRelease) ReleaseSummon();
                    if (!playerAlive || SummonProgress >= 1f)
                    {
                        if (playerAlive) SummonRoundNow();
                        summonLeft = Interval;
                        SetState(State.Chase);
                    }
                    break;

                case State.Teleport:
                    UpdateTeleport(dt);
                    break;

                default:
                    body.linearVelocity = Vector2.zero;
                    break;
            }

            if (railPushLeft <= 0f) return;
            railPushLeft -= dt;
            if (ContactActive) body.linearVelocity = railPush;
        }

        private void SetState(State next)
        {
            if (Current == State.Summon) ClearSummon();
            Current = next;
            stateTime = 0f;
            animTime = 0f;
            railFeet.enabled = railBlocking && ContactActive;
            if (next == State.Summon)
            {
                summonCharge = new BossPatternEffects.Smoke(transform, summoning: true);
                GameAudio.Play(Sfx.BossSummon);
            }
        }

        internal void SetRailBlocking(bool value)
        {
            railBlocking = value;
            railFeet.enabled = railBlocking && ContactActive;
        }

        private void ReleaseSummon()
        {
            summonReleased = true;
            summonOrigin = StaffTip(SummonProgress);
            var groups = Phase switch { 3 => phase3Groups, 2 => phase2Groups, _ => phase1Groups };
            if (groups == null || groups.Length == 0 || room == null || arena == null) return;
            // Rotate priority when there are too few free slots for all groups.
            int firstGroup = RoundIndex++ % groups.Length;

            Vector2 playerPos = player.transform.position;
            ReserveSpawningMinions();
            int slots = maxMinions - minions.Count;
            for (int groupIndex = 0; groupIndex < groups.Length && pendingSummons.Count < slots; groupIndex++)
            {
                var group = groups[(firstGroup + groupIndex) % groups.Length];
                if (group?.data == null) continue;
                float radius = group.data.bodyRadius;
                Vector2 centerOffset = Vector2.up * (radius - 0.1f);
                for (int i = 0; i < group.count && pendingSummons.Count < slots; i++)
                {
                    if (!arena.TryFind(playerPos, summonPlayerClearance, centerOffset, radius, default, 0f,
                            summonPositions, summonPoints, out Vector2 point, summonPreferredRange) &&
                        !arena.TryFind(playerPos, summonPlayerClearance, centerOffset, radius, default, 0f,
                            summonPositions, summonPoints, out point)) break;
                    summonPositions.Add(point);
                    pendingSummons.Add((group.data, point, new BossPatternEffects.Smoke(transform, summoning: true)));
                }
            }
        }

        private Vector2 StaffTip(float progress)
        {
            if (spriteRenderer == null) return body.position + Vector2.up;
            if (staffTips == null || staffTips.Length < StaffDirections)
                return new Vector2(spriteRenderer.bounds.center.x, spriteRenderer.bounds.max.y);
            int frames = staffTips.Length / StaffDirections;
            int frame = Mathf.Min(Mathf.FloorToInt(progress * frames), frames - 1);
            Vector2 tip = staffTips[frame * StaffDirections + (int)Facing];
            if (spriteRenderer.flipX) tip.x = -tip.x;
            return spriteRenderer.transform.TransformPoint(tip);
        }

        private void DrawSummon()
        {
            if (summonCharge == null) return;
            float progress = SummonProgress;
            float gather = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.04f, SummonRelease, progress));
            float travel = Mathf.InverseLerp(SummonRelease, 1f, progress);
            Vector2 focus = summonReleased ? summonOrigin : StaffTip(progress);
            summonCharge.Draw(focus + Vector2.up * 0.10f, Mathf.Lerp(0.40f, 0.22f, gather),
                Mathf.Lerp(0.18f, 0.61f, gather), gather * (1f - Mathf.Clamp01(travel * 3.5f)), progress * 7f);
            float arc = Mathf.Sin(travel * Mathf.PI);
            float landing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 1f, travel));
            for (int i = 0; i < pendingSummons.Count; i++)
            {
                var (_, point, cloud) = pendingSummons[i];
                Vector2 position = Vector2.Lerp(summonOrigin, point, Mathf.SmoothStep(0f, 1f, travel));
                position += Vector2.up * (arc * (0.72f + 0.18f * i));
                cloud.Draw(position, Mathf.Lerp(0.19f, 0.34f, landing), Mathf.Lerp(0.50f, 0.64f, landing),
                    Mathf.Lerp(0.84f, 0.67f, landing), i * 2f + progress * 8f, Mathf.Lerp(1f, 0.28f, landing));
            }
        }

        private void SummonRoundNow()
        {
            foreach (var (data, point, _) in pendingSummons)
            {
                float radius = data.bodyRadius;
                if (!arena.HasClearance(point, Vector2.up * (radius - 0.1f), radius)) continue;
                var enemy = room.SpawnSummon(data, point, summonWarningTime);
                if (enemy == null) continue;
                GameAudio.Play(Sfx.BossShadow);
                minions.Add(enemy);
                enemy.Died += OnMinionDied;
            }
        }

        private void ClearSummon()
        {
            summonCharge?.Finish();
            summonCharge = null;
            foreach (var (_, _, cloud) in pendingSummons) cloud.Finish();
            pendingSummons.Clear();
            summonReleased = false;
        }

        private void ReserveSpawningMinions()
        {
            summonPositions.Clear();
            foreach (var minion in minions)
                if (minion != null && minion.IsSpawning) summonPositions.Add(minion.Body.position);
        }

        private void BeginTeleport()
        {
            teleportLeft = teleportInterval;
            if (arena == null || !FindTeleportDestination(out teleportDestination)) return;
            teleportOrigin = body.position;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            shadow.Hidden = true;
            smoke = new BossPatternEffects.Smoke(transform);
            destinationMarked = false;
            SetState(State.Teleport);
            GameAudio.Play(Sfx.BossSmokeOut);
            UpdateTeleport(0f);
        }

        private bool FindTeleportDestination(out Vector2 destination)
        {
            Vector2 playerPosition = player.transform.position;
            ReserveSpawningMinions();
            return arena.TryFind(playerPosition, teleportPlayerClearance, bodyCollider.offset, bodyCollider.radius,
                       body.position, teleportMinDistance, summonPositions, summonPoints, out destination, teleportPreferredRange)
                || arena.TryFind(playerPosition, teleportPlayerClearance, bodyCollider.offset, bodyCollider.radius,
                       body.position, teleportMinDistance, summonPositions, summonPoints, out destination);
        }

        private void UpdateTeleport(float dt)
        {
            // Smoke covers the full sprite height (feet to crown), not just the collider.
            float height = spriteRenderer != null ? Mathf.Max(1f, (spriteRenderer.bounds.max.y - transform.position.y) * 0.85f) : 2.5f;
            if (stateTime < teleportDissolveTime)
            {
                float t = stateTime / teleportDissolveTime;
                SetVisualAlpha(1f - Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.45f));
                smoke.Dissolve(teleportOrigin, height, t);
                return;
            }

            float elapsed = stateTime - teleportDissolveTime;
            if (elapsed < teleportTravelTime)
            {
                // The destination can become occupied during dissolve. Recheck before the smoke departs.
                if (!destinationMarked)
                {
                    if (elapsed <= dt && !arena.HasClearance(teleportDestination, bodyCollider.offset, bodyCollider.radius)
                        && FindTeleportDestination(out Vector2 clear)) teleportDestination = clear;
                    MarkTeleportDestination(teleportTravelTime + teleportReformTime * 0.35f);
                }
                SetVisualAlpha(0f);
                smoke.Travel(teleportOrigin, teleportDestination, height, elapsed / teleportTravelTime);
                return;
            }

            if (!destinationMarked) MarkTeleportDestination(teleportReformTime);
            float reform = Mathf.Clamp01((elapsed - teleportTravelTime) / teleportReformTime);
            if (body.position != teleportDestination)
            {
                GameAudio.Play(Sfx.BossSmokeIn);
                transform.position = new Vector3(teleportDestination.x, teleportDestination.y, transform.position.z);
                body.position = teleportDestination;
                FaceMovement((Vector2)player.transform.position - teleportDestination);
                UpdateVisual(0f);
            }
            SetVisualAlpha(Mathf.SmoothStep(0f, 1f, (reform - 0.3f) / 0.5f));
            smoke.Reform(teleportDestination, height, reform);
            if (reform >= 1f) FinishTeleport();
        }

        private void MarkTeleportDestination(float seconds)
        {
            destinationMarked = true;
            effects?.BossTeleportWarning(teleportDestination, bodyCollider.radius * 1.65f, seconds);
        }

        private void FinishTeleport()
        {
            smoke.Finish();
            smoke = null;
            SetVisualAlpha(1f);
            body.simulated = true;
            shadow.Hidden = false;
            repathLeft = 0f;
            SetState(State.Chase);
        }

        private void SetVisualAlpha(float fraction)
        {
            if (spriteRenderer == null) return;
            Color color = baseColor;
            color.a *= fraction;
            spriteRenderer.color = color;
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
            if (!ContactActive) return;
            float amount = info.Weapon == WeaponKind.Bazooka ? info.Amount * bazookaDamageMultiplier : info.Amount;
            Health = Mathf.Max(0f, Health - amount);
            bool railHit = info.Kind == AttackKind.Rail;
            if (!info.SuppressImpactEffects) Flash(hitFlashColor, hitFlashTime);
            OnHealthChanged?.Invoke(Health, MaxHealth);

            Vector2 dir = Direction8.ToScreen(info.KnockbackDirection).normalized;
            if (Health <= 0f)
            {
                deathRoutine = StartCoroutine(Die(dir));
                return;
            }
            if (railHit)
            {
                railPush = dir * railPushSpeed;
                railPushLeft = railPushHold;
            }
            if (effects != null && Time.time >= nextHitBloodAt)
            {
                nextHitBloodAt = Time.time + (railHit ? railBloodInterval : hitBloodInterval);
                Vector2 wound = BossWound(info.ImpactPoint, dir);
                // Rail grinding sprays out the far side too, along the push.
                Vector2? exitWound = (info.Kind == AttackKind.Bullet || railHit) && dir != Vector2.zero
                    ? BossWound(null, -dir)
                    : null;
                effects.BossHit(wound, body.position, dir, ActorDepth.OrderAt(body.position.y), exitWound);
            }

            int nextPhase = Health <= MaxHealth * phase3Ratio ? 3 : Health <= MaxHealth * phase2Ratio ? 2 : 1;
            if (nextPhase > Phase) phaseRoutine = StartCoroutine(PlayPhaseTransition(nextPhase));
        }

        private IEnumerator PlayPhaseTransition(int nextPhase)
        {
            if (Current == State.Summon) summonLeft = Interval;
            Phase = nextPhase;
            summonLeft = Mathf.Clamp(summonLeft, 0f, Interval);
            SetState(State.PhaseTransition);
            body.linearVelocity = Vector2.zero;
            railPushLeft = 0f;
            flashLeft = 0f;
            SetVisualAlpha(1f);

            phaseInput = player != null ? player.GetComponent<PlayerInputReader>() : null;
            phaseInputWasEnabled = phaseInput != null && phaseInput.Enabled;
            if (phaseInput != null) phaseInput.SetEnabled(false);
            timeScaleBeforePhase = Time.timeScale;
            Time.timeScale = 0f;

            float height = spriteRenderer != null ? spriteRenderer.bounds.center.y - transform.position.y : 1f;
            phaseCamera = CameraIntroFocus.Approach(transform, phaseCameraZoom, phaseCameraIn, height, whilePaused: true);
            phaseSprite = spriteRenderer != null && spriteRenderer.transform != transform ? spriteRenderer.transform : null;
            if (phaseSprite != null)
            {
                phaseSpriteScale = phaseSprite.localScale;
                phaseSpritePos = phaseSprite.localPosition;
            }
            ApplySpriteFrame("idle", 0f);
            GameAudio.Play(Sfx.BossPhaseCharge);

            // Enraged roar, not a spell: crouch and tremble while the growl swells, then rear up and roar.
            float chargeTime = Mathf.Max(phaseCameraIn, phaseChargeTime);
            double started = Time.unscaledTimeAsDouble;
            float elapsed = 0f;
            while (elapsed < chargeTime)
            {
                float charge = Mathf.Clamp01(elapsed / chargeTime);
                ShapePhaseSprite(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.6f, charge)));
                TremblePhaseSprite(phaseRoarTremble * Mathf.Lerp(0.15f, 0.8f, charge * charge), elapsed);
                SetPhaseColor(Mathf.SmoothStep(0f, 0.75f, charge));
                yield return null;
                elapsed = (float)(Time.unscaledTimeAsDouble - started);
            }

            GameAudio.Play(Sfx.BossPhase);
            effects?.BossPhaseImpact(body.position, phase2WaveRadius);
            if (spriteRenderer != null)
                effects?.BossCrownFlash(new Vector2(spriteRenderer.bounds.center.x, spriteRenderer.bounds.max.y - 0.26f));
            OnPhaseChanged?.Invoke();

            started = Time.unscaledTimeAsDouble;
            elapsed = 0f;
            bool aftershockPlayed = false;
            while (elapsed < phaseImpactHold)
            {
                float recovery = Mathf.Clamp01(elapsed / phaseImpactHold);
                float rear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.06f, recovery))
                    * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.9f, recovery)));
                ShapePhaseSprite(-0.9f * rear);
                TremblePhaseSprite(phaseRoarTremble * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.95f, recovery))), elapsed);
                SetPhaseColor(1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, recovery)));
                if (!aftershockPlayed && recovery >= 0.48f)
                {
                    aftershockPlayed = true;
                    GameAudio.Play(Sfx.BossPhaseAftershock);
                    effects?.BossPhaseAftershock(body.position, phase2WaveRadius);
                }
                yield return null;
                elapsed = (float)(Time.unscaledTimeAsDouble - started);
            }

            ShapePhaseSprite(0f);
            TremblePhaseSprite(0f, 0f);
            SetVisualAlpha(1f);
            phaseCamera?.Release(phaseCameraOut);
            yield return new WaitForSecondsRealtime(phaseCameraOut);
            FinishPhaseTransition();
        }

        private void ShapePhaseSprite(float squash)
        {
            if (phaseSprite != null)
                phaseSprite.localScale = Vector3.Scale(phaseSpriteScale, new Vector3(1f + squash * 0.09f, 1f - squash * 0.13f, 1f));
        }

        private void TremblePhaseSprite(float amplitude, float t)
        {
            if (phaseSprite != null)
                phaseSprite.localPosition = phaseSpritePos + new Vector3(
                    (Mathf.Sin(t * 71f) + Mathf.Sin(t * 113f) * 0.5f) * amplitude * 0.67f,
                    Mathf.Sin(t * 89f) * amplitude * 0.3f, 0f);
        }

        private void SetPhaseColor(float rage)
        {
            if (spriteRenderer != null)
                spriteRenderer.color = Color.Lerp(baseColor, new Color(phaseRageColor.r, phaseRageColor.g, phaseRageColor.b, baseColor.a), rage);
        }

        private void FinishPhaseTransition()
        {
            ShapePhaseSprite(0f);
            TremblePhaseSprite(0f, 0f);
            SetPhaseColor(0f);
            phaseSprite = null;
            if (phaseCamera != null) phaseCamera.Release(0f);
            phaseCamera = null;
            Time.timeScale = timeScaleBeforePhase;
            if (phaseInput != null && player != null && !player.IsDead)
            {
                phaseInput.EndFrame();
                phaseInput.SetEnabled(phaseInputWasEnabled);
            }
            phaseInput = null;
            phaseRoutine = null;
            repathLeft = 0f;
            seepAt = Time.time + 0.15f;
            SetState(State.Chase);
            SetVisualAlpha(1f);
        }

        private Vector2 BossWound(Vector2? impact, Vector2 direction)
        {
            Vector2 foot = body.position;
            if (spriteRenderer == null || spriteRenderer.sprite == null)
                return foot + Vector2.up * bodyCollider.radius;

            Bounds bounds = spriteRenderer.bounds;
            float halfWidth = Mathf.Min(bounds.extents.x * 0.8f, bodyCollider.radius);
            // Projectile intersections are on the 2D body collider, so carry the hit side up to the torso.
            float side = -direction.x * halfWidth;
            if (impact.HasValue)
                side = Mathf.Clamp(impact.Value.x - foot.x, -halfWidth, halfWidth);
            float height = Mathf.Lerp(0.40f, 0.56f, (1f - direction.y) * 0.5f);
            return new Vector2(foot.x + side, Mathf.Lerp(bounds.min.y, bounds.max.y, height));
        }

        private IEnumerator Die(Vector2 hitDirection)
        {
            SetState(State.Dying);
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            if (player != null)
            {
                player.GrantInvulnerability(999f);
                var input = player.GetComponent<PlayerInputReader>();
                if (input != null) input.SetEnabled(false);
            }

            timeScaleBeforeDeath = Time.timeScale;
            ownsSlowMotion = true;
            Time.timeScale = deathSlowScale;
            if (spriteRenderer != null) deathEffects = new BossDefeatEffects(transform, spriteRenderer, hitDirection);

            // 살아 있는 부하 동시 처치 (드랍 없음)
            PruneMinions();
            foreach (var m in new List<Enemy>(minions))
            {
                if (m.IsSpawning)
                {
                    OnMinionDied(m);
                    Destroy(m.gameObject);
                    continue;
                }
                var drop = m.GetComponent<EnemyBatteryDrop>();
                if (drop != null) drop.enabled = false;
                m.TakeDamage(new DamageInfo(99999, Vector2.zero, 0f, AttackKind.Bullet));
            }

            float duration = Mathf.Max(0.1f, deathDuration);
            bool burst = false;
            double started = Time.unscaledTimeAsDouble;
            while (true)
            {
                float elapsed = (float)(Time.unscaledTimeAsDouble - started);
                float progress = Mathf.Clamp01(elapsed / duration);
                if (elapsed >= deathSlowTime) RestoreDeathTimeScale();
                if (progress < BossDefeatEffects.BurstAt)
                    ApplySpriteFrame("dead", progress / BossDefeatEffects.BurstAt, normalized: true);
                deathEffects?.Draw(progress);
                if (progress < BossDefeatEffects.BurstAt)
                {
                    float open = progress / BossDefeatEffects.BurstAt;
                    DrawBossSurface(ref crackOverlay, ref crackProperties, "Boss exposed seam", GoreVisual.BossCrack,
                        Mathf.Lerp(0.28f, 1f, open), 2,
                        (0.52f + Mathf.Sin(progress * 65f) * 0.4f) * (1f - open * 0.86f));
                }
                if (!burst && progress >= BossDefeatEffects.BurstAt)
                {
                    burst = true;
                    shadow.Hidden = true;
                    if (crackOverlay != null) crackOverlay.enabled = false;
                    effects?.BossGoreBurst(body.position, hitDirection);
                    effects?.BossDefeatImpact();
                    GameAudio.StopBgm();
                    if (!GameAudio.Play(Sfx.BossDie) && deathSound != null)
                        gameObject.AddComponent<AudioSource>().PlayOneShot(deathSound);
                }
                if (progress >= 1f) break;
                yield return null;
            }
            RestoreDeathTimeScale();
            deathEffects?.Finish(true);
            deathEffects = null;
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            Current = State.Dead;
            OnDefeated?.Invoke();

            yield return new WaitForSecondsRealtime(clearDelay);
            if (player != null && player.IsDead)
            {
                deathRoutine = null;
                yield break;
            }
            if (rescue != null && player != null && hud != null)
                yield return rescue.Play(player.GetComponent<PlayerController>(), hud, endingFade);
            else
            {
                GameSession.CompleteGame();
                SceneFlow.Load(GameSession.TitleScene, SceneFlow.FadeColor.White, endingFade);
            }
            deathRoutine = null;
        }

        private void RestoreDeathTimeScale()
        {
            if (!ownsSlowMotion) return;
            Time.timeScale = timeScaleBeforeDeath;
            ownsSlowMotion = false;
        }

        internal void TryContact(PlayerHealth health)
        {
            if (!ContactActive || data == null) return;
            health.TakeDamage(data.contactDamage, transform.position);
        }

        // ---- 표시: Anim_Boss ----
        private void FaceMovement(Vector2 direction)
        {
            Facing = data != null && data.spriteSet != null && data.spriteSet.EightDirectional
                ? Direction8.FromWorld(direction, Facing)
                : Direction8.ToFacing(direction, Facing);
        }

        private void Flash(Color color, float time)
        {
            flashColor = color;
            flashLeft = flashDuration = time;
        }

        private void UpdateVisual(float dt)
        {
            if (spriteRenderer == null) return;
            animTime += dt;
            if (flashLeft > 0f) flashLeft -= dt;
            if (Current != State.Teleport)
            {
                float flashWeight = flashLeft > 0f ? flashLeft / flashDuration : 0f;
                spriteRenderer.color = Color.Lerp(baseColor, baseColor * flashColor, flashWeight);
            }

            if (railPushLeft > 0f && ContactActive &&
                (ApplySpriteFrame("stagger", animTime) || ApplySpriteFrame("dead", railHitPose, normalized: true))) return;
            if (Current == State.Summon)
            {
                ApplySpriteFrame("summon", SummonProgress, normalized: true);
                return;
            }

            bool moving = Current == State.Chase && body.linearVelocity.sqrMagnitude > 0.001f;
            if (moving) ApplySpriteFrame("walk", animTime);
            else if (!ApplySpriteFrame("idle", Current == State.Teleport ? 0f : animTime))
                ApplySpriteFrame("walk", 0f);
        }

        private bool ApplySpriteFrame(string clipName, float time, bool normalized = false)
        {
            var set = data != null ? data.spriteSet : null;
            var clip = set != null ? set.Find(clipName) : null;
            if (spriteRenderer == null || clip == null) return false;
            bool flip = false;
            Dir8 dir = set.EightDirectional ? Facing : Direction8.ToSpriteDir(Facing, out flip);
            var frames = clip.Frames(dir);
            if (frames == null || frames.Length == 0) return false;
            int frame = Mathf.FloorToInt(time * (normalized ? frames.Length : Mathf.Max(0f, clip.fps)));
            frame = clip.loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1);
            spriteRenderer.sprite = frames[frame];
            spriteRenderer.flipX = flip;
            return true;
        }
    }
}
