using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>Plays the child's 8-direction sprite clips on the cutscene's unscaled clock.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RescueChildAnimation : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private SpriteAnimationSet spriteSet;
        private SpriteAnimationSet.Clip clip;
        private Dir8 facing = Dir8.S;
        private float startedAt, playbackSpeed;

        internal void Initialize(SpriteAnimationSet set) => spriteSet = set;

        internal void Face(Vector2 offset)
        {
            facing = Direction8.FromWorld(offset, facing);
            RefreshFrame();
        }

        internal float Play(string clipName, bool paused = false, float speed = 1f)
        {
            clip = spriteSet.Find(clipName);
            startedAt = Time.unscaledTime;
            playbackSpeed = speed;
            RefreshFrame();
            enabled = !paused;
            return clip != null ? clip.Duration / playbackSpeed : 0f;
        }

        private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

        private void LateUpdate() => RefreshFrame();

        private void RefreshFrame()
        {
            if (clip == null) return;
            Sprite[] frames = clip.Frames(facing);
            int frame = Mathf.FloorToInt((Time.unscaledTime - startedAt) * clip.fps * playbackSpeed);
            spriteRenderer.sprite = frames[clip.loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1)];
        }
    }
}
