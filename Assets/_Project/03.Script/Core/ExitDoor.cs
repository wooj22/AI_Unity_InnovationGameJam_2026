using System;
using System.Collections;
using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 출구 문 (문서 08 §6-2, §6-6). 닫힘: 막는 충돌체(Wall 레이어) 켜짐, 통과 트리거 꺼짐.
    /// Open(): 0.5초 열림 → 막는 충돌체 끔, 트리거 켬, 화살표 깜빡임. 트리거에 Player 레이어가 닿으면 Passed.
    /// </summary>
    public class ExitDoor : MonoBehaviour
    {
        [SerializeField] private Collider2D blocker;
        [SerializeField] private Collider2D passTrigger;
        [SerializeField] private SpriteRenderer doorSprite;
        [SerializeField] private SpriteRenderer arrow;
        [SerializeField] private Sprite arrowAlternate;
        [SerializeField] private float openTime = 0.5f;
        [SerializeField] private float arrowBlinkInterval = 0.25f;
        [SerializeField] private float arrowVerticalOffset = 0.8f;
        [SerializeField] private Color openColor = new Color(0.15f, 0.1f, 0.1f, 1f);

        public bool IsOpen { get; private set; }
        public event Action Passed;

        private bool passed;
        private Sprite arrowFirst;

        private void Awake()
        {
            if (arrow != null)
            {
                arrowFirst = arrow.sprite;
                if (doorSprite != null)
                {
                    Bounds bounds = doorSprite.bounds;
                    Vector3 position = arrow.transform.position;
                    arrow.transform.position = new Vector3(bounds.center.x, bounds.max.y + arrowVerticalOffset, position.z);
                }
            }
            SetClosed();
        }

        public void SetClosed()
        {
            IsOpen = false;
            passed = false;
            if (blocker != null) blocker.enabled = true;
            if (passTrigger != null) passTrigger.enabled = false;
            if (arrow != null) arrow.enabled = false;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            // TODO D-11: sfx_door_open
            StartCoroutine(OpenRoutine());
        }

        internal IEnumerator OpenForDeath()
        {
            if (!IsOpen)
            {
                Open();
                yield return new WaitForSecondsRealtime(openTime);
            }
            while (blocker != null && blocker.enabled) yield return null;
        }

        private IEnumerator OpenRoutine()
        {
            Color from = doorSprite != null ? doorSprite.color : Color.white;
            for (float t = 0f; t < openTime; t += Time.unscaledDeltaTime)
            {
                if (doorSprite != null) doorSprite.color = Color.Lerp(from, openColor, t / openTime);
                yield return null;
            }
            if (doorSprite != null) doorSprite.color = openColor;
            if (blocker != null) blocker.enabled = false;
            if (passTrigger != null) passTrigger.enabled = true;

            bool firstFrame = true;
            while (arrow != null && IsOpen)
            {
                if (arrowAlternate == null)
                    arrow.enabled = firstFrame;
                else
                {
                    arrow.enabled = true;
                    arrow.sprite = firstFrame ? arrowFirst : arrowAlternate;
                }
                firstFrame = !firstFrame;
                yield return new WaitForSecondsRealtime(arrowBlinkInterval);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsOpen || passed) return;
            if (other.gameObject.layer != LayerMask.NameToLayer("Player")) return;
            passed = true;
            Passed?.Invoke();
        }
    }
}
