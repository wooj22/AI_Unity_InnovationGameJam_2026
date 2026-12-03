using UnityEngine;

namespace NightmareTeddy.Effects
{
    /// <summary>
    /// 발밑 그림자: 반투명 검은 타원을 피벗(발바닥) 아래에 깐다. 크기는 몸통 콜라이더 폭을 따라간다.
    /// 플레이어·몬스터·보스가 Awake에서 붙인다(<see cref="Ensure"/>). 본체 그림이 잠깐 꺼지는 깜빡임에는 남고,
    /// 계속 꺼져 있으면(보스 사망 등) 같이 숨는다.
    /// </summary>
    public sealed class DropShadow : MonoBehaviour
    {
        [Tooltip("그림자 폭 = 콜라이더 폭 × 이 값 (콜라이더가 없으면 fallbackWidth)")]
        [SerializeField] private float widthScale = 1.5f;
        [SerializeField] private float fallbackWidth = 0.8f;
        [Tooltip("세로/가로 비율 (아이소메트릭 바닥 2:1)")]
        [SerializeField] private float heightRatio = 0.45f;
        [SerializeField, Range(0f, 1f)] private float alpha = 0.4f;
        [Tooltip("피벗 기준 위치 (유닛)")]
        [SerializeField] private Vector2 offset = new Vector2(0f, 0.02f);
        [Tooltip("본체 그림이 이 시간 넘게 꺼져 있으면 그림자도 숨긴다 (피격 깜빡임은 무시)")]
        [SerializeField] private float hideAfterHidden = 0.2f;

        private const int TextureSize = 32;
        private static Sprite ellipse;

        private SpriteRenderer source;
        private Collider2D body;
        private SpriteRenderer shadow;
        private float hiddenFor;
        public bool Hidden { get; set; }
        internal float EntranceStrength { get; set; } = 1f;
        internal float SpawnWarning { get; set; }

        public static DropShadow Ensure(GameObject owner, SpriteRenderer source)
        {
            if (!owner.TryGetComponent(out DropShadow drop)) drop = owner.AddComponent<DropShadow>();
            drop.source = source;
            return drop;
        }

        private void Awake()
        {
            body = GetComponent<Collider2D>();
            shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(transform, false);
            shadow.sprite = Ellipse();
            shadow.color = new Color(0f, 0f, 0f, alpha);
            // 바닥 혈흔(Decal) 위, 캐릭터(Actors) 아래
            shadow.sortingLayerName = "Decal";
            shadow.sortingOrder = 1000;
        }

        private void LateUpdate()
        {
            float bodyWidth = body != null && body.enabled ? body.bounds.size.x : 0f;
            // 몸체 시뮬레이션이 꺼진 등장 중에도 착지점의 그림자는 본래 콜라이더 폭에 맞춘다.
            if (bodyWidth <= 0f && body is CircleCollider2D circle && circle.enabled)
                bodyWidth = circle.radius * 2f * Mathf.Abs(transform.lossyScale.x);
            float width = (bodyWidth > 0f ? bodyWidth * widthScale : fallbackWidth) *
                Mathf.Lerp(Mathf.Lerp(0.45f, 1f, EntranceStrength), 1.65f, SpawnWarning);
            shadow.transform.localPosition = offset;
            shadow.transform.localScale = new Vector3(width, width * heightRatio, 1f);
            shadow.color = new Color(0f, 0f, 0f, Mathf.Lerp(alpha * EntranceStrength, 0.9f, SpawnWarning));

            var sourceVisible = source == null || (source.enabled && source.gameObject.activeInHierarchy);
            hiddenFor = sourceVisible ? 0f : hiddenFor + Time.deltaTime;
            shadow.enabled = !Hidden && (EntranceStrength > 0f || SpawnWarning > 0f) && hiddenFor <= hideAfterHidden;
        }

        /// <summary>가장자리가 부드럽게 빠지는 지름 1유닛 원. 픽셀 아트에 맞춰 Point 필터.</summary>
        private static Sprite Ellipse()
        {
            if (ellipse != null) return ellipse;
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "DropShadow"
            };
            var center = (TextureSize - 1) * 0.5f;
            for (var y = 0; y < TextureSize; y++)
            for (var x = 0; x < TextureSize; x++)
            {
                var d = new Vector2(x - center, y - center).magnitude / (TextureSize * 0.5f);
                // 안쪽은 진하게, 바깥 30%에서 두 단계로 옅어진다 (픽셀 아트 느낌의 계단식)
                var a = d < 0.7f ? 1f : d < 0.85f ? 0.65f : d < 1f ? 0.3f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            texture.Apply();
            ellipse = Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
            return ellipse;
        }
    }
}
