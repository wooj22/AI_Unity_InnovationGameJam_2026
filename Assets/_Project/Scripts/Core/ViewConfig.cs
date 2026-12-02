using UnityEngine;

namespace NightmareTeddy.Core
{
    public enum ViewProjection { Isometric }
    public enum DirectionMode { FourDiagonal }

    /// <summary>시점·방향 설정 (개발 기획서 문서 13). 확정값: Isometric / FourDiagonal / 26.57° / 0.5.</summary>
    [CreateAssetMenu(menuName = "NightmareTeddy/View Config", fileName = "ViewConfig")]
    public class ViewConfig : ScriptableObject
    {
        [SerializeField] private ViewProjection projection = ViewProjection.Isometric;
        [SerializeField] private DirectionMode directionMode = DirectionMode.FourDiagonal;
        [SerializeField] private float diagonalAngle = 26.57f;
        [SerializeField] private float groundYScale = 0.5f;

        public ViewProjection Projection => projection;
        public DirectionMode DirectionMode => directionMode;

        /// <summary>Direction8에 값을 넣는다. PlayerController 등 씬 시작 시 한 번 호출.</summary>
        public void Apply() => Direction8.Configure(diagonalAngle, groundYScale);

        private void OnValidate() => Apply();
    }
}
