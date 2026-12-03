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
        }

        private static float Influence(Vector2 point, Vector2 center, Vector2 radius)
        {
            float distance = ((point - center) / radius).sqrMagnitude;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distance));
        }
    }
}
