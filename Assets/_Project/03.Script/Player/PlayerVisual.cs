using System.Collections.Generic;
using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using NightmareTeddy.Player.States;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace NightmareTeddy.Player
{
    /// <summary>
    /// FSM의 상태와 타격 타이밍에 맞춰 방향별 스프라이트를 표시한다.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        [SerializeField] private PlayerFacing facing;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private PlayerHealth health;
        [FormerlySerializedAs("slashAnimations")]
        [SerializeField] private SpriteAnimationSet animations;
        [Tooltip("피격 무적 깜빡임 주기(초)")]
        [SerializeField] private float blinkInterval = 0.08f;
        [Tooltip("걷기·달리기 클립에서 발이 바닥에 닿는 첫 프레임. 반 주기 뒤 프레임에도 발소리가 난다")]
        [SerializeField, Min(0)] private int footstepFrame;
        private int footstepStep = int.MinValue;

        /// <summary>플레이어 본체 그림 (HUD가 머리 위 위치를 잡을 때 쓴다).</summary>
        public SpriteRenderer Renderer => spriteRenderer;

        private PlayerController controller;
        private DashAfterimage afterimage;
        private Sprite restingSprite;
        private SpriteAnimationSet.Clip currentClip;
        private SpriteAnimationSet.Clip runClip;
        private string currentClipName;
        private float clipStart;
        private float clipFrame;
        private bool hasFirePose;
        private bool hasMovingFirePose;
        private bool hasRollPose;
        private Dir8 rollFacing;
        private RailModeVisual railVisual;
        private SortingGroup actorGroup;
        private Texture2D oneArmAtlas;
        internal bool HoldArmRestoration { private get; set; }
        internal float RescueCorruption { private get; set; }
        internal float RescueRailDeployment { private get; set; }
        private readonly Dictionary<Sprite, Sprite> oneArmFrames = new Dictionary<Sprite, Sprite>();

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            afterimage = GetComponent<DashAfterimage>();
            // The sprite transform is the same ground pivot used by the player and track assembly.
            if (!spriteRenderer.TryGetComponent(out actorGroup))
                actorGroup = spriteRenderer.gameObject.AddComponent<SortingGroup>();
            actorGroup.sortingLayerID = spriteRenderer.sortingLayerID;
            actorGroup.sortingOrder = ActorDepth.OrderAt(transform.position.y);
            DropShadow.Ensure(gameObject, spriteRenderer);
            restingSprite = spriteRenderer.sprite;
            oneArmAtlas = Resources.Load<Texture2D>("TeddyDeath/OneArm");
            facing.EightDirectional = animations != null && animations.EightDirectional;
            runClip = animations?.Find("run");
            hasFirePose = animations != null && animations.Find("fire") != null;
            hasMovingFirePose = animations != null && animations.Find("fire_walk") != null;
            hasRollPose = animations != null && animations.Find("roll") != null;
        }

        private void LateUpdate()
        {
            actorGroup.sortingOrder = ActorDepth.OrderAt(transform.position.y);
            var state = controller?.Machine?.Current;
            var recoilAim = controller.RecoilAim;
            Vector2? attackAim = recoilAim ?? (state switch
            {
                FireState fire => fire.Aim,
                DashState dash => dash.AttackAim,
                _ => null
            });
            var visualFacing = facing.Current;
            if (attackAim.HasValue)
                visualFacing = facing.EightDirectional
                    ? Direction8.FromInput(attackAim.Value, visualFacing)
                    : Direction8.ClosestDiagonal(attackAim.Value, visualFacing);
            // Finish the visual recovery after movement ends, unless another action takes over.
            bool rolling = !recoilAim.HasValue && hasRollPose && (state is DashState { AttackAim: null }
                || ((state is IdleState or MoveState) && currentClipName == "roll"
                    && Time.time - clipStart < currentClip.Duration));
            if (rolling && currentClipName != "roll") rollFacing = visualFacing;
            if (rolling) visualFacing = rollFacing;

            bool flipX = false;
            var spriteDirection = facing.EightDirectional ? visualFacing : Direction8.ToSpriteDir(visualFacing, out flipX);
            // 재장전 중에는 두 팔로 총을 받쳐 든 사격 자세를 써서 총·앞발 장전 동작이 팔과 이어져 보이게 한다.
            bool reloadPose = controller.IsReloading && state is IdleState or MoveState;
            bool runningReload = reloadPose && state is MoveState && controller.IsRunning && !recoilAim.HasValue;
            var clipName = rolling ? "roll" : state switch
            {
                _ when runningReload => hasMovingFirePose ? "fire_walk" : "run",
                _ when recoilAim.HasValue || state is FireState || reloadPose => controller.MoveInput.sqrMagnitude > 0.0001f
                    ? (hasMovingFirePose ? "fire_walk" : "walk")
                    : (hasFirePose ? "fire" : "idle"),
                MoveState => controller.IsRunning ? "run" : "walk",
                DashState => "dash",
                HurtState => "hurt",
                DeadState => "dead",
                _ => "idle"
            };
            if (currentClipName != clipName)
            {
                currentClipName = clipName;
                currentClip = animations != null ? animations.Find(clipName) : null;
                clipStart = Time.time;
                clipFrame = 0f;
            }
            else if (currentClip != null)
            {
                // Shift를 눌렀다 떼어도 같은 총 든 클립의 보폭이 처음부터 다시 시작되지 않는다.
                float fps = runningReload && runClip != null ? runClip.fps : currentClip.fps;
                clipFrame += Time.deltaTime * fps;
            }

            var frames = currentClip?.Frames(spriteDirection);
            var frame = frames != null && frames.Length > 0 ? frames[SelectFrame(state, rolling, frames.Length)] : null;
            if (state is MoveState && !reloadPose && clipName is "walk" or "run" && frames != null && frames.Length > 1)
            {
                // 걷기·달리기 한 루프에 두 걸음: footstepFrame과 그 반 주기 뒤 프레임에 발소리를 낸다.
                int step = Mathf.FloorToInt((clipFrame - footstepFrame) * 2f / frames.Length + 1f);
                if (step != footstepStep) { footstepStep = step; GameAudio.Play(Sfx.Footstep); }
            }
            else footstepStep = int.MinValue;
            frame = frame != null ? frame : restingSprite;
            bool lostArm = HoldArmRestoration || (health != null && health.HasLostArm);
            spriteRenderer.sprite = lostArm ? WithOneArm(frame) : frame;
            spriteRenderer.flipX = flipX;
            var rail = controller.Rail;
            bool showRail = rail.Engaged || RescueRailDeployment > 0f;
            if (RescueCorruption > 0f)
                spriteRenderer.color = Color.Lerp(Color.white, new Color32(118, 72, 159, 255), RescueCorruption);
            if (showRail && spriteRenderer.sprite != null)
            {
                railVisual ??= new RailModeVisual(spriteRenderer);
                railVisual.Show(spriteRenderer.sprite, flipX, visualFacing,
                    rail.Engaged ? rail.Deployment : RescueRailDeployment,
                    rail.Driving && controller.Input.Move.sqrMagnitude > 0.0001f);
            }
            else railVisual?.Hide();
            afterimage?.Tick(spriteRenderer, state is DashState, Time.deltaTime);
            // 피격 무적 동안 깜빡임 (문서 03 §1). 대시 무적은 깜빡이지 않는다.
            spriteRenderer.enabled = health == null || !health.IsBlinking
                || Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0;
            if (state != null)
                controller.Gun.ShowWeapon(attackAim ?? Direction8.ToGroundVector(visualFacing),
                    spriteRenderer.enabled && !rolling && !showRail
                    && (!controller.Input.MovementOnly || RescueCorruption > 0f) && state is not DeadState,
                    visualFacing is Dir8.NE or Dir8.N or Dir8.NW, !lostArm);
        }

        private Sprite WithOneArm(Sprite frame)
        {
            if (frame == null || oneArmAtlas == null || frame.texture.name != "stage1_teddy_model") return frame;
            if (!oneArmFrames.TryGetValue(frame, out var wounded))
            {
                // The wounded atlas is baked from the same rig with the same cells and foot pivots.
                Rect rect = frame.rect;
                wounded = Sprite.Create(oneArmAtlas, rect, frame.pivot / rect.size, frame.pixelsPerUnit,
                    0, SpriteMeshType.FullRect);
                wounded.name = frame.name + "_OneArm";
                oneArmFrames.Add(frame, wounded);
            }
            return wounded;
        }

        private void OnDisable() => railVisual?.Hide();

        internal void HideForDeathSequence()
        {
            enabled = false;
            spriteRenderer.enabled = false;
            controller.Gun.ShowWeapon(Vector2.zero, false, false);
            if (TryGetComponent(out DropShadow shadow)) shadow.Hidden = true;
        }

        private void OnDestroy()
        {
            railVisual?.Dispose();
            foreach (var sprite in oneArmFrames.Values) Destroy(sprite);
        }

        private int SelectFrame(IPlayerState state, bool rolling, int length)
        {
            var elapsed = Time.time - clipStart;
            if (hasFirePose && controller.Motor.IsRecoiling)
                return FrameIn(controller.Motor.RecoilProgress, 1f, 0, length);
            if (rolling) return FrameIn(elapsed, currentClip.Duration, 0, length);
            switch (state)
            {
                case DashState:
                    return FrameIn(elapsed, controller.Motor.DashDuration, 0, length);
                case HurtState:
                    return FrameIn(elapsed, controller.Health.HurtStun, 0, length);
                case RailModeState:
                    return 0;
                default:
                    int frame = Mathf.FloorToInt(clipFrame);
                    return currentClip.loop ? frame % length : Mathf.Min(frame, length - 1);
            }
        }

        private static int FrameIn(float elapsed, float duration, int first, int count) =>
            count <= 1 ? first : first + Mathf.Clamp(Mathf.FloorToInt(elapsed / duration * count), 0, count - 1);
    }
}
