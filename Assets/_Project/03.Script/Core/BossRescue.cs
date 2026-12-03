using System.Collections;
using NightmareTeddy.Effects;
using NightmareTeddy.Player;
using NightmareTeddy.UI;
using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>보스방 안에서 새장을 열고 아이를 현실로 보내는 엔딩.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BossRescue : MonoBehaviour
    {
        [SerializeField] private Texture2D rescueArt;
        [SerializeField] private Texture2D childEndingScenery;
        [SerializeField] private SpriteAnimationSet childAnimations;
        [Tooltip("대화창에서 아이가 말할 때 쓰는 초상화")]
        [SerializeField] private Sprite childPortrait;
        [SerializeField] private AudioClip cageSound;
        [SerializeField] private AudioClip endingMusic;
        [SerializeField, Min(0.1f)] private float interactRadius = 1.45f;
        [SerializeField] private Vector2 doorwayOffset = new Vector2(1.6f, -0.65f);
        [SerializeField, Min(0.05f)] private float cameraBlendTime = 0.65f;
        [SerializeField, Min(0.1f)] private float portalOpenTime = 1.65f;
        [SerializeField, Min(0.1f)] private float dreamReturnTime = 1.7f;
        [SerializeField, Min(0.1f)] private float portalCloseTime = 1.3f;
        [SerializeField, Min(0f)] private float wakeHold = 1.55f;
        [SerializeField, Min(0f)] private float monologueHold = 2f;
        [SerializeField, Min(0.1f)] private float farewellFadeOut = 4f;

        private Sprite closedCage, openCage, doorway, bedroomArt, nightmareStain, joinedHands;
        private SpriteRenderer child;
        private RescueChildAnimation childAnimation;
        private RescuePortal portal;
        private AudioSource music;
        private bool started;

        private void Awake()
        {
            CreateSprites();
            var cageRenderer = GetComponent<SpriteRenderer>();
            cageRenderer.sprite = closedCage;
            child = MakeSprite("Child in the cage", null,
                transform.position + Vector3.up * (12f / 32f), cageRenderer.sortingLayerName, cageRenderer.sortingOrder - 1);
            child.transform.localScale = Vector3.one * 0.80f;
            childAnimation = AnimateChild(child, "caged");
        }

        internal IEnumerator Play(PlayerController player, RoomHud hud, float endingFade)
        {
            if (started) yield break;
            started = true;
            IntroMonologue dialogue = hud.BeginRescueDialogue();
            PlayerInputReader input = player.Input;
            player.StopForRescue();
            input.BeginRescueMovement();
            Vector3 cage = transform.position;
            // 새장은 보스방 북쪽 벽 너머에 놓여 있으므로 방 안쪽에서 손이 닿는 지점을 쓴다.
            Vector3 interaction = cage + Vector3.down * 0.55f;
            Vector3 prompt = cage + Vector3.up * 1.8f;
            while (true)
            {
                bool near = input.Enabled &&
                    Direction8.ToGround(interaction - player.transform.position).sqrMagnitude <= interactRadius * interactRadius;
                dialogue.ShowRescuePrompt(Camera.main, prompt, near);
                if (input.ConsumeRescuePress() && near) break;
                yield return null;
            }

            dialogue.ShowRescuePrompt(null, prompt, false);
            input.SetEnabled(false);
            player.StopForRescue();
            player.Facing.UpdateFrom(Direction8.ToGround(cage - player.transform.position));
            var focus = new GameObject("Rescue camera focus").transform;
            focus.SetParent(transform, false);
            focus.position = Vector3.Lerp(player.transform.position, cage + (Vector3)doorwayOffset, 0.5f);
            const float rescueZoom = 0.77f;
            const float bedsideZoom = 0.60f;
            var camera = CameraIntroFocus.Approach(focus, rescueZoom, cameraBlendTime);

            var cageRenderer = GetComponent<SpriteRenderer>();
            cageRenderer.sprite = openCage;
            if (!GameAudio.Play(Sfx.CageOpen) && cageSound != null) AudioSource.PlayClipAtPoint(cageSound, cage, 0.55f);

            Vector3 childStart = child.transform.position;
            // Stage the child at Teddy's side so the reach is visible from the cutscene camera.
            float doorwaySide = Mathf.Sign(doorwayOffset.x);
            Vector3 childByTeddy = player.transform.position + new Vector3(doorwaySide * 0.62f, 0.10f, 0f);
            child.name = "Freed child";
            child.sortingLayerName = "Actors";
            child.sortingOrder = ActorDepth.OrderAt(childStart.y);
            childAnimation.Face(childByTeddy - childStart);
            childAnimation.Play("stand");
            yield return new WaitForSecondsRealtime(childAnimations.Find("stand").Duration);
            yield return WalkChild(childByTeddy, 0.6f);
            childAnimation.Face(player.transform.position - childByTeddy);
            childAnimation.Play("reach");
            yield return dialogue.PlayTimed("테디…?", 0.55f, "아이", speakerFace: childPortrait);
            yield return dialogue.PlayTimed("데리러 왔어.", 0.55f);

            Vector3 doorFoot = cage + (Vector3)doorwayOffset;
            Vector3 doorDirection = Direction8.ToVector(Dir8.NE);
            Vector3 doorInside = doorFoot + doorDirection * 0.27f;
            portal = new RescuePortal(transform, doorFoot, ActorDepth.OrderAt(doorInside.y) - 1, doorway, bedroomArt);
            var wakingChild = portal.AddSleeper(doorFoot + Vector3.up * (33f / 32f));
            wakingChild.transform.localScale = Vector3.one * 0.72f;
            var wakeAnimation = AnimateChild(wakingChild, "wake", paused: true);
            wakeAnimation.Face(Direction8.ToVector(Dir8.SE));
            var breathing = StartCoroutine(BreatheInBed(wakingChild.transform));

            StartCoroutine(MoveFocus(camera, focus, doorFoot + Vector3.up * 0.85f, rescueZoom, cameraBlendTime));
            GameAudio.Play(Sfx.PortalOpen);
            yield return portal.Animate(opening: true, duration: portalOpenTime);
            yield return new WaitForSecondsRealtime(0.85f);

            Vector3 teddyStart = player.transform.position;
            Vector3 besideDoor = doorFoot + new Vector3(-0.65f, -0.32f, 0f);
            Vector3 teddyStop = Vector3.MoveTowards(teddyStart, besideDoor, 0.85f);
            Vector3 childStop = Vector3.Lerp(teddyStop, doorFoot - doorDirection * 0.34f, 0.55f);
            var hands = MakeSprite("Teddy holds the child's hand", joinedHands, HandPosition(teddyStart, child.transform.position),
                "Effects", 1);
            yield return WalkTeddy(player, teddyStop, childStop, hands, 0.9f);
            var stain = MakeSprite("Nightmare at Teddy's feet", nightmareStain,
                player.transform.position + Vector3.up * 0.15f, "Decal", 1010);
            stain.transform.localScale = new Vector3(1.1f, 0.58f, 1f);
            SetOpacity(stain, 0f);
            player.Facing.UpdateFrom(Direction8.ToGround(doorFoot - player.transform.position));
            childAnimation.Face(player.transform.position - childStop);
            childAnimation.Play("reach");
            yield return dialogue.PlayTimed("눈 떠. 괜찮아.", 0.45f);
            yield return Fade(hands, 1f, 0f, 0.18f);
            yield return WalkChild(doorInside, 1.0f);
            StartEndingMusic();
            portal.Admit(child);
            Vector3 bedsideFocus = wakingChild.transform.position + Vector3.up * 0.43f;
            float bedsideBlend = Mathf.Min(cameraBlendTime, dreamReturnTime * 0.45f);
            StartCoroutine(MoveFocus(camera, focus, bedsideFocus, bedsideZoom, bedsideBlend));
            yield return ReturnToBody(wakingChild);
            yield return new WaitForSecondsRealtime(0.5f);
            StopCoroutine(breathing);
            wakingChild.transform.localScale = Vector3.one * 0.72f;

            wakingChild.name = "Child wakes beyond the doorway";
            float wakeDuration = wakeAnimation.Play("wake", speed: 0.52f);
            GameAudio.Play(Sfx.ChildWake);
            bool railUnlocked = GameSession.RailModeUnlocked;
            GameSession.CompleteGame();
            yield return new WaitForSecondsRealtime(wakeDuration + wakeHold);

            Vector3 farewellFocus = Vector3.Lerp(player.transform.position, doorFoot, 0.22f) + Vector3.up * 0.48f;
            yield return MoveFocus(camera, focus, farewellFocus, rescueZoom, cameraBlendTime);
            yield return dialogue.PlayTimed("난 돌아갈 수 없구나...", monologueHold);
            yield return portal.Animate(opening: false, duration: portalCloseTime);
            portal.Dispose();
            portal = null;
            player.Facing.UpdateFrom(new Vector2(0f, -1f));
            yield return RevealNightmare(player.GetComponent<PlayerVisual>(), stain, railUnlocked);
            yield return dialogue.PlayTimed("널 구하려고 싸울수록… 나도 악몽의 일부가 되어 갔어.", monologueHold);
            yield return dialogue.PlayTimed("주인님.. 그동안 고마웠어...", 1.2f, keepVisible: true);
            SceneFlow.Load(GameSession.TitleScene, SceneFlow.FadeColor.Black, farewellFadeOut, revealTime: endingFade);
            if (music == null) yield break;
            float volume = music.volume;
            for (float elapsed = 0f; elapsed < farewellFadeOut; elapsed += Time.unscaledDeltaTime)
            {
                music.volume = volume * (1f - elapsed / farewellFadeOut);
                yield return null;
            }
        }

        private IEnumerator ReturnToBody(SpriteRenderer sleeper)
        {
            Vector3 from = child.transform.position;
            Vector3 centerOffset = child.bounds.center - from;
            Vector3 startScale = child.transform.localScale;
            Vector3 bed = sleeper.bounds.center;
            childAnimation.Face(bed - child.bounds.center);
            childAnimation.Play("walk");

            for (float elapsed = 0f;; elapsed += Time.unscaledDeltaTime)
            {
                float progress = Mathf.Clamp01(elapsed / dreamReturnTime);
                float merge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.46f, 0.94f, progress));
                float scale = Mathf.Lerp(1f, 0.18f, merge);
                Vector3 target = bed - centerOffset * scale;
                child.transform.position = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, progress))
                    + Vector3.up * (0.24f * Mathf.Sin(progress * Mathf.PI));
                child.transform.localScale = startScale * scale;
                child.color = Color.Lerp(Color.white, new Color32(255, 224, 150, 0), merge);
                portal.DrawReturn(from + centerOffset, bed, progress);
                if (progress >= 1f) break;
                yield return null;
            }
            child.gameObject.SetActive(false);
        }

        private static IEnumerator BreatheInBed(Transform body)
        {
            Vector3 restScale = body.localScale;
            float start = Time.unscaledTime;
            while (true)
            {
                float breath = 0.018f * (1f - Mathf.Cos((Time.unscaledTime - start) * Mathf.PI * 1.15f));
                body.localScale = new Vector3(restScale.x, restScale.y * (1f + breath), restScale.z);
                yield return null;
            }
        }

        private static IEnumerator MoveFocus(CameraIntroFocus camera, Transform focus, Vector3 target, float zoom, float duration)
        {
            Vector3 from = focus.position;
            float startZoom = camera != null ? camera.ZoomScale : zoom;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                focus.position = Vector3.Lerp(from, target, progress);
                if (camera != null) camera.ZoomScale = Mathf.Lerp(startZoom, zoom, progress);
                yield return null;
            }
            focus.position = target;
            if (camera != null) camera.ZoomScale = zoom;
        }

        private IEnumerator RevealNightmare(PlayerVisual visual, SpriteRenderer stain, bool railUnlocked)
        {
            var smoke = new BossPatternEffects.Smoke(transform);
            Vector2 foot = stain.transform.position;
            const float duration = 2.3f;
            GameAudio.Play(Sfx.BossSmokeOut);
            for (float elapsed = 0f;; elapsed += Time.unscaledDeltaTime)
            {
                float progress = Mathf.Clamp01(elapsed / duration);
                float corruption = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.75f, progress));
                float billow = Mathf.Sin(progress * Mathf.PI);
                visual.RescueCorruption = corruption;
                visual.RescueRailDeployment = railUnlocked ? corruption : 0f;
                stain.transform.localScale = new Vector3(1.1f + corruption, 0.58f + corruption * 0.45f, 1f);
                SetOpacity(stain, corruption);
                smoke.Draw(foot + Vector2.up * (0.55f * billow), 0.2f + corruption * 0.52f,
                    0.16f + billow * 0.2f, billow * 0.85f, progress * 5f, 0.5f + billow * 0.6f);
                if (progress >= 1f) break;
                yield return null;
            }
            smoke.Finish();
        }

        private void CreateSprites()
        {
            Vector2 center = Vector2.one * 0.5f;
            // Both portal frames use the same threshold anchor, 81 pixels from the top.
            Vector2 threshold = new Vector2(0.5f, 15f / 96f);
            closedCage = Art("Closed cage", new Rect(0, 0, 48, 64), new Vector2(0.5f, 0f), childEndingScenery);
            openCage = Art("Open cage", new Rect(0, 64, 48, 64), new Vector2(0.5f, 0f));
            doorway = Art("Golden doorway", new Rect(64, 32, 96, 96), threshold, childEndingScenery);
            bedroomArt = Art("Bedroom interior", new Rect(160, 32, 96, 96), threshold, childEndingScenery);
            nightmareStain = Art("Nightmare stain", new Rect(64, 32, 32, 32), center);
            joinedHands = Art("Joined hands", new Rect(97, 53, 12, 8), center);
        }

        private Sprite Art(string spriteName, Rect rect, Vector2 pivot, Texture2D texture = null)
        {
            var sprite = Sprite.Create(texture != null ? texture : rescueArt, rect, pivot, 32f, 0, SpriteMeshType.FullRect);
            sprite.name = spriteName;
            return sprite;
        }

        private SpriteRenderer MakeSprite(string objectName, Sprite sprite, Vector3 position, string layer, int order)
        {
            var renderer = new GameObject(objectName).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.transform.position = position;
            renderer.sprite = sprite;
            renderer.sortingLayerName = layer;
            renderer.sortingOrder = order;
            return renderer;
        }

        private RescueChildAnimation AnimateChild(SpriteRenderer actor, string clipName, bool paused = false)
        {
            var animation = actor.gameObject.AddComponent<RescueChildAnimation>();
            animation.Initialize(childAnimations);
            animation.Play(clipName, paused);
            return animation;
        }

        private IEnumerator WalkChild(Vector3 target, float duration)
        {
            Vector3 from = BeginChildWalk(target);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                MoveChild(from, target, elapsed / duration);
                yield return null;
            }
            EndChildWalk(target);
        }

        private Vector3 BeginChildWalk(Vector3 target)
        {
            Vector3 from = child.transform.position;
            childAnimation.Face(target - from);
            childAnimation.Play("walk");
            return from;
        }

        private void MoveChild(Vector3 from, Vector3 target, float progress)
        {
            Vector3 ground = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, progress));
            child.transform.position = ground;
            child.sortingOrder = ActorDepth.OrderAt(ground.y);
        }

        private void EndChildWalk(Vector3 target)
        {
            MoveChild(target, target, 1f);
            childAnimation.Play("idle");
        }

        private static Vector3 HandPosition(Vector3 teddy, Vector3 child) =>
            Vector3.Lerp(teddy, child, 0.5f) + Vector3.up * 0.35f;

        private IEnumerator WalkTeddy(PlayerController player, Vector3 target, Vector3 childTarget,
            SpriteRenderer hands, float duration)
        {
            Vector3 childFrom = BeginChildWalk(childTarget);
            PlayerInputReader input = player.Input;
            input.Scripted = true;
            input.SetEnabled(true);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                MoveChild(childFrom, childTarget, elapsed / duration);
                Vector2 offset = target - player.transform.position;
                input.ScriptMove = offset.sqrMagnitude > 0.07f ? Direction8.ToGround(offset) : Vector2.zero;
                hands.transform.position = HandPosition(player.transform.position, child.transform.position);
                hands.flipX = child.transform.position.x < player.transform.position.x;
                yield return null;
            }
            EndChildWalk(childTarget);
            input.ScriptMove = Vector2.zero;
            input.Scripted = false;
            input.SetEnabled(false);
            player.StopForRescue();
            hands.transform.position = HandPosition(player.transform.position, child.transform.position);
        }

        private static IEnumerator Fade(SpriteRenderer renderer, float from, float to, float duration)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float opacity = Mathf.Lerp(from, to, elapsed / duration);
                SetOpacity(renderer, opacity);
                yield return null;
            }
            SetOpacity(renderer, to);
        }

        private static void SetOpacity(SpriteRenderer renderer, float opacity) =>
            renderer.color = new Color(1f, 1f, 1f, opacity);

        private void StartEndingMusic()
        {
            // 은행에 엔딩곡이 있으면 GameAudio가 틀고, 타이틀로 넘어갈 때 타이틀곡으로 교차 페이드한다.
            if (GameAudio.HasBgm(Bgm.Ending))
            {
                GameAudio.PlayBgm(Bgm.Ending);
                return;
            }
            if (endingMusic == null) return;
            music = gameObject.AddComponent<AudioSource>();
            music.clip = endingMusic;
            music.volume = 0.5f;
            music.Play();
        }

        private void OnDestroy()
        {
            portal?.Dispose();
            foreach (var sprite in new[] { closedCage, openCage, doorway, bedroomArt, nightmareStain, joinedHands })
                if (sprite != null) Destroy(sprite);
        }
    }
}
