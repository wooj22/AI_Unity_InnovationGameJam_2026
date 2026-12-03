using System;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using NightmareTeddy.Player;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    /// <summary>
    /// 몬스터 공통 (문서 06 §1, §4-1, §7). 체력(IDamageable), 포획(ICapturable), 피격 경직·넉백, 등장, 사망.
    /// 이동은 ChaseMover / AmbushDasher가 CanAct일 때만 linearVelocity로 한다. 넉백·포획 고정은 여기서 MovePosition.
    /// 타이머는 물리 단위로 Step(dt)에서 흘린다 (테스트에서 직접 부를 수 있게).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Enemy : MonoBehaviour, IDamageable, ICapturable
    {
        [SerializeField] private EnemyData data;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [Tooltip("자식 Contact 트리거 (EnemyContact 레이어)")]
        [SerializeField] private CircleCollider2D contactTrigger;

        [Header("공통 (문서 06 §1·§3)")]
        [SerializeField] private float spawnTime = 0.5f;
        [SerializeField] private float hitStun = 0.15f;
        [Tooltip("넉백 이동에 걸리는 시간")]
        [SerializeField] private float knockbackTime = 0.12f;

        [Header("총알 피격 반응 (죽지 않았을 때)")]
        [Tooltip("총알 한 발에 맞았을 때 탄 방향으로 밀리는 초기 속도 (유닛/초). 이동 AI는 멈추지 않고 그 위에 더해진다.")]
        [SerializeField, Min(0f)] private float bulletNudgeSpeed = 4f;
        [Tooltip("밀림이 줄어드는 비율 (초당). 클수록 짧게 밀린다. 한 발당 거리 ≈ 속도 / 이 값.")]
        [SerializeField, Min(1f)] private float bulletNudgeDamping = 12f;
        [Tooltip("여러 발이 겹쳐도 이 속도 이상으로는 밀지 않는다")]
        [SerializeField, Min(0f)] private float bulletNudgeMax = 7f;
        [Tooltip("피격 시 잠깐 물드는 색 (곱하기 색이라 흰색은 안 보여서 붉게)")]
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.3f, 0.3f, 1f);
        [SerializeField, Min(0.01f)] private float hitFlashTime = 0.1f;

        private Rigidbody2D body;
        private CircleCollider2D bodyCollider;
        private DropShadow shadow;
        private WaveEntrance waveEntrance;
        private float waveEntranceDuration;
        private float spawnLeft;
        private float stunLeft;
        private float releaseStunLeft;
        private float knockbackLeft;
        private Vector2 knockbackVelocity;
        private Vector2 nudgeVelocity;
        private float flashLeft;
        private bool flashing;
        private static readonly int HitSideId = Shader.PropertyToID("_HitSide");
        private SpriteRenderer hitEdge;
        private MaterialPropertyBlock hitProperties;
        private Vector2 hitSide;
        private bool heavyImpact;
        private Vector3 spriteBaseScale;
        private readonly RaycastHit2D[] nudgeHits = new RaycastHit2D[4];
        private AmbushDasher ambush;
        private ChaseMover chase;
        [Header("스프라이트 애니메이션")]
        [Tooltip("이 속도(유닛/초)보다 빠르게 움직이면 walk 클립을 재생한다")]
        [SerializeField] private float walkSpeedThreshold = 0.1f;

        private SpriteAnimationSet.Clip directionalSprite;
        private SpriteAnimationSet.Clip walkSprite;
        private SpriteAnimationSet.Clip hiddenSprite;
        private SpriteAnimationSet.Clip playingClip;
        private float clipTime;
        private bool carryingDeathPart;
        private bool movingDeathPart;

        public EnemyData Data => data;
        internal SpriteRenderer GoreSprite => spriteRenderer;
        internal DamageInfo LastHit { get; private set; }
        public float Health { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsCaptured { get; private set; }
        public bool IsSpawning => spawnLeft > 0f;
        public Dir8 Facing { get; set; } = Dir8.SE;
        public Rigidbody2D Body => body;
        /// <summary>이동 패턴의 예고 연출(떨림·깜빡임)용.</summary>
        public SpriteRenderer Renderer => spriteRenderer;
        /// <summary>쫓을 대상. 없거나 죽었으면 AI는 멈춘다.</summary>
        public PlayerHealth Target { get; private set; }
        public bool TargetAlive => Target != null && !Target.IsDead;

        /// <summary>행동 코드가 몸통 데미지를 끈다 (깜짝 상자 숨기·튀어나오기).</summary>
        public bool ContactSuppressed { get; set; }
        /// <summary>false면 데미지만 받고 넉백·경직 없음 (깜짝 상자는 휴식 중에만 true).</summary>
        public bool KnockbackAllowed { get; set; } = true;

        /// <summary>이동 AI가 움직여도 되는가.</summary>
        public bool CanAct => !IsDead && !IsCaptured && !IsSpawning && stunLeft <= 0f
                              && releaseStunLeft <= 0f && knockbackLeft <= 0f && TargetAlive;
        /// <summary>몸통 데미지가 켜져 있는가 (문서 06 §7-3). 피격 경직 중에는 켜짐.</summary>
        public bool ContactActive => !IsDead && !IsCaptured && !IsSpawning && releaseStunLeft <= 0f
                                     && !ContactSuppressed && TargetAlive;

        public event Action<Enemy, DamageInfo> Damaged;
        public event Action<Enemy> CaptureBegan;
        public event Action<Enemy> CaptureEnded;
        /// <summary>사망 (드랍·방 진행·파편이 구독). 오브젝트는 이 뒤에 비활성된다.</summary>
        public event Action<Enemy> Died;

        // ---- ICapturable ----
        public bool CanBeCaptured => !IsDead && !IsSpawning && isActiveAndEnabled;
        public Transform Transform => transform;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CircleCollider2D>();
            if (spriteRenderer != null)
            {
                spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
                spriteRenderer.sortingOrder = ActorDepth.OrderAt(transform.position.y);
                spriteBaseScale = spriteRenderer.transform.localScale;
            }
            TryGetComponent(out ambush);
            TryGetComponent(out chase);
            shadow = DropShadow.Ensure(gameObject, spriteRenderer);
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            if (data != null) ApplyData();
        }

        private void OnEnable() => ResetRuntime();

        /// <summary>스포너가 타입을 꽂을 때 (프리팹 하나 + EnemyData).</summary>
        public void Init(EnemyData enemyData)
        {
            data = enemyData;
            ApplyData();
            ResetRuntime();
        }

        private void ApplyData()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<CircleCollider2D>();
            body.mass = data.mass;
            // 원 중심 = 피벗 위 (bodyRadius − 0.1): 아래 끝이 발바닥 근처 (문서 06 §7-2)
            var offset = new Vector2(0f, data.bodyRadius - 0.1f);
            bodyCollider.radius = data.bodyRadius;
            bodyCollider.offset = offset;
            if (contactTrigger != null)
            {
                contactTrigger.radius = data.bodyRadius + 0.05f;
                contactTrigger.offset = offset;
            }
            directionalSprite = data.spriteSet != null && data.spriteSet.EightDirectional
                ? data.spriteSet.Find("idle") : null;
            walkSprite = directionalSprite != null ? data.spriteSet.Find("walk") : null;
            hiddenSprite = directionalSprite != null ? data.spriteSet.Find("hidden") : null;
            playingClip = null;
            if (spriteRenderer != null) spriteRenderer.color = data.tint;
        }

        private void ResetRuntime()
        {
            if (data == null) return;
            FinishWaveEntrance();
            Health = data.maxHealth;
            LastHit = default;
            IsDead = false;
            IsCaptured = false;
            if (carryingDeathPart) body.simulated = true;
            carryingDeathPart = movingDeathPart = false;
            spawnLeft = spawnTime;
            stunLeft = releaseStunLeft = knockbackLeft = 0f;
            nudgeVelocity = Vector2.zero;
            flashLeft = 0f;
            if (flashing && spriteRenderer != null) spriteRenderer.color = data.tint;
            ResetHitOverlay();
            flashing = false;
            ContactSuppressed = false;
            KnockbackAllowed = true;
            if (Target == null) Target = FindAnyObjectByType<PlayerHealth>();
        }

        /// <summary>테스트·스포너용: 대상 지정.</summary>
        public void SetTarget(PlayerHealth target) => Target = target;

        /// <summary>등장 연출을 건너뛴다 (테스트용).</summary>
        public void SkipSpawn()
        {
            spawnLeft = 0f;
            FinishWaveEntrance();
        }

        internal bool PlayWaveEntrance(float delay, CombatEffects effects, Camera camera, float warningTime = 0f,
            bool fromShadow = false)
        {
            if (spriteRenderer == null || spriteRenderer.transform == transform ||
                data.impactMaterial == EnemyData.ImpactMaterial.Generic) return false;

            if (Target != null) FaceMovement(Target.transform.position - transform.position);
            waveEntrance = new WaveEntrance(transform, spriteRenderer, shadow, data.impactMaterial,
                delay, effects, camera, Mathf.Max(0f, warningTime), fromShadow);
            waveEntranceDuration = spawnLeft = waveEntrance.Duration;
            body.simulated = false;
            return true;
        }

        private void FinishWaveEntrance()
        {
            if (waveEntrance == null) return;
            waveEntrance.Finish();
            waveEntrance = null;
            body.simulated = true;
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        /// <summary>타이머·넉백 진행. 이동 AI의 Step보다 먼저 불려도, 나중에 불려도 결과가 같게 둔다.</summary>
        public void Step(float dt)
        {
            if (IsDead || carryingDeathPart) return;
            if (Target != null && !TargetAlive)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
            if (spawnLeft > 0f) spawnLeft -= dt;
            if (waveEntrance != null)
            {
                waveEntrance.Step(waveEntranceDuration - spawnLeft);
                if (!IsSpawning) FinishWaveEntrance();
            }
            if (stunLeft > 0f) stunLeft -= dt;
            if (releaseStunLeft > 0f) releaseStunLeft -= dt;
            if (IsCaptured) return; // 위치는 ChainsawWing이 SetCapturedPosition으로 정한다
            StepNudge(dt);
            if (knockbackLeft > 0f)
            {
                knockbackLeft -= dt;
                body.linearVelocity = Vector2.zero;
                body.MovePosition(body.position + knockbackVelocity * dt);
                return;
            }
            if (!CanAct) body.linearVelocity = Vector2.zero;
        }

        /// <summary>
        /// 총알 피격 밀림: 이동 AI의 속도와 별개로 위치를 조금씩 옮긴다 (AI가 linearVelocity를 덮어써도 남도록).
        /// 벽(콜라이더)에 막히면 그만큼만 옮긴다.
        /// </summary>
        private void StepNudge(float dt)
        {
            if (nudgeVelocity.sqrMagnitude < 0.0001f)
            {
                nudgeVelocity = Vector2.zero;
                return;
            }
            Vector2 step = nudgeVelocity * dt;
            float distance = step.magnitude;
            int count = body.Cast(step / distance, nudgeHits, distance);
            for (int i = 0; i < count; i++)
            {
                if (nudgeHits[i].collider.isTrigger) continue;
                distance = Mathf.Min(distance, Mathf.Max(0f, nudgeHits[i].distance - 0.01f));
            }
            if (distance > 0f) body.position += step.normalized * distance;
            nudgeVelocity *= Mathf.Exp(-bulletNudgeDamping * dt);
        }

        private void LateUpdate()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.sortingOrder = ActorDepth.OrderAt(transform.position.y);
            UpdateSprite();
            waveEntrance?.Draw();
            UpdateHitFlash();
        }

        private void UpdateSprite()
        {
            if (directionalSprite != null)
            {
                var clip = SelectClip();
                if (clip != playingClip)
                {
                    // 떼가 같은 박자로 움직이지 않게 idle은 무작위 지점에서 시작한다
                    clipTime = clip == directionalSprite && waveEntrance == null ? UnityEngine.Random.value * 10f : 0f;
                    playingClip = clip;
                }
                else if (!IsDead && !IsSpawning)
                {
                    clipTime += Time.deltaTime;
                }
                var frames = clip.Frames(Facing);
                if (frames != null && frames.Length > 0)
                {
                    int frame = clip.fps > 0f ? (int)(clipTime * clip.fps) % frames.Length : 0;
                    // 발레리나 돌진: 다리를 든 프레임에 멈춰 기울인 채 미끄러진다 (기울기는 ChaseMover)
                    if (clip == walkSprite && chase != null && chase.IsDashing && data.spinWhileMoving)
                        frame = Mathf.Clamp(chase.DashPoseFrame, 0, frames.Length - 1);
                    if (frames[frame] != null) spriteRenderer.sprite = frames[frame];
                    spriteRenderer.flipX = false;
                    return;
                }
            }
            Direction8.ToSpriteDir(Facing, out bool flipX);
            spriteRenderer.flipX = flipX;
        }

        /// <summary>
        /// 피격 직후 hitFlashTime 동안 붉게 물들었다가 원래 색(tint)으로 돌아온다.
        /// 다른 연출(순간이동 예고 깜빡임)이 바꾼 투명도는 그대로 둔다.
        /// </summary>
        private void UpdateHitFlash()
        {
            if (data == null) return;
            if (flashLeft > 0f && !IsDead)
            {
                flashLeft -= Time.deltaTime;
                float t = Mathf.Clamp01(flashLeft / hitFlashTime);
                var color = Color.Lerp(data.tint, data.tint * hitFlashColor, t);
                color.a = spriteRenderer.color.a;
                spriteRenderer.color = color;
                flashing = true;
                DrawHitOverlay(t);
            }
            else if (flashing)
            {
                var color = data.tint;
                color.a = spriteRenderer.color.a;
                spriteRenderer.color = color;
                flashing = false;
                ResetHitOverlay();
            }
        }

        private void DrawHitOverlay(float strength)
        {
            if (spriteRenderer.transform != transform)
            {
                float squeeze = strength * (heavyImpact ? 0.15f : 0.085f);
                float horizontal = Mathf.Abs(hitSide.x);
                spriteRenderer.transform.localScale = Vector3.Scale(spriteBaseScale,
                    new Vector3(1f + squeeze * (1f - 2f * horizontal), 1f + squeeze * (2f * horizontal - 1f), 1f));
            }

            if (hitEdge == null)
            {
                var material = Resources.Load<Material>("CombatHitEdge");
                if (material == null) return;
                hitEdge = new GameObject("Directional hit edge").AddComponent<SpriteRenderer>();
                hitEdge.transform.SetParent(spriteRenderer.transform, false);
                hitEdge.sharedMaterial = material;
                hitProperties = new MaterialPropertyBlock();
            }

            hitEdge.enabled = spriteRenderer.enabled && spriteRenderer.sprite != null;
            hitEdge.sprite = spriteRenderer.sprite;
            hitEdge.flipX = spriteRenderer.flipX;
            hitEdge.flipY = spriteRenderer.flipY;
            hitEdge.sortingLayerID = spriteRenderer.sortingLayerID;
            hitEdge.sortingOrder = spriteRenderer.sortingOrder + 1;
            hitEdge.color = new Color(1f, 0.97f, 0.9f, strength * spriteRenderer.color.a);
            hitProperties.SetVector(HitSideId, new Vector4(
                hitSide.x * (spriteRenderer.flipX ? -1f : 1f), hitSide.y * (spriteRenderer.flipY ? -1f : 1f),
                heavyImpact ? 1f : 0f, 0f));
            hitEdge.SetPropertyBlock(hitProperties);
        }

        private void ResetHitOverlay()
        {
            if (hitEdge != null) hitEdge.enabled = false;
            if (spriteRenderer != null && spriteRenderer.transform != transform)
                spriteRenderer.transform.localScale = spriteBaseScale;
        }

        /// <summary>숨은 상자 → hidden, 움직이는 중 → walk, 그 외 → idle.</summary>
        private SpriteAnimationSet.Clip SelectClip()
        {
            if (hiddenSprite != null &&
                (waveEntrance?.ShowClosedBox == true || (ambush != null && ambush.Current == AmbushDasher.Phase.Hidden)))
                return hiddenSprite;
            bool moving = carryingDeathPart ? movingDeathPart : !IsDead && body != null
                && body.linearVelocity.sqrMagnitude > walkSpeedThreshold * walkSpeedThreshold;
            // 발레리나는 회전하며 걷는 동안 idle(받침대 자세)을 쓰고, 돌진할 때만 walk(다리 들기)를 쓴다
            if (data != null && data.spinWhileMoving && !carryingDeathPart)
                moving = chase != null && chase.IsDashing;
            return moving && walkSprite != null ? walkSprite : directionalSprite;
        }

        public void FaceMovement(Vector2 direction)
        {
            Facing = directionalSprite != null
                ? Direction8.FromWorld(direction, Facing)
                : Direction8.ToFacing(direction, Facing);
        }

        internal void BeginDeathCarry()
        {
            SkipSpawn();
            if (ambush != null) ambush.SetStartHidden(false);
            if (chase != null) chase.enabled = false;
            flashLeft = 0f;
            if (spriteRenderer != null) spriteRenderer.color = data.tint;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            carryingDeathPart = true;
        }

        internal void MoveDeathCarry(Vector2 position)
        {
            Vector2 direction = position - (Vector2)transform.position;
            movingDeathPart = direction.sqrMagnitude > 0.000001f;
            if (movingDeathPart) FaceMovement(direction);
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        // ---- IDamageable ----
        public void TakeDamage(DamageInfo info)
        {
            if (IsDead || IsSpawning) return;
            LastHit = info;
            Health -= info.Amount;
            Damaged?.Invoke(this, info);
            if (Health <= 0f) { Die(); return; }
            if (info.SuppressImpactEffects) return;
            if (info.Kind != AttackKind.Bullet || info.Weapon != WeaponKind.Shotgun) GameAudio.Play(Sfx.EnemyHit);
            flashLeft = hitFlashTime;
            hitSide = -Direction8.ToScreen(info.KnockbackDirection).normalized;
            if (hitSide == Vector2.zero) hitSide = Vector2.up;
            heavyImpact = info.Kind is AttackKind.Explosion or AttackKind.Rail;
            if (info.Kind == AttackKind.Bullet)
            {
                // 총알은 경직 없이 탄 방향으로 살짝 밀기만 한다 (연사에 묶이지 않게).
                if (IsCaptured || data == null) return;
                Vector2 push = Direction8.ToScreen(info.KnockbackDirection).normalized
                               * (bulletNudgeSpeed * (1f - data.knockbackResist));
                nudgeVelocity = Vector2.ClampMagnitude(nudgeVelocity + push, bulletNudgeMax);
                return;
            }
            if (IsCaptured || !KnockbackAllowed) return;
            stunLeft = hitStun;
            StartKnockback(info.KnockbackDirection, info.KnockbackDistance);
        }

        private void StartKnockback(Vector2 groundDirection, float groundDistance)
        {
            float distance = groundDistance * (1f - data.knockbackResist);
            if (distance <= 0f || knockbackTime <= 0f) return;
            knockbackLeft = knockbackTime;
            knockbackVelocity = Direction8.ToScreen(groundDirection * distance) / knockbackTime;
            body.linearVelocity = Vector2.zero;
        }

        private void Die()
        {
            IsDead = true;
            IsCaptured = false;
            body.linearVelocity = Vector2.zero;
            Died?.Invoke(this);
            gameObject.SetActive(false); // 파편·드랍·방 통보는 Died 구독자가 (문서 06 §7-6)
        }

        // ---- ICapturable ----
        public void BeginCapture()
        {
            IsCaptured = true;
            knockbackLeft = stunLeft = 0f;
            body.linearVelocity = Vector2.zero;
            CaptureBegan?.Invoke(this);
        }

        public void SetCapturedPosition(Vector2 position)
        {
            if (!IsCaptured) return;
            body.linearVelocity = Vector2.zero;
            body.MovePosition(position);
        }

        public void EndCapture(Vector2 direction, float knockback, float stun)
        {
            if (!IsCaptured) return;
            IsCaptured = false;
            releaseStunLeft = stun;
            StartKnockback(direction, knockback);
            CaptureEnded?.Invoke(this);
        }
    }
}
