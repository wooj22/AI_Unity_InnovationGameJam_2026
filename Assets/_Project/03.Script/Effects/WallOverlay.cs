using UnityEngine;

namespace NightmareTeddy.Effects
{
    /// <summary>
    /// 방 배경 그림에서 뒷벽(바닥 마름모 위쪽)만 잘라 낸 사본. 원본 그림은 그대로 둔다.
    /// 평소에는 배경 바로 위(Floor)에서 대문 문짝 중 벽 뒤로 넘어간 부분을 가리고,
    /// 플레이어가 벽 선 너머로 나가면 캐릭터 위로 올라가 반투명해져, 벽에 가린 플레이어가 비쳐 보인다.
    /// 대문 자리(문틀 포함)는 잘라 내 문이 보이게 한다.
    /// </summary>
    public sealed class WallOverlay : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float occludingAlpha = 0.45f;
        [SerializeField] private string occludingLayer = "Actors";
        [SerializeField] private int occludingOrder = 1000;

        private SpriteRenderer spriteRenderer;
        private int baseLayer, baseOrder;
        private bool occluding;
        private float stageAlpha = 1f;

        /// <summary>background 그림에서 walls(월드 꺾은선) 위쪽 픽셀만 남기고, gate 사각형은 비운 사본을 만든다.</summary>
        public static WallOverlay Create(SpriteRenderer background, Vector2[] worldWalls, CastleGate gate, int sortingOrder)
        {
            Sprite source = background.sprite;
            Rect rect = source.textureRect;
            int w = Mathf.RoundToInt(rect.width), h = Mathf.RoundToInt(rect.height);

            // 그림이 Read/Write 꺼져 있어 GPU로 복사해 읽는다
            var rt = RenderTexture.GetTemporary(source.texture.width, source.texture.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Graphics.Blit(source.texture, rt);
            RenderTexture.active = rt;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.ReadPixels(new Rect(rect.x, rect.y, w, h), 0, 0, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            Transform t = background.transform;
            float ppu = source.pixelsPerUnit;
            Vector2 origin = t.TransformPoint(new Vector3((0.5f - source.pivot.x) / ppu, (0.5f - source.pivot.y) / ppu));
            Vector2 stepX = t.TransformVector(new Vector3(1f / ppu, 0f));
            Vector2 stepY = t.TransformVector(new Vector3(0f, 1f / ppu));

            Color32[] pixels = texture.GetPixels32();
            for (int x = 0; x < w; x++)
            {
                float worldX = (origin + stepX * x).x;
                bool hasTop = TopOfWalls(worldWalls, worldX, out float top);
                for (int y = 0; y < h; y++)
                {
                    Vector2 world = origin + stepX * x + stepY * y;
                    bool keep = hasTop && world.y > top && (gate == null || !InsideGate(gate, world));
                    if (!keep) pixels[y * w + x].a = 0;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var go = new GameObject("Wall Overlay");
            go.transform.SetParent(t, false);
            var overlay = go.AddComponent<WallOverlay>();
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite.Create(texture, new Rect(0, 0, w, h), source.pivot / new Vector2(w, h), ppu);
            renderer.sharedMaterial = background.sharedMaterial;
            renderer.sortingLayerID = background.sortingLayerID;
            renderer.sortingOrder = sortingOrder;
            renderer.flipX = background.flipX;
            renderer.flipY = background.flipY;
            overlay.spriteRenderer = renderer;
            overlay.baseLayer = renderer.sortingLayerID;
            overlay.baseOrder = sortingOrder;
            return overlay;
        }

        /// <summary>Stage 교체 페이드용 (0~1).</summary>
        public void SetStageAlpha(float value)
        {
            stageAlpha = value;
            Apply();
        }

        /// <summary>true면 캐릭터 위로 올라가 반투명해진다.</summary>
        public void SetOccluding(bool value)
        {
            if (occluding == value) return;
            occluding = value;
            spriteRenderer.sortingLayerID = value ? SortingLayer.NameToID(occludingLayer) : baseLayer;
            spriteRenderer.sortingOrder = value ? occludingOrder : baseOrder;
            Apply();
        }

        private void Apply()
        {
            var color = spriteRenderer.color;
            color.a = stageAlpha * (occluding ? occludingAlpha : 1f);
            spriteRenderer.color = color;
        }

        /// <summary>세로선 x에서 벽 꺾은선의 가장 높은 y.</summary>
        private static bool TopOfWalls(Vector2[] walls, float x, out float top)
        {
            top = float.MinValue;
            bool found = false;
            for (int i = 0; i < walls.Length - 1; i++)
            {
                Vector2 a = walls[i], b = walls[i + 1];
                if (x < Mathf.Min(a.x, b.x) || x > Mathf.Max(a.x, b.x) || Mathf.Approximately(a.x, b.x)) continue;
                float y = Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x));
                if (y > top) top = y;
                found = true;
            }
            return found;
        }

        /// <summary>대문(문틀 포함) 평행사변형 안인지. 벽을 따라 t, 위로 h.</summary>
        private static bool InsideGate(CastleGate gate, Vector2 world)
        {
            Vector2 r = world - gate.Center;
            Vector2 along = gate.Along;
            if (Mathf.Abs(along.x) < 0.0001f) return false;
            float t = r.x / along.x;
            float h = r.y - t * along.y;
            return Mathf.Abs(t) <= gate.HalfWidth + 0.05f && h >= -1f && h <= gate.Height + gate.FrameThickness * 1.3f + 0.05f;
        }

        private void OnDestroy()
        {
            if (spriteRenderer != null && spriteRenderer.sprite != null)
            {
                Destroy(spriteRenderer.sprite.texture);
                Destroy(spriteRenderer.sprite);
            }
        }
    }
}
