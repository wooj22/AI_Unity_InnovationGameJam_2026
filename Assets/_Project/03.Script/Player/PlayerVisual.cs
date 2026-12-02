using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>
    /// 스프라이트 표시. 지금은 Facing에 따른 좌우 반전만 한다 (SW·NW = 반전).
    /// 애니메이션 재생(DirectionalSpriteAnimator)은 아트가 오면 붙인다.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        [SerializeField] private PlayerFacing facing;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private PlayerHealth health;
        [Tooltip("피격 무적 깜빡임 주기(초)")]
        [SerializeField] private float blinkInterval = 0.08f;

        private void LateUpdate()
        {
            Direction8.ToSpriteDir(facing.Current, out bool flipX);
            spriteRenderer.flipX = flipX;
            // 피격 무적 동안 깜빡임 (문서 03 §1). 대시 무적은 깜빡이지 않는다.
            spriteRenderer.enabled = health == null || !health.IsBlinking
                || Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0;
        }
    }
}
