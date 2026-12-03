using UnityEngine;

namespace NightmareTeddy.Effects
{
    internal enum GoreVisual { None, Rupture, Fragment, WetBlood, BossCrack, BossBlood }

    internal static class GoreSurface
    {
        private static readonly int ControlId = Shader.PropertyToID("_GoreControl");
        private static readonly int WoundId = Shader.PropertyToID("_Wound");
        private static readonly int SpriteRectId = Shader.PropertyToID("_SpriteRect");

        public static Vector2 ToSpritePoint(SpriteRenderer source, Vector2 world)
        {
            Vector2 local = source.transform.InverseTransformPoint(world);
            if (source.flipX) local.x = -local.x;
            if (source.flipY) local.y = -local.y;
            var bounds = source.sprite.bounds;
            return new Vector2(Mathf.InverseLerp(bounds.min.x, bounds.max.x, local.x),
                Mathf.InverseLerp(bounds.min.y, bounds.max.y, local.y));
        }

        public static void Draw(SpriteRenderer view, MaterialPropertyBlock properties, GoreVisual mode,
            float progress, Vector4 wound, float style = 0f, float pulse = 0f)
        {
            var bounds = view.sprite.bounds;
            properties.SetVector(SpriteRectId, new Vector4(bounds.min.x, bounds.min.y,
                1f / Mathf.Max(0.001f, bounds.size.x), 1f / Mathf.Max(0.001f, bounds.size.y)));
            properties.SetVector(ControlId, new Vector4((float)mode, progress, style, pulse));
            properties.SetVector(WoundId, wound);
            view.SetPropertyBlock(properties);
        }
    }
}
