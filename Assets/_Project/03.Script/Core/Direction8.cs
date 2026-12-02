using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>8방향. 반시계 방향 순서(E부터)라서 바닥 좌표의 45도 단위 각도로 바로 변환된다.</summary>
    public enum Dir8 { E, NE, N, NW, W, SW, S, SE }

    /// <summary>
    /// 방향 처리 공용 유틸 (개발 기획서 문서 13).
    /// - 이동: 8방향. 상하좌우는 화면 축, 대각선은 아이소 각도(26.57°).
    /// - 이동 Facing: 대각선 4방향(NE, NW, SW, SE). 한 축만 입력하면 다른 축은 직전 Facing 유지.
    /// - 스프라이트: SE·NE만 있고 SW·NW는 좌우 반전.
    /// - 판정 거리: 바닥 좌표 = (화면 x, 화면 y ÷ groundYScale). 바닥 좌표에서 대각선은 정확히 45°.
    /// 값은 ViewConfig가 Configure로 넣는다. 넣지 않으면 확정값(26.57°, 0.5)을 쓴다.
    /// </summary>
    public static class Direction8
    {
        private const float DeadZoneSqr = 0.0001f;

        public static float DiagonalAngle { get; private set; }
        public static float GroundYScale { get; private set; }

        private static readonly Vector2[] Vectors = new Vector2[8];

        static Direction8() => Configure(26.57f, 0.5f);

        public static void Configure(float diagonalAngleDeg, float groundYScale)
        {
            DiagonalAngle = diagonalAngleDeg;
            GroundYScale = groundYScale;
            float r = diagonalAngleDeg * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            Vectors[(int)Dir8.E] = new Vector2(1f, 0f);
            Vectors[(int)Dir8.NE] = new Vector2(c, s);
            Vectors[(int)Dir8.N] = new Vector2(0f, 1f);
            Vectors[(int)Dir8.NW] = new Vector2(-c, s);
            Vectors[(int)Dir8.W] = new Vector2(-1f, 0f);
            Vectors[(int)Dir8.SW] = new Vector2(-c, -s);
            Vectors[(int)Dir8.S] = new Vector2(0f, -1f);
            Vectors[(int)Dir8.SE] = new Vector2(c, -s);
        }

        /// <summary>8방향의 화면 단위 벡터 (대각선은 26.57°).</summary>
        public static Vector2 ToVector(Dir8 dir) => Vectors[(int)dir];

        /// <summary>키 입력(WASD, 대각선이 화면 45°)을 8방향으로. 입력이 거의 0이면 fallback.</summary>
        public static Dir8 FromInput(Vector2 input, Dir8 fallback) =>
            input.sqrMagnitude < DeadZoneSqr ? fallback : FromAngle(input);

        /// <summary>월드(화면) 벡터를 가장 가까운 8방향으로 (몬스터 추적용). 바닥 좌표에서 45° 단위로 자른다.</summary>
        public static Dir8 FromWorld(Vector2 v, Dir8 fallback) =>
            v.sqrMagnitude < DeadZoneSqr ? fallback : FromAngle(ToGround(v));

        /// <summary>키 입력을 8방향 이동 벡터로. 입력이 없으면 Vector2.zero.</summary>
        public static Vector2 SnapInput(Vector2 input) =>
            input.sqrMagnitude < DeadZoneSqr ? Vector2.zero : ToVector(FromAngle(input));

        /// <summary>월드 벡터를 8방향 이동 벡터로 (몬스터 이동). 0이면 Vector2.zero.</summary>
        public static Vector2 SnapWorld(Vector2 v) =>
            v.sqrMagnitude < DeadZoneSqr ? Vector2.zero : ToVector(FromAngle(ToGround(v)));

        /// <summary>
        /// 대각선 4방향 Facing. x 부호로 좌우, y 부호로 위아래. 한 축이 0이면 그 축은 previous를 유지한다.
        /// </summary>
        public static Dir8 ToFacing(Vector2 v, Dir8 previous)
        {
            bool right = v.x > 0.01f || (Mathf.Abs(v.x) <= 0.01f && IsRight(previous));
            bool up = v.y > 0.01f || (Mathf.Abs(v.y) <= 0.01f && IsUp(previous));
            return DiagonalFacing(right, up);
        }

        /// <summary>조준 벡터에 가장 가까운 스프라이트 방향. 축에서 거리가 같으면 기존 Facing 쪽을 쓴다.</summary>
        public static Dir8 ClosestDiagonal(Vector2 groundDirection, Dir8 fallback)
        {
            bool right = groundDirection.x == 0f ? IsRight(fallback) : groundDirection.x > 0f;
            bool up = groundDirection.y == 0f ? IsUp(fallback) : groundDirection.y > 0f;
            return DiagonalFacing(right, up);
        }

        private static Dir8 DiagonalFacing(bool right, bool up)
        {
            if (up) return right ? Dir8.NE : Dir8.NW;
            return right ? Dir8.SE : Dir8.SW;
        }

        /// <summary>그려진 방향(SE 또는 NE)과 좌우 반전 여부.</summary>
        public static Dir8 ToSpriteDir(Dir8 facing, out bool flipX)
        {
            flipX = !IsRight(facing);
            return IsUp(facing) ? Dir8.NE : Dir8.SE;
        }

        /// <summary>화면 좌표 → 바닥 좌표 (y ÷ groundYScale).</summary>
        public static Vector2 ToGround(Vector2 screen) => new Vector2(screen.x, screen.y / GroundYScale);

        /// <summary>바닥 좌표 → 화면 좌표 (y × groundYScale).</summary>
        public static Vector2 ToScreen(Vector2 ground) => new Vector2(ground.x, ground.y * GroundYScale);

        /// <summary>바닥 좌표에서의 방향 단위 벡터 (대각선은 정확히 45°). 판정용.</summary>
        public static Vector2 ToGroundVector(Dir8 dir)
        {
            float a = (int)dir * 45f * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        private static Dir8 FromAngle(Vector2 v)
        {
            float angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; // -180 ~ 180, E = 0
            int index = Mathf.RoundToInt(angle / 45f);
            return (Dir8)((index % 8 + 8) % 8);
        }

        // 정확히 위/아래(N, S)는 오른쪽으로, 정확히 좌/우(E, W)는 아래로 본다.
        private static bool IsRight(Dir8 d) => d == Dir8.E || d == Dir8.NE || d == Dir8.SE || d == Dir8.N || d == Dir8.S;
        private static bool IsUp(Dir8 d) => d == Dir8.N || d == Dir8.NE || d == Dir8.NW;
    }
}
