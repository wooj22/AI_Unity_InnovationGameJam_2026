using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Player
{
    /// <summary>이동 방향을 기억한다. 기존 스프라이트는 한 축 입력 시 직전 대각선의 다른 축을 유지한다.</summary>
    public class PlayerFacing : MonoBehaviour
    {
        [SerializeField] private Dir8 current = Dir8.SE;

        public Dir8 Current => current;
        public bool EightDirectional { get; set; }

        public void UpdateFrom(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return;
            current = EightDirectional ? Direction8.FromInput(input, current) : Direction8.ToFacing(input, current);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 p = transform.position;
            Gizmos.DrawLine(p, p + (Vector3)Direction8.ToVector(current));
        }
    }
}
