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

        private void LateUpdate()
        {
            Direction8.ToSpriteDir(facing.Current, out bool flipX);
            spriteRenderer.flipX = flipX;
        }
    }
}
