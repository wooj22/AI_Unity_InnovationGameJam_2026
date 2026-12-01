using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>8방향. 반시계 방향 순서(E부터 45도씩)라서 각도로 바로 변환된다.</summary>
    public enum Dir8 { E, NE, N, NW, W, SW, S, SE }

    /// <summary>
    /// 플레이어와 몬스터가 공통으로 쓰는 8방향 변환 유틸.
    /// 스프라이트는 S, SE, E, NE, N 5방향만 그리고 왼쪽 3방향(SW, W, NW)은 좌우 반전으로 쓴다.
    /// </summary>
    public static class Direction8
    {
        private const float DeadZoneSqr = 0.0001f;
        private static readonly float Diag = Mathf.Sqrt(0.5f);

        private static readonly Vector2[] Vectors =
        {
            new Vector2(1f, 0f),       // E
            new Vector2(Diag, Diag),   // NE
            new Vector2(0f, 1f),       // N
            new Vector2(-Diag, Diag),  // NW
            new Vector2(-1f, 0f),      // W
            new Vector2(-Diag, -Diag), // SW
            new Vector2(0f, -1f),      // S
            new Vector2(Diag, -Diag),  // SE
        };

        /// <summary>벡터를 가장 가까운 8방향으로 바꾼다. 입력이 거의 0이면 fallback(마지막 방향)을 돌려준다.</summary>
        public static Dir8 FromVector(Vector2 v, Dir8 fallback)
        {
            if (v.sqrMagnitude < DeadZoneSqr) return fallback;
            float angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; // -180 ~ 180, E = 0
            int index = Mathf.RoundToInt(angle / 45f);
            return (Dir8)((index % 8 + 8) % 8);
        }

        /// <summary>8방향의 단위 벡터.</summary>
        public static Vector2 ToVector(Dir8 dir) => Vectors[(int)dir];

        /// <summary>임의의 벡터를 8방향 단위 벡터로 스냅한다 (몬스터 8방향 이동용). 입력이 0이면 Vector2.zero.</summary>
        public static Vector2 Snap(Vector2 v) =>
            v.sqrMagnitude < DeadZoneSqr ? Vector2.zero : ToVector(FromVector(v, Dir8.S));

        /// <summary>애니메이션에 쓸 그려진 방향(5방향)과 좌우 반전 여부.</summary>
        public static Dir8 ToSpriteDir(Dir8 dir, out bool flipX)
        {
            switch (dir)
            {
                case Dir8.W: flipX = true; return Dir8.E;
                case Dir8.NW: flipX = true; return Dir8.NE;
                case Dir8.SW: flipX = true; return Dir8.SE;
                default: flipX = false; return dir;
            }
        }
    }
}
