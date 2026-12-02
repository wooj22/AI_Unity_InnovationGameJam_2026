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

            for (int y = 0; y <= Rows; y++)
            {
                for (int x = 0; x <= Columns; x++)
                {
                    var uv = new Vector2((float)x / Columns, (float)y / Rows);
                    // Pin the castle and screen edges while the muzzle, shoulders and paws move.
                    float head = Influence(uv, new Vector2(0.49f, 0.73f), new Vector2(0.26f, 0.34f));
                    float body = Influence(uv, new Vector2(0.46f, 0.26f), new Vector2(0.45f, 0.32f));
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(
                        Mathf.Min(uv.y, 1f - uv.y) * 8f));
                    float dx = (head * sway * 0.013f + body * (uv.x - 0.46f) * breath * 0.018f) * edge;
                    float dy = (head * breath * 0.011f + body * sway * 0.018f) * edge;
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
        }

        private static float Influence(Vector2 point, Vector2 center, Vector2 radius)
        {
            float distance = ((point - center) / radius).sqrMagnitude;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distance));
        }
    }
}
