using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightmareTeddy.Effects
{
    /// <summary>근거리·레일·오버킬 처치 때 화면 가장자리에 핏방울이 묻었다가 흘러내리며 사라진다.</summary>
    public sealed class ScreenBloodSplatter : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float lifetime = 1.7f;
        [SerializeField, Min(0.05f)] private float fade = 0.6f;
        [SerializeField, Min(0f)] private float dripDistance = 90f;   // 기준 해상도 픽셀
        [SerializeField] private Vector2 splatSize = new Vector2(90f, 230f);
        [SerializeField] private Color color = new Color32(150, 8, 14, 225);

        private struct Splat
        {
            public RectTransform Rect, Drip;
            public Image Image, DripImage;
            public float Age, Life, Drop;
            public Vector2 Start;
        }

        private static ScreenBloodSplatter instance;
        private readonly List<Splat> active = new List<Splat>();
        private readonly Stack<Splat> pool = new Stack<Splat>();
        private RectTransform root;

        /// <summary>fromDirection: 화면 기준 피가 튀어 온 쪽(플레이어→적). count: 붙일 핏방울 수.</summary>
        public static void Play(Sprite sprite, Vector2 fromDirection, int count)
        {
            if (instance == null) instance = new GameObject("Screen blood").AddComponent<ScreenBloodSplatter>();
            instance.Spawn(sprite, fromDirection, count);
        }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15; // HUD(20) 아래: 체력바·탄창은 가리지 않는다.
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)transform;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Spawn(Sprite sprite, Vector2 fromDirection, int count)
        {
            Vector2 half = root.rect.size * 0.5f;
            Vector2 side = fromDirection.sqrMagnitude > 0.0001f ? fromDirection.normalized : Random.insideUnitCircle.normalized;
            for (int i = 0; i < count; i++)
            {
                var splat = pool.Count > 0 ? pool.Pop() : Create();
                splat.Image.sprite = sprite;
                // 튄 쪽 화면 가장자리에 붙인다 (가운데 시야는 비운다).
                Vector2 edge = (side + Random.insideUnitCircle * 0.75f).normalized;
                Vector2 point = new Vector2(edge.x * half.x * Random.Range(0.62f, 0.95f), edge.y * half.y * Random.Range(0.55f, 0.92f));
                float size = Random.Range(splatSize.x, splatSize.y);
                splat.Rect.sizeDelta = new Vector2(size, size * Random.Range(0.6f, 0.85f));
                splat.Rect.localEulerAngles = new Vector3(0f, 0f, Random.Range(-40f, 40f));
                splat.Rect.anchoredPosition = splat.Start = point;
                splat.Drip.sizeDelta = new Vector2(Random.Range(7f, 15f), 0f);
                splat.Age = -i * 0.025f;
                splat.Life = lifetime * Random.Range(0.85f, 1.15f);
                splat.Drop = dripDistance * Random.Range(0.4f, 1.2f);
                splat.Rect.gameObject.SetActive(true);
                active.Add(splat);
            }
            Tick(0f);
        }

        private Splat Create()
        {
            var image = new GameObject("Splat").AddComponent<Image>();
            image.raycastTarget = false;
            image.rectTransform.SetParent(root, false);
            var drip = new GameObject("Drip").AddComponent<Image>();
            drip.raycastTarget = false;
            drip.rectTransform.SetParent(image.rectTransform, false);
            drip.rectTransform.anchorMin = drip.rectTransform.anchorMax = new Vector2(0.5f, 0.45f);
            drip.rectTransform.pivot = new Vector2(0.5f, 1f);
            return new Splat { Rect = image.rectTransform, Image = image, Drip = drip.rectTransform, DripImage = drip };
        }

        private void Update() => Tick(Time.unscaledDeltaTime); // 마지막 처치 슬로모션 중에도 흐른다.

        private void Tick(float dt)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var splat = active[i];
                splat.Age += dt;
                if (splat.Age >= splat.Life)
                {
                    splat.Rect.gameObject.SetActive(false);
                    pool.Push(splat);
                    active.RemoveAt(i);
                    continue;
                }
                float t = Mathf.Clamp01(splat.Age / splat.Life);
                float pop = Mathf.Clamp01(splat.Age / 0.07f);
                splat.Rect.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, pop);
                // 천천히 흘러내리고, 흘러내린 길이만큼 아래로 줄기가 늘어난다.
                float slide = splat.Drop * t * t;
                splat.Rect.anchoredPosition = splat.Start + Vector2.down * slide * 0.35f;
                splat.Drip.sizeDelta = new Vector2(splat.Drip.sizeDelta.x, slide);
                splat.Drip.localRotation = Quaternion.Inverse(splat.Rect.localRotation); // 줄기는 항상 화면 아래로
                var c = color;
                c.a *= splat.Age < 0f ? 0f : Mathf.Clamp01((splat.Life - splat.Age) / fade);
                splat.Image.color = splat.DripImage.color = c;
                active[i] = splat;
            }
        }
    }
}
