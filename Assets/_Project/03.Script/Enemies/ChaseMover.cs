using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Enemies
{
    /// <summary>
    /// 추적형 이동 (병정, 인형. 문서 06 §3, §7-4). repathInterval마다 플레이어 쪽을 8방향으로 스냅해 moveSpeed로 이동.
    /// 첫 갱신 시점은 무작위로 어긋나게 해 떼가 똑같이 꺾이지 않게 한다. 바닥 거리 stopDistance 미만이면 멈춤.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public class ChaseMover : MonoBehaviour
    {
        [SerializeField] private float repathInterval = 0.25f;
        [SerializeField] private float stopDistance = 0.1f;

        private Enemy enemy;
        private float repathLeft;
        private Vector2 direction;

        private void Awake() => enemy = GetComponent<Enemy>();

        private void OnEnable()
        {
            repathLeft = Random.Range(0f, repathInterval);
            direction = Vector2.zero;
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        public void Step(float dt)
        {
            if (!enemy.CanAct) return;
            Vector2 toTarget = (Vector2)enemy.Target.transform.position - enemy.Body.position;
            repathLeft -= dt;
            if (repathLeft <= 0f)
            {
                repathLeft += repathInterval;
                direction = Direction8.SnapWorld(toTarget);
                enemy.Facing = Direction8.ToFacing(direction, enemy.Facing);
            }
            bool close = Direction8.ToGround(toTarget).sqrMagnitude < stopDistance * stopDistance;
            enemy.Body.linearVelocity = close ? Vector2.zero : direction * enemy.Data.moveSpeed;
        }
    }
}
