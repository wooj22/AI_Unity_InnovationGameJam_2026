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
        [SerializeField, Min(0f)] private float wakeHold = 1.55f;
        [SerializeField, Min(0f)] private float monologueHold = 2f;
        [SerializeField, Min(0.1f)] private float farewellFadeOut = 4f;

        private Sprite closedCage, openCage, doorway, bedroomArt, nightmareStain, joinedHands;
        private SpriteRenderer child;
        private RescueChildAnimation childAnimation;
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
            CameraIntroFocus.Approach(focus, 0.77f, cameraBlendTime);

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
            Vector3 doorInside = doorFoot + doorDirection * 0.45f;
            var portal = MakeSprite("Door to waking", doorway, doorFoot, "Actors", ActorDepth.OrderAt(doorInside.y) - 1);
            SetOpacity(portal, 0f);
            GameAudio.Play(Sfx.PortalOpen);
            yield return Fade(portal, 0f, 1f, 0.45f);

            Vector3 teddyStart = player.transform.position;
            Vector3 besideDoor = doorFoot + new Vector3(-0.65f, -0.32f, 0f);
            Vector3 teddyStop = Vector3.MoveTowards(teddyStart, besideDoor, 0.85f);
            Vector3 childStop = Vector3.Lerp(teddyStop, doorFoot - doorDirection * 0.34f, 0.55f);
            var hands = MakeSprite("Teddy holds the child's hand", joinedHands, HandPosition(teddyStart, child.transform.position),
                "Effects", 1);
            yield return WalkTeddy(player, teddyStop, childStop, hands, 0.7f);
            var stain = MakeSprite("Nightmare at Teddy's feet", nightmareStain,
                player.transform.position + Vector3.up * 0.15f, "Decal", 1010);
            stain.transform.localScale = new Vector3(1.1f, 0.58f, 1f);
            SetOpacity(stain, 0f);
            player.Facing.UpdateFrom(Direction8.ToGround(doorFoot - player.transform.position));
            childAnimation.Face(player.transform.position - childStop);
            childAnimation.Play("reach");
            yield return dialogue.PlayTimed("눈 떠. 괜찮아.", 0.45f);
            yield return Fade(hands, 1f, 0f, 0.18f);
            yield return WalkChild(doorFoot, 0.6f);
            yield return WalkChild(doorInside, 0.32f, fadeOut: true);
            child.gameObject.SetActive(false);
            bool railUnlocked = GameSession.RailModeUnlocked;
            StartEndingMusic();

            // Keep the view through the door behind Teddy, with the child above the bed.
            var bedroom = MakeSprite("Bedroom beyond the doorway", bedroomArt, doorFoot,
                portal.sortingLayerName, portal.sortingOrder + 1);
            var wakingChild = MakeSprite("Child wakes beyond the doorway", null,
                doorFoot + Vector3.up * (33f / 32f), bedroom.sortingLayerName, bedroom.sortingOrder + 1);
            wakingChild.transform.localScale = Vector3.one * 0.72f;
            var wakeAnimation = AnimateChild(wakingChild, "wake", paused: true);
            wakeAnimation.Face(Direction8.ToVector(Dir8.SE));
            SetOpacity(bedroom, 0f);
            yield return Fade(bedroom, 0f, 1f, 0.4f, wakingChild);
            yield return new WaitForSecondsRealtime(0.35f);
            wakeAnimation.Play("wake");
            GameAudio.Play(Sfx.ChildWake);
            GameSession.CompleteGame();
            yield return new WaitForSecondsRealtime(wakeHold);
            yield return Fade(bedroom, 1f, 0f, 0.6f, wakingChild);

            player.Facing.UpdateFrom(new Vector2(0f, -1f));
            yield return dialogue.PlayTimed("난 돌아갈 수 없구나...", monologueHold);
            yield return RevealNightmare(player.GetComponent<PlayerVisual>(), portal, stain, railUnlocked);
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

        private IEnumerator RevealNightmare(PlayerVisual visual, SpriteRenderer portal, SpriteRenderer stain, bool railUnlocked)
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
                SetOpacity(portal, 1f - corruption);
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

        private IEnumerator WalkChild(Vector3 target, float duration, bool fadeOut = false)
        {
            Vector3 from = BeginChildWalk(target);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float progress = elapsed / duration;
                MoveChild(from, target, progress);
                if (fadeOut) SetOpacity(child, 1f - progress);
                yield return null;
            }
            EndChildWalk(target);
            if (fadeOut) SetOpacity(child, 0f);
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

        private static IEnumerator Fade(SpriteRenderer renderer, float from, float to, float duration,
            SpriteRenderer companion = null)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float opacity = Mathf.Lerp(from, to, elapsed / duration);
                SetOpacity(renderer, opacity);
                if (companion != null) SetOpacity(companion, opacity);
                yield return null;
            }
            SetOpacity(renderer, to);
            if (companion != null) SetOpacity(companion, to);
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
            foreach (var sprite in new[] { closedCage, openCage, doorway, bedroomArt, nightmareStain, joinedHands })
                if (sprite != null) Destroy(sprite);
        }
    }
}
