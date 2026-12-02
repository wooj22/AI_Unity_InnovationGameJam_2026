using System.Collections.Generic;
using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    internal sealed class BossArena
    {
        private const int SampleAttempts = 64;
        private const float WallClearance = 0.15f;
        private readonly Vector2[] floor;
        private readonly Bounds bounds;
        private readonly LayerMask wallMask = LayerMask.GetMask("Wall");
        private readonly LayerMask bodyMask = LayerMask.GetMask("Wall", "Player", "Enemy");

        public BossArena(EdgeCollider2D walls)
        {
            bounds = walls.bounds;
            floor = walls.points;
            for (int i = 0; i < floor.Length; i++)
                floor[i] = walls.transform.TransformPoint(floor[i] + walls.offset);
        }

        public bool TryFind(Vector2 player, float playerClearance, Vector2 offset, float radius,
            Vector2 origin, float travelDistance, IReadOnlyList<Vector2> used, Transform[] fallback,
            out Vector2 position, float maxPlayerDistance = float.PositiveInfinity)
        {
            Vector2 oldBearing = Direction8.ToGround(origin - player).normalized;
            for (int i = 0; i < SampleAttempts; i++)
            {
                var candidate = new Vector2(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y, bounds.max.y));
                if (!IsValid(candidate)) continue;
                position = candidate;
                return true;
            }

            if (fallback != null && fallback.Length > 0)
            {
                int start = Random.Range(0, fallback.Length);
                for (int i = 0; i < fallback.Length; i++)
                {
                    var anchor = fallback[(start + i) % fallback.Length];
                    if (anchor == null || !IsValid(anchor.position)) continue;
                    position = anchor.position;
                    return true;
                }
            }

            position = default;
            return false;

            bool IsValid(Vector2 point)
            {
                Vector2 fromPlayer = Direction8.ToGround(point - player);
                if (fromPlayer.sqrMagnitude < playerClearance * playerClearance) return false;
                if (fromPlayer.sqrMagnitude > maxPlayerDistance * maxPlayerDistance) return false;
                if (travelDistance > 0f)
                {
                    if (Direction8.ToGround(point - origin).sqrMagnitude < travelDistance * travelDistance) return false;
                    if (Vector2.Dot(oldBearing, fromPlayer.normalized) > 0.35f) return false;
                }

                if (used != null)
                {
                    foreach (Vector2 taken in used)
                        if (Direction8.ToGround(point - taken).sqrMagnitude < 2.25f) return false;
                }
                return HasClearance(point, offset, radius);
            }
        }

        public bool HasClearance(Vector2 point, Vector2 offset, float radius)
        {
            Vector2 center = point + offset;
            return Contains(point) && Contains(center)
                && Physics2D.OverlapCircle(point, WallClearance, wallMask) == null
                && Physics2D.OverlapCircle(center, radius + WallClearance, bodyMask) == null;
        }

        private bool Contains(Vector2 point)
        {
            // Horizontal ray crossing works for the indented back wall as well as the diamond edges.
            bool inside = false;
            for (int i = 0, j = floor.Length - 1; i < floor.Length; j = i++)
            {
                Vector2 a = floor[j], b = floor[i];
                if ((a.y > point.y) == (b.y > point.y)) continue;
                float x = a.x + (b.x - a.x) * (point.y - a.y) / (b.y - a.y);
                if (point.x < x) inside = !inside;
            }
            return inside;
        }
    }
}
