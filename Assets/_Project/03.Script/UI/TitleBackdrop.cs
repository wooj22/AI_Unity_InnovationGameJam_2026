using UnityEngine;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    internal sealed class TitleBackdrop : Image
    {
        private const int Columns = 40;
        private const int Rows = 24;
        private const int FramesPerSecond = 12;
        private const int FramesPerLoop = 48;
        private int frame;

        public void ShowFrame(float time)
        {
            int nextFrame = Mathf.FloorToInt(time * FramesPerSecond) % FramesPerLoop;
            if (frame == nextFrame) return;
            frame = nextFrame;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if (sprite == null)
            {
                base.OnPopulateMesh(mesh);
                return;
            }

            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float phase = frame * (2f * Mathf.PI / FramesPerLoop);
            float breath = Mathf.Sin(phase);
            float sway = Mathf.Sin(phase + 0.8f);
            var headCenter = new Vector2(0.50f, 0.46f);
            var torsoCenter = new Vector2(0.50f, 0.28f);
            var headRadius = new Vector2(0.105f, 0.16f);
            var torsoRadius = new Vector2(0.070f, 0.125f);

            for (int y = 0; y <= Rows; y++)
            {
                for (int x = 0; x <= Columns; x++)
                {
                    var uv = new Vector2((float)x / Columns, (float)y / Rows);
                    // Keep the castle and feet fixed while the head and torso move.
                    float head = Influence(uv, headCenter, headRadius);
                    float torso = Influence(uv, torsoCenter, torsoRadius);
                    float dx = head * sway * 0.0035f;
                    float dy = (head * 0.0045f + torso * 0.004f) * breath;
                    var position = new Vector3(rect.xMin + (uv.x + dx) * rect.width,
                        rect.yMin + (uv.y + dy) * rect.height);
                    mesh.AddVert(position, color, uv);

                    if (x == 0 || y == 0) continue;
                    int topRight = y * (Columns + 1) + x;
                    int bottomRight = topRight - Columns - 1;
                    mesh.AddTriangle(bottomRight - 1, topRight - 1, topRight);
                    mesh.AddTriangle(bottomRight - 1, topRight, bottomRight);
                }
            }

            Vector2 texSize = new(sprite.texture.width, sprite.texture.height);
            for (int f = 0; f < Flags.Length; f++)
                AddFlagPatch(mesh, rect, texSize, Flags[f], phase * 4f + f * 1.9f);
        }

        // 배경 그림 속 깃발 (그림 픽셀, 왼쪽 위 0,0, 왼쪽 변 = 깃대). 이 영역만 잘게 나눠 물결친다.
        private static readonly Rect[] Flags =
        {
            new(301, 160, 44, 30), new(1442, 122, 48, 30), new(1600, 65, 60, 37), new(1362, 206, 20, 20),
        };
        private const int FlagColumns = 12;
        private const int FlagRows = 8;
        private const float FlagWave = 4f;

        /// <summary>깃발 위에 같은 그림을 덧그린 잘게 나눈 조각. 가장자리는 움직이지 않아 이음매가 없고, 깃대에서 멀수록 크게 흔들린다.</summary>
        private void AddFlagPatch(VertexHelper mesh, Rect rect, Vector2 texSize, Rect flag, float flutter)
        {
            int start = mesh.currentVertCount;
            for (int y = 0; y <= FlagRows; y++)
            {
                for (int x = 0; x <= FlagColumns; x++)
                {
                    float px = (float)x / FlagColumns, py = (float)y / FlagRows;
                    var uv = new Vector2((flag.x + px * flag.width) / texSize.x,
                        1f - (flag.y + (1f - py) * flag.height) / texSize.y);
                    float weight = Mathf.Sin(Mathf.PI * px) * px * 1.5f * Mathf.Sin(Mathf.PI * py);
                    float wave = Mathf.Sin(flutter - px * 6f);
                    var offset = new Vector2(-Mathf.Abs(wave) * 0.4f, wave) * (FlagWave * weight);
                    mesh.AddVert(new Vector3(rect.xMin + (uv.x + offset.x / texSize.x) * rect.width,
                        rect.yMin + (uv.y + offset.y / texSize.y) * rect.height), color, uv);

                    if (x == 0 || y == 0) continue;
                    int topRight = start + y * (FlagColumns + 1) + x;
                    int bottomRight = topRight - FlagColumns - 1;
                    mesh.AddTriangle(bottomRight - 1, topRight - 1, topRight);
                    mesh.AddTriangle(bottomRight - 1, topRight, bottomRight);
                }
            }
        }

        private static float Influence(Vector2 point, Vector2 center, Vector2 radius)
        {
            float distance = ((point - center) / radius).sqrMagnitude;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distance));
        }
    }
}
