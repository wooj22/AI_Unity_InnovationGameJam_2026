using System.Collections.Generic;
using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>
    /// 공격 판정 (문서 04 §6-1, 13 §4).
    /// ① Physics2D.OverlapCircle(화면 좌표, 형상의 가장 먼 거리 + 0.5)로 후보를 모으고
    /// ② 후보의 발밑 위치(Transform)를 바닥 좌표로 바꿔 형상 안인지 검사한다.
    /// ③ 적 몸 반지름만큼 형상을 넓혀 본다. 몸 반지름은 콜라이더 가로 반폭(bounds.extents.x)을 쓴다.
    /// </summary>
    public static class HitQuery
    {
        private static readonly List<Collider2D> Buffer = new List<Collider2D>(32);

        /// <summary>부채꼴. origin은 화면 좌표, forward는 바닥 좌표 단위 벡터, angle은 전체 각도.</summary>
        public static void Fan(Vector2 origin, Vector2 forward, float radius, float angle, LayerMask mask, List<Collider2D> results)
        {
            results.Clear();
            Gather(origin, radius, mask);
            Vector2 g0 = Direction8.ToGround(origin);
            float halfAngle = angle * 0.5f;
            foreach (var c in Buffer)
            {
                float body = BodyRadius(c);
                Vector2 d = Direction8.ToGround(c.transform.position) - g0;
                float dist = d.magnitude;
                if (dist > radius + body) continue;
                if (dist <= body) { results.Add(c); continue; } // 몸이 원점에 겹침
                // 몸 반지름만큼 각도 여유
                float slack = Mathf.Asin(Mathf.Clamp01(body / dist)) * Mathf.Rad2Deg;
                if (Vector2.Angle(forward, d) > halfAngle + slack) continue;
                results.Add(c);
            }
        }

        /// <summary>원. center는 화면 좌표, radius는 바닥 거리.</summary>
        public static void Circle(Vector2 center, float radius, LayerMask mask, List<Collider2D> results)
        {
            results.Clear();
            Gather(center, radius, mask);
            Vector2 g0 = Direction8.ToGround(center);
            foreach (var c in Buffer)
            {
                float r = radius + BodyRadius(c);
                if ((Direction8.ToGround(c.transform.position) - g0).sqrMagnitude <= r * r)
                    results.Add(c);
            }
        }

        /// <summary>
        /// 직사각형 (윙). origin에서 forward 방향 0 ~ length, 축 좌우 width/2씩. 모두 바닥 기준.
        /// </summary>
        public static void Box(Vector2 origin, Vector2 forward, float length, float width, LayerMask mask, List<Collider2D> results)
        {
            results.Clear();
            Gather(origin, Mathf.Sqrt(length * length + width * width * 0.25f), mask);
            Vector2 g0 = Direction8.ToGround(origin);
            Vector2 side = new Vector2(-forward.y, forward.x);
            float half = width * 0.5f;
            foreach (var c in Buffer)
            {
                float body = BodyRadius(c);
                Vector2 d = Direction8.ToGround(c.transform.position) - g0;
                float along = Vector2.Dot(d, forward);
                if (along < -body || along > length + body) continue;
                if (Mathf.Abs(Vector2.Dot(d, side)) > half + body) continue;
                results.Add(c);
            }
        }

        /// <summary>바닥 좌표에서 forward 쪽으로 distance 떨어진 지점의 화면 좌표.</summary>
        public static Vector2 PointAhead(Vector2 origin, Vector2 groundForward, float distance) =>
            origin + Direction8.ToScreen(groundForward * distance);

        /// <summary>바닥 좌표에서 from → to 단위 벡터. 겹쳐 있으면 fallback.</summary>
        public static Vector2 GroundDirection(Vector2 from, Vector2 to, Vector2 fallback)
        {
            Vector2 d = Direction8.ToGround(to) - Direction8.ToGround(from);
            return d.sqrMagnitude > 0.0001f ? d.normalized : fallback;
        }

        private static float BodyRadius(Collider2D c) => c.bounds.extents.x;

        // 바닥 반지름 r은 화면에서 가로 r, 세로 r×0.5 이하라서 화면 원 r 안에 모두 들어온다.
        private static void Gather(Vector2 center, float radius, LayerMask mask)
        {
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = mask, useTriggers = true };
            Physics2D.OverlapCircle(center, radius + 0.5f, filter, Buffer);
        }

        // ---- Gizmo (화면에서 세로 0.5배로 보이게) ----

        public static void DrawFanGizmo(Vector2 origin, Vector2 forward, float radius, float angle)
        {
            Vector2 g0 = Direction8.ToGround(origin);
            float baseAngle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            const int segments = 16;
            Vector3 prev = Direction8.ToScreen(g0);
            for (int i = 0; i <= segments; i++)
            {
                float a = (baseAngle - angle * 0.5f + angle * i / segments) * Mathf.Deg2Rad;
                Vector3 p = Direction8.ToScreen(g0 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
            Gizmos.DrawLine(prev, Direction8.ToScreen(g0));
        }

        public static void DrawBoxGizmo(Vector2 origin, Vector2 forward, float length, float width)
        {
            Vector2 g0 = Direction8.ToGround(origin);
            Vector2 side = new Vector2(-forward.y, forward.x) * (width * 0.5f);
            Vector3 a = Direction8.ToScreen(g0 + side), b = Direction8.ToScreen(g0 + side + forward * length);
            Vector3 c = Direction8.ToScreen(g0 - side + forward * length), d = Direction8.ToScreen(g0 - side);
            Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c); Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);
        }

        public static void DrawCircleGizmo(Vector2 center, float radius)
        {
            Vector2 g0 = Direction8.ToGround(center);
            const int segments = 24;
            Vector3 prev = Direction8.ToScreen(g0 + Vector2.right * radius);
            for (int i = 1; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                Vector3 p = Direction8.ToScreen(g0 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
    }
}
