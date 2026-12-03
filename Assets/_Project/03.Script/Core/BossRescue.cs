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
        [SerializeField] private AudioClip cageSound;
        [SerializeField] private AudioClip endingMusic;
        [SerializeField, Min(0.1f)] private float interactRadius = 1.45f;
        [SerializeField] private Vector2 doorwayOffset = new Vector2(1.6f, -0.65f);
        [SerializeField, Min(0.05f)] private float cameraBlendTime = 0.65f;
        [SerializeField, Min(0f)] private float wakeHold = 1.55f;
        [SerializeField, Min(0f)] private float monologueHold = 2f;

        private Sprite openCage, childSprite, doorway, sleepingChild, wakingChild, nightmareStain, joinedHands;
        private AudioSource music;
        private bool started;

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
            var camera = CameraIntroFocus.Approach(focus, 0.77f, cameraBlendTime);

            CreateSprites();
            var cageRenderer = GetComponent<SpriteRenderer>();
            cageRenderer.sprite = openCage;
            if (!GameAudio.Play(Sfx.CageOpen) && cageSound != null) AudioSource.PlayClipAtPoint(cageSound, cage, 0.55f);

            Vector3 childStart = cage + new Vector3(0.05f, -0.10f, 0f);
            Vector3 childByTeddy = Vector3.Lerp(childStart, player.transform.position, 0.6f);
            var child = MakeSprite("Freed child", childSprite, childStart, "Actors", ActorDepth.OrderAt(childStart.y));
            yield return Walk(child, childByTeddy, 0.6f);
            yield return dialogue.PlayTimed("테디…?", 0.55f, "아이");
            yield return dialogue.PlayTimed("데리러 왔어.", 0.55f);

            Vector3 doorFoot = cage + (Vector3)doorwayOffset;
            Vector3 doorCenter = doorFoot + Vector3.up * 0.70f;
            var portal = MakeSprite("Door to waking", doorway, doorCenter, "Actors", ActorDepth.OrderAt(doorFoot.y) - 1);
            SetOpacity(portal, 0f);
            GameAudio.Play(Sfx.PortalOpen);
            yield return Fade(portal, 0f, 1f, 0.45f);

            Vector3 teddyStart = player.transform.position;
            Vector3 besideDoor = doorFoot + new Vector3(-0.65f, -0.32f, 0f);
            Vector3 teddyStop = Vector3.MoveTowards(teddyStart, besideDoor, 0.85f);
            Vector3 childStop = Vector3.Lerp(teddyStop, doorFoot, 0.55f);
            var hands = MakeSprite("Teddy holds the child's hand", joinedHands, HandPosition(teddyStart, child.transform.position),
                "Effects", 1);
            StartCoroutine(Walk(child, childStop, 0.7f));
            yield return WalkTeddy(player, teddyStop, child, hands, 0.7f);
            var stain = MakeSprite("Nightmare at Teddy's feet", nightmareStain,
                player.transform.position + Vector3.up * 0.15f, "Decal", 1010);
            stain.transform.localScale = new Vector3(1.1f, 0.58f, 1f);
            SetOpacity(stain, 0f);
            player.Facing.UpdateFrom(Direction8.ToGround(doorFoot - player.transform.position));
            yield return Fade(stain, 0f, 1f, 0.4f);
            yield return dialogue.PlayTimed("눈 떠. 괜찮아.", 0.45f);
            yield return Fade(hands, 1f, 0f, 0.18f);
            yield return Walk(child, doorFoot, 0.6f);
            yield return Fade(child, 1f, 0f, 0.32f);
            child.enabled = false;
            StartEndingMusic();

            var bedroom = MakeSprite("Child wakes beyond the doorway", sleepingChild, doorCenter, "Effects", 2);
            SetOpacity(bedroom, 0f);
            yield return Fade(bedroom, 0f, 1f, 0.4f);
            yield return new WaitForSecondsRealtime(0.35f);
            bedroom.sprite = wakingChild;
            GameAudio.Play(Sfx.ChildWake);
            GameSession.CompleteGame();
            yield return new WaitForSecondsRealtime(wakeHold);
            portal.enabled = false;
            yield return Fade(bedroom, 1f, 0f, 0.6f);
            yield return Fade(stain, 1f, 0.32f, 0.32f);

            camera?.Release(cameraBlendTime);
            player.Facing.UpdateFrom(new Vector2(0f, -1f));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return dialogue.PlayTimed("……나는 이제 돌아갈 수 없구나.", monologueHold);
            SceneFlow.Load(GameSession.TitleScene, SceneFlow.FadeColor.Black, endingFade);
            if (music != null)
                for (float elapsed = 0f; elapsed < endingFade; elapsed += Time.unscaledDeltaTime)
                {
                    music.volume = 0.5f * (1f - elapsed / endingFade);
                    yield return null;
                }
        }

        private void CreateSprites()
        {
            // 아틀라스의 칸을 32 PPU로 쓰고, 발이 움직이는 아이는 하단을 축으로 둔다.
            Vector2 center = Vector2.one * 0.5f;
            openCage = Art("Open cage", new Rect(0, 64, 48, 64), new Vector2(0.5f, 0f));
            childSprite = Art("Freed child", new Rect(48, 96, 16, 32), new Vector2(0.5f, 0.1f));
            doorway = Art("Golden doorway", new Rect(64, 64, 64, 64), center);
            sleepingChild = Art("Sleeping child", new Rect(128, 0, 64, 64), center);
            wakingChild = Art("Child waking up", new Rect(0, 0, 64, 64), center);
            nightmareStain = Art("Nightmare stain", new Rect(64, 32, 32, 32), center);
            joinedHands = Art("Joined hands", new Rect(97, 53, 12, 8), center);
        }

        private Sprite Art(string spriteName, Rect rect, Vector2 pivot)
        {
            var sprite = Sprite.Create(rescueArt, rect, pivot, 32f, 0, SpriteMeshType.FullRect);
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

        private static IEnumerator Walk(SpriteRenderer actor, Vector3 target, float duration)
        {
            Vector3 from = actor.transform.position;
            actor.flipX = target.x < from.x;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float progress = elapsed / duration;
                Vector3 ground = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, progress));
                actor.transform.position = ground + Vector3.up * (Mathf.Abs(Mathf.Sin(progress * 3f * Mathf.PI)) / 24f);
                actor.sortingOrder = ActorDepth.OrderAt(ground.y);
                yield return null;
            }
            actor.transform.position = target;
            actor.sortingOrder = ActorDepth.OrderAt(target.y);
        }

        private static Vector3 HandPosition(Vector3 teddy, Vector3 child) =>
            Vector3.Lerp(teddy, child, 0.5f) + Vector3.up * 0.35f;

        private static IEnumerator WalkTeddy(PlayerController player, Vector3 target, SpriteRenderer child,
            SpriteRenderer hands, float duration)
        {
            PlayerInputReader input = player.Input;
            input.Scripted = true;
            input.SetEnabled(true);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                Vector2 offset = target - player.transform.position;
                input.ScriptMove = offset.sqrMagnitude > 0.07f ? Direction8.ToGround(offset) : Vector2.zero;
                hands.transform.position = HandPosition(player.transform.position, child.transform.position);
                hands.flipX = child.transform.position.x < player.transform.position.x;
                yield return null;
            }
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
                SetOpacity(renderer, Mathf.Lerp(from, to, elapsed / duration));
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
            foreach (var sprite in new[] { openCage, childSprite, doorway, sleepingChild, wakingChild, nightmareStain, joinedHands })
                if (sprite != null) Destroy(sprite);
        }
    }
}
