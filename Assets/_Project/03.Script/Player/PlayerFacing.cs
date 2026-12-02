using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>대각선 4방향 Facing (문서 13). 한 축 입력은 직전 축 유지. 차징·윙 중에는 잠근다.</summary>
    public class PlayerFacing : MonoBehaviour
    {
        [SerializeField] private Dir8 current = Dir8.SE;

        public Dir8 Current => current;
        public bool Locked { get; set; }

        public void UpdateFrom(Vector2 input)
        {
            if (Locked || input.sqrMagnitude < 0.0001f) return;
            current = Direction8.ToFacing(input, current);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 p = transform.position;
            Gizmos.DrawLine(p, p + (Vector3)Direction8.ToVector(current));
        }
    }
}
