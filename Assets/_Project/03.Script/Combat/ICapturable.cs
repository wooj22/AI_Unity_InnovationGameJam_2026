using UnityEngine;

namespace NightmareTeddy.Combat
{
    /// <summary>
    /// 차징 찌르기 포획 대상 (문서 04 §2, §6-4). 보스와 죽은 적은 CanBeCaptured = false.
    /// 포획 중: 이동 AI 정지, 몸통 데미지 꺼짐, SetCapturedPosition으로 위치 고정(MovePosition, 벽 충돌 유지).
    /// </summary>
    public interface ICapturable
    {
        bool CanBeCaptured { get; }
        Transform Transform { get; }
        void BeginCapture();
        /// <summary>화면(월드) 좌표. 매 물리 프레임 호출된다.</summary>
        void SetCapturedPosition(Vector2 position);
        /// <summary>해제. direction은 바닥 좌표 단위 벡터, knockback은 바닥 거리, stun은 경직 초(끝나면 몸통 데미지 다시 켬).</summary>
        void EndCapture(Vector2 direction, float knockback, float stun);
    }
}
