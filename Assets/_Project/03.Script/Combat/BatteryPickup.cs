using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>
    /// 배터리 아이템 (문서 05 §7-2). 프리팹 하나, 충전량에 따라 작은/큰 그림.
    /// 판정은 바닥 거리로 직접 계산한다 (끌어당김 2.0, 줍기 0.6). 충돌체는 Pickup 레이어 트리거로만 둔다.
    /// 방 안에서는 사라지지 않고, 씬이 바뀌면 함께 사라진다.
    /// </summary>
    public class BatteryPickup : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite smallSprite;
        [SerializeField] private Sprite bigSprite;
        [Tooltip("이 값 이상이면 큰 건전지 그림")]
        [SerializeField] private int bigAmount = 30;

        [Header("드랍 (바닥 기준)")]
        [SerializeField] private float scatterRadius = 0.5f;
        [SerializeField] private float dropTime = 0.3f;
        [SerializeField] private float dropHeight = 0.4f;

        [Header("줍기 (바닥 기준)")]
        [SerializeField] private float pullRadius = 2f;
        [SerializeField] private float pullSpeed = 8f;
        [SerializeField] private float pickupRadius = 0.6f;

        public int Amount { get; private set; }
        public bool IsDropping => dropLeft > 0f;

        private PlayerBattery target;
        private Vector2 dropFrom, dropTo;
        private float dropLeft;
        private Vector3 spriteBase;

        private void Awake()
        {
            if (spriteRenderer != null) spriteBase = spriteRenderer.transform.localPosition;
        }

        /// <summary>처치 위치에서 반경 안 무작위 지점으로 튀어 떨어지게 시작한다.</summary>
        public void Drop(int amount, Vector2 from, PlayerBattery battery)
        {
            Amount = amount;
            target = battery;
            if (spriteRenderer != null)
                spriteRenderer.sprite = amount >= bigAmount && bigSprite != null ? bigSprite : smallSprite;

            dropFrom = from;
            dropTo = from + Direction8.ToScreen(Random.insideUnitCircle * scatterRadius);
            dropLeft = dropTime;
            transform.position = from;
        }

        private void Update() => Step(Time.deltaTime);

        /// <summary>테스트에서 직접 부를 수 있게 분리.</summary>
        public void Step(float dt)
        {
            if (dropLeft > 0f)
            {
                dropLeft = Mathf.Max(0f, dropLeft - dt);
                float t = dropTime > 0f ? 1f - dropLeft / dropTime : 1f;
                transform.position = Vector2.Lerp(dropFrom, dropTo, t);
                SetHeight(4f * dropHeight * t * (1f - t)); // 가짜 높이 포물선, 최고 dropHeight
                return; // 떨어지는 동안은 줍기·끌어당김 없음
            }

            if (target == null || !target.isActiveAndEnabled) return;
            if (target.Current >= target.Max) return; // 가득이면 끌어당기지도 줍지도 않음

            Vector2 pos = transform.position;
            Vector2 toPlayer = Direction8.ToGround((Vector2)target.transform.position - pos);
            float dist = toPlayer.magnitude;

            if (dist <= pickupRadius)
            {
                target.Collect(Amount); // 초과분은 버려진다
                // TODO D-11: sfx_battery_pickup, 번개 이펙트 (게이지 반짝임은 HUD가 OnChanged로)
                Destroy(gameObject);
                return;
            }

            if (dist <= pullRadius)
            {
                Vector2 stepGround = toPlayer / dist * Mathf.Min(pullSpeed * dt, dist);
                transform.position = pos + Direction8.ToScreen(stepGround);
            }
        }

        private void SetHeight(float h)
        {
            if (spriteRenderer != null)
                spriteRenderer.transform.localPosition = spriteBase + new Vector3(0f, h, 0f);
        }
    }
}
