using NightmareTeddy.Combat;
using NightmareTeddy.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerArsenal))]
    public sealed class AimGuide : MonoBehaviour
    {
        private const int ReticleSize = 24;
        private const float ReticleRadius = 8.5f;
        private const int DotSpacing = 8;
        private const int DotHeight = 4;
        private const float OriginClearance = 8f;
        private const float ReticleClearance = 13f;

        [SerializeField, Range(0f, 1f)] private float lineOpacity = 0.24f;

        private PlayerInputReader input;
        private PlayerArsenal gun;
        private PlayerController player;
        private Canvas canvas;
        private RawImage reticle;
        private RawImage dottedLine;
        private Texture2D reticleTexture;
        private Texture2D dotTexture;
        private bool showing;
        private bool previousCursorVisibility;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            gun = GetComponent<PlayerArsenal>();
            player = GetComponent<PlayerController>();

            var root = new GameObject("Aim Guide", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            canvas.enabled = false;

            dotTexture = BuildTexture(DotSpacing, DotHeight, false);
            reticleTexture = BuildTexture(ReticleSize, ReticleSize, true);
            dottedLine = AddImage("Aim Dots", dotTexture);
            dottedLine.color = new Color(1f, 1f, 1f, lineOpacity);
            reticle = AddImage("Aim Reticle", reticleTexture);
            reticle.rectTransform.sizeDelta = Vector2.one * ReticleSize;
        }

        private void LateUpdate()
        {
            var camera = Camera.main;
            if ((player != null && player.Rail.Engaged) || !Application.isFocused || !input.isActiveAndEnabled || camera == null ||
                !input.TryGetAimPosition(out var cursorPosition) || !camera.pixelRect.Contains(cursorPosition))
            {
                SetShowing(false);
                return;
            }

            var origin = gun.AimOrigin;
            Vector3 screenOrigin = camera.WorldToScreenPoint(new Vector3(origin.x, origin.y, transform.position.z));
            reticle.rectTransform.anchoredPosition = cursorPosition;
            reticle.color = AmmoWarning(gun.Magazine);
            PositionDots(screenOrigin, cursorPosition);
            SetShowing(true);
        }

        internal static Color AmmoWarning(WeaponMagazine magazine)
        {
            if (magazine.Rounds == 0) return new Color32(255, 103, 110, 255);
            int cautionRounds = Mathf.Max(1, Mathf.CeilToInt(magazine.Capacity * 0.15f));
            return magazine.Rounds <= cautionRounds ? new Color32(255, 183, 111, 255) : Color.white;
        }

        private void PositionDots(Vector2 origin, Vector2 cursorPosition)
        {
            Vector2 offset = cursorPosition - origin;
            float distance = offset.magnitude;
            float availableLength = distance - OriginClearance - ReticleClearance;
            int tiles = Mathf.FloorToInt(availableLength / DotSpacing);
            dottedLine.enabled = tiles > 0;
            if (tiles <= 0) return;

            Vector2 direction = offset / distance;
            var rect = dottedLine.rectTransform;
            rect.anchoredPosition = origin + direction * (OriginClearance + availableLength * 0.5f);
            rect.sizeDelta = new Vector2(tiles * DotSpacing, DotHeight);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            dottedLine.uvRect = new Rect(0f, 0f, tiles, 1f);
        }

        private void SetShowing(bool visible)
        {
            if (showing == visible) return;
            showing = visible;
            if (visible) previousCursorVisibility = Cursor.visible;
            Cursor.visible = !visible && previousCursorVisibility;
            if (canvas != null) canvas.enabled = visible;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SetShowing(false);
        }

        private void OnDisable() => SetShowing(false);

        private void OnDestroy()
        {
            Destroy(reticleTexture);
            Destroy(dotTexture);
            if (canvas != null) Destroy(canvas.gameObject);
        }

        private RawImage AddImage(string objectName, Texture2D texture)
        {
            var rect = (RectTransform)new GameObject(objectName, typeof(RectTransform)).transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private static Texture2D BuildTexture(int width, int height, bool isReticle)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = isReticle ? TextureWrapMode.Clamp : TextureWrapMode.Repeat
            };
            var pixels = new Color[width * height];
            var center = new Vector2(width, height) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float radius = (new Vector2(x + 0.5f, y + 0.5f) - center).magnitude;
                    float distance = isReticle ? Mathf.Min(Mathf.Abs(radius - ReticleRadius), radius) : radius;
                    float white = Mathf.Clamp01((isReticle ? 1.35f : 1.75f) - distance);
                    float alpha = isReticle
                        ? Mathf.Max(white, Mathf.Clamp01(2.25f - distance) * 0.72f)
                        : white;
                    float tint = alpha > 0f ? white / alpha : 1f;
                    pixels[y * width + x] = new Color(tint, tint, tint, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
