using System.Collections;
using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Effects
{
    /// <summary>
    /// 북동쪽 벽의 대문. 정면에서 그린 대문 텍스처를 문틀과 두 문짝에 나눠 입힌다.
    /// Open()은 두 문짝이 경첩을 축으로 다음 방 쪽으로 90° 돌아 열리는 아이소메트릭 연출이다(바닥 좌표에서 회전 후 화면으로 변환).
    /// </summary>
    public sealed class CastleGate : MonoBehaviour
    {
        private const float PixelsPerUnit = 32f;
        // 192×160 대문 그림에서 기둥은 양옆 16px, 상인방은 위쪽 12px을 사용한다.
        private const float JambUvWidth = 16f / 192f;
        private const float LeafUvHeight = 148f / 160f;
        private static readonly Rect FullTexture = new Rect(0f, 0f, 1f, 1f);

        private Vector2 center;
        private Vector2 along;   // 벽을 따라가는 단위 벡터 (화면)
        private Vector2 outward; // 방 바깥(다음 방) 바닥 방향 단위 벡터 (화면)
        private float halfWidth; // 문틀 포함 절반 폭 (벽을 따라)
        private float openingHalfWidth;
        private float height;
        private float frameThickness;

        private Mesh[] leaves;
        private Mesh frame, opening;
        private readonly Texture2D[] generatedTextures = new Texture2D[4];
        private int textureCount;
        private bool hasArtwork;
        private float alpha = 1f;
        private float openAmount;

        public float OpeningHalfWidth => openingHalfWidth;
        public float HalfWidth => halfWidth;
        public float Height => height;
        public float FrameThickness => frameThickness;
        public Vector2 Center => center;
        public Vector2 Along => along;
        public bool IsOpen => openAmount >= 1f;

        /// <summary>문 바닥 가운데(벽 선 위), 벽 방향, 바깥 방향, 크기로 문을 만들고 각 메시의 재질을 지정한다.</summary>
        public void Build(Vector2 bottomCenter, Vector2 wallDirection, Vector2 outwardDirection, float gateHalfWidth,
            float gateHeight, float frameWidth, Material material, int sortingLayerId, int sortingOrder, Texture2D artwork = null)
        {
            center = bottomCenter;
            along = wallDirection.normalized;
            outward = outwardDirection.normalized;
            halfWidth = gateHalfWidth;
            frameThickness = frameWidth;
            openingHalfWidth = Mathf.Max(0.3f, gateHalfWidth - frameWidth);
            height = gateHeight;
            hasArtwork = artwork != null;

            opening = NewPart("Gate opening", MakeTexture(8, 8, (_, _, _, _) => new Color32(12, 7, 16, 255)),
                material, sortingLayerId, sortingOrder);
            leaves = new[]
            {
                NewPart("Gate leaf A", hasArtwork ? artwork : LeafTexture(false), material, sortingLayerId, sortingOrder + 1),
                NewPart("Gate leaf B", hasArtwork ? artwork : LeafTexture(true), material, sortingLayerId, sortingOrder + 1),
            };
            frame = NewPart("Gate frame", hasArtwork ? artwork : FrameTexture(), material, sortingLayerId, sortingOrder + 2);
            Rebuild();
        }

        public IEnumerator Open(float duration)
        {
            GameAudio.Play(Sfx.GateOpen);
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float p = t / duration;
                openAmount = 1f - (1f - p) * (1f - p) * (1f - p); // 끝에서 느려진다
                Rebuild();
                yield return null;
            }
            openAmount = 1f;
            Rebuild();
        }

        public void SetAlpha(float value)
        {
            alpha = value;
            Rebuild();
        }

        /// <summary>문 위쪽 가운데 (화살표 위치용, 월드).</summary>
        public Vector2 TopCenter => center + Vector2.up * height;

        private void Rebuild()
        {
            if (frame == null) return;
            Vector2 up = Vector2.up;
            Vector2 a = center - along * openingHalfWidth; // 문짝 A 경첩
            Vector2 b = center + along * openingHalfWidth; // 문짝 B 경첩

            SetQuad(opening, a, along * (openingHalfWidth * 2f), up * height, FullTexture);

            float angle = openAmount * 90f * Mathf.Deg2Rad;
            float leafUvWidth = 0.5f - JambUvWidth;
            Rect leftLeaf = hasArtwork ? new Rect(JambUvWidth, 0f, leafUvWidth, LeafUvHeight) : FullTexture;
            Rect rightLeaf = hasArtwork ? new Rect(0.5f, 0f, leafUvWidth, LeafUvHeight) : FullTexture;
            SetQuad(leaves[0], a, LeafVector(along, angle), up * height, leftLeaf);
            SetQuad(leaves[1], b, LeafVector(-along, angle), up * height, rightLeaf, true);

            // 문틀: 왼 기둥, 오른 기둥, 상인방을 한 메시로
            var vertices = new Vector3[12];
            var uvs = new Vector2[12];
            var tris = new int[18];
            float lintel = frameThickness * 1.3f;
            Rect leftJamb = hasArtwork ? new Rect(0f, 0f, JambUvWidth, 1f) : FullTexture;
            Rect rightJamb = hasArtwork ? new Rect(1f - JambUvWidth, 0f, JambUvWidth, 1f) : FullTexture;
            Rect lintelUv = hasArtwork ? new Rect(JambUvWidth, LeafUvHeight, 1f - 2f * JambUvWidth, 1f - LeafUvHeight) : FullTexture;
            AddQuad(vertices, uvs, tris, 0, center - along * halfWidth, along * frameThickness, up * (height + lintel), leftJamb);
            AddQuad(vertices, uvs, tris, 1, center + along * openingHalfWidth, along * frameThickness, up * (height + lintel), rightJamb);
            AddQuad(vertices, uvs, tris, 2, center - along * openingHalfWidth + up * height, along * (openingHalfWidth * 2f), up * lintel, lintelUv);
            ApplyMesh(frame, vertices, uvs, tris);
        }

        /// <summary>닫힌 문짝 방향(벽을 따라 안쪽)에서 바깥 바닥 방향으로 angle만큼 돌린 문짝 폭 벡터 (화면).</summary>
        private Vector2 LeafVector(Vector2 closedDirection, float angle)
        {
            Vector2 closedGround = Direction8.ToGround(closedDirection).normalized;
            // 바닥에서 벽에 수직인 바깥 방향 (화면 법선을 바닥으로 바꾸면 수직이 아니라서 직접 돌린다)
            Vector2 outGround = new Vector2(-closedGround.y, closedGround.x);
            if (Vector2.Dot(Direction8.ToScreen(outGround), outward) < 0f) outGround = -outGround;
            float length = Direction8.ToGround(closedDirection * openingHalfWidth).magnitude;
            Vector2 ground = (closedGround * Mathf.Cos(angle) + outGround * Mathf.Sin(angle)) * length;
            return Direction8.ToScreen(ground);
        }

        private void SetQuad(Mesh mesh, Vector2 origin, Vector2 width, Vector2 up, Rect uvRect, bool flipU = false)
        {
            var vertices = new Vector3[4];
            var uvs = new Vector2[4];
            var tris = new int[6];
            AddQuad(vertices, uvs, tris, 0, origin, width, up, uvRect, flipU);
            ApplyMesh(mesh, vertices, uvs, tris);
        }

        private void AddQuad(Vector3[] vertices, Vector2[] uvs, int[] tris, int index, Vector2 origin, Vector2 width, Vector2 up,
            Rect uvRect, bool flipU = false)
        {
            int v = index * 4;
            vertices[v] = transform.InverseTransformPoint(origin);
            vertices[v + 1] = transform.InverseTransformPoint(origin + width);
            vertices[v + 2] = transform.InverseTransformPoint(origin + width + up);
            vertices[v + 3] = transform.InverseTransformPoint(origin + up);
            float nearU = flipU ? uvRect.xMax : uvRect.xMin;
            float farU = flipU ? uvRect.xMin : uvRect.xMax;
            uvs[v] = new Vector2(nearU, uvRect.yMin);
            uvs[v + 1] = new Vector2(farU, uvRect.yMin);
            uvs[v + 2] = new Vector2(farU, uvRect.yMax);
            uvs[v + 3] = new Vector2(nearU, uvRect.yMax);
            int t = index * 6;
            tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
            tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
        }

        private void ApplyMesh(Mesh mesh, Vector3[] vertices, Vector2[] uvs, int[] tris)
        {
            var colors = new Color32[vertices.Length];
            var c = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(alpha)));
            for (int i = 0; i < colors.Length; i++) colors[i] = c;
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
        }

        private Mesh NewPart(string partName, Texture2D texture, Material material, int sortingLayerId, int sortingOrder)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = partName };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerID = sortingLayerId;
            renderer.sortingOrder = sortingOrder;
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", texture);
            renderer.SetPropertyBlock(block);
            return mesh;
        }

        // ---------------------------------------------------------------- 그림이 없는 방의 기본 텍스처

        private delegate Color32 PixelFunc(int x, int y, int w, int h);

        private Texture2D MakeTexture(int w, int h, PixelFunc pixel)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            generatedTextures[textureCount++] = texture;
            var data = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    data[y * w + x] = pixel(x, y, w, h);
            texture.SetPixels32(data);
            texture.Apply(false, true);
            return texture;
        }

        private Texture2D LeafTexture(bool mirrored)
        {
            int w = Mathf.Max(16, Mathf.RoundToInt(Direction8.ToGround(along * openingHalfWidth).magnitude * PixelsPerUnit));
            int h = Mathf.Max(32, Mathf.RoundToInt(height * PixelsPerUnit));
            var woodA = new Color32(94, 54, 33, 255);
            var woodB = new Color32(78, 43, 26, 255);
            var seam = new Color32(40, 22, 13, 255);
            var iron = new Color32(58, 56, 64, 255);
            var ironLight = new Color32(112, 108, 120, 255);
            var rivet = new Color32(214, 170, 84, 255);
            int bandA = h / 5, bandB = h * 3 / 4, band = Mathf.Max(3, h / 28);
            return MakeTexture(w, h, (x, y, tw, th) =>
            {
                int fx = mirrored ? tw - 1 - x : x;
                if (fx < 2 || y < 2 || y >= th - 2) return iron;              // 바깥 쇠테
                if (fx >= tw - 1) return seam;                                // 두 문짝이 만나는 틈
                bool inBand = (y >= bandA && y < bandA + band) || (y >= bandB && y < bandB + band);
                if (inBand)
                {
                    bool top = y == bandA + band - 1 || y == bandB + band - 1;
                    if (fx % 7 == 4 && !top) return rivet;
                    return top ? ironLight : iron;
                }
                int plank = (fx - 2) / 6;
                if ((fx - 2) % 6 == 0) return seam;
                var wood = plank % 2 == 0 ? woodA : woodB;
                if ((y * 7 + plank * 13) % 23 == 0) return seam;              // 나뭇결
                return wood;
            });
        }

        private Texture2D FrameTexture()
        {
            var stoneA = new Color32(112, 100, 114, 255);
            var stoneB = new Color32(92, 82, 96, 255);
            var mortar = new Color32(52, 45, 58, 255);
            var light = new Color32(150, 138, 150, 255);
            return MakeTexture(16, 48, (x, y, w, h) =>
            {
                int row = y / 6;
                int offset = row % 2 == 0 ? 0 : 4;
                if (y % 6 == 0) return mortar;
                if ((x + offset) % 8 == 0) return mortar;
                if (y % 6 == 5) return light;
                return ((x + offset) / 8 + row) % 2 == 0 ? stoneA : stoneB;
            });
        }

        private void OnDestroy()
        {
            Destroy(opening);
            Destroy(frame);
            if (leaves != null)
                foreach (var leaf in leaves) Destroy(leaf);
            for (int i = 0; i < textureCount; i++) Destroy(generatedTextures[i]);
        }
    }
}
