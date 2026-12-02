using UnityEngine;
using UnityEngine.InputSystem;

namespace NightmareTeddy.Player
{
    /// <summary>Input System 액션을 값으로 노출한다 (문서 02). Player 맵의 Move/Sprint/Dash/Slash/Charge.</summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        private InputActionMap map;
        private InputAction move, sprint, dash, slash, charge;

        public Vector2 Move => move.ReadValue<Vector2>();
        public bool SprintHeld => sprint.IsPressed();
        public bool DashPressed => dash.WasPressedThisFrame();
        public bool SlashPressed => slash.WasPressedThisFrame();
        public bool ChargeHeld => charge.IsPressed();
        public bool ChargePressed => charge.WasPressedThisFrame();

        private void Awake()
        {
            // 공유 에셋의 액션 상태가 플레이 모드 사이에 남지 않도록 복사본을 쓴다.
            actions = Instantiate(actions);
            map = actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            sprint = map.FindAction("Sprint", true);
            dash = map.FindAction("Dash", true);
            slash = map.FindAction("Slash", true);
            charge = map.FindAction("Charge", true);
        }

        private void OnEnable() => map.Enable();

        private void OnDisable() => map.Disable();

        private void OnDestroy() => Destroy(actions);
    }
}
