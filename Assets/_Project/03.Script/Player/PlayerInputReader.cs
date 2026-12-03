using UnityEngine;
using UnityEngine.InputSystem;

namespace NightmareTeddy.Player
{
    /// <summary>
    /// Input System 액션을 값으로 노출한다 (문서 02).
    /// Scripted를 켜면 장치 대신 Script* 값을 쓴다 (MCP 시뮬 검증용, 게임에서는 쓰지 않음).
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        private InputActionMap map;
        private InputAction move, sprint, dash, fire, reload, aimPosition, weaponScroll, cheat, rail;
        private readonly InputAction[] weaponSlots = new InputAction[4];
        private InputControl<Vector2> lastAimControl;
        private bool rescuePressed;
        private bool suppressFireUntilRelease;

        /// <summary>false면 모든 값이 0/false (문서 09 §7-3: 씬 전환, 사망 이후 등).</summary>
        public bool Enabled { get; private set; } = true;
        public bool MovementOnly { get; private set; }
        internal Vector2? StageEntryMove { get; set; }
        private bool WeaponHandlingEnabled => Enabled && !MovementOnly;
        private bool CombatEnabled => WeaponHandlingEnabled && !StageEntryMove.HasValue;

        public Vector2 Move => !Enabled ? Vector2.zero : StageEntryMove ?? (Scripted ? ScriptMove : move.ReadValue<Vector2>());
        public bool SprintHeld => CombatEnabled && (Scripted ? ScriptSprint : sprint.IsPressed());
        public bool DashPressed => CombatEnabled && (Scripted ? scriptDashPressed : dash.WasPressedThisFrame());
        /// <summary>Space(대시 키)를 이번 프레임 눌렀는가. 입력이 막혀 있어도 읽는다 (튜토리얼 팝업 건너뛰기).</summary>
        public bool SkipPressed => !Scripted && dash.WasPressedThisFrame();

        /// <summary>대화 중에는 Space와 좌클릭을 같은 진행 입력으로 처리한다.</summary>
        internal bool TryAdvanceDialogue()
        {
            if (Scripted) return false;
            if (!fire.WasPressedThisFrame()) return SkipPressed;

            // 대화가 닫혀도 이 클릭을 놓기 전까지는 사격하지 않는다.
            suppressFireUntilRelease = fire.IsPressed();
            return true;
        }

        /// <summary>
        /// 튜토리얼 팝업의 체험 키를 이번 프레임에 눌렀는가. 입력이 막혀 있어도 읽는다.
        /// 1 대시(Space), 2 사격(좌클릭), 3 재장전(R), -1 레일 모드(Ctrl)·이동.
        /// </summary>
        public bool TutorialKeyPressed(int step)
        {
            if (Scripted) return false;
            switch (step)
            {
                case 1: return dash.WasPressedThisFrame();
                case 2: return fire.WasPressedThisFrame();
                case 3: return reload.WasPressedThisFrame();
                case -1: return rail.WasPressedThisFrame() || move.WasPerformedThisFrame();
                default: return false;
            }
        }

        public bool FireHeld => CombatEnabled && (Scripted ? ScriptFire : !suppressFireUntilRelease && fire.IsPressed());
        public bool ReloadPressed => WeaponHandlingEnabled && (Scripted ? scriptReloadPressed : reload.WasPressedThisFrame());
        public bool RailPressed => CombatEnabled && (Scripted ? scriptRailPressed : rail.WasPressedThisFrame());

        /// <summary>이번 프레임에 누른 무기 슬롯 키(1~4)의 인덱스(0~3). 없으면 -1.</summary>
        public int WeaponSlotPressed
        {
            get
            {
                if (!WeaponHandlingEnabled) return -1;
                if (Scripted) return scriptWeaponSlot;
                for (int i = 0; i < weaponSlots.Length; i++)
                    if (weaponSlots[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }

        /// <summary>이번 프레임 마우스 휠: 올리면 -1(낮은 번호 슬롯), 내리면 +1(높은 번호 슬롯), 없으면 0.</summary>
        public int WeaponScroll
        {
            get
            {
                if (!WeaponHandlingEnabled || Scripted) return 0;
                float value = weaponScroll.ReadValue<float>();
                return value > 0.01f ? -1 : value < -0.01f ? 1 : 0;
            }
        }

        /// <summary>P: 치트 모드 켜기/끄기 (테스트용).</summary>
        public bool CheatPressed => CombatEnabled && !Scripted && cheat.WasPressedThisFrame();

        /// <summary>최근 조준 장치의 현재 화면 픽셀 좌표. (0, 0)도 유효하다.</summary>
        public bool TryGetAimPosition(out Vector2 screenPosition)
        {
            if (CombatEnabled) return TryReadAimPosition(out screenPosition);
            screenPosition = Vector2.zero;
            return false;
        }

        // 전투 입력이 잠겨도 조준점의 마지막 명중 표시는 커서를 따라갈 수 있다.
        internal bool TryReadAimPosition(out Vector2 screenPosition)
        {
            screenPosition = Vector2.zero;
            if (Scripted)
            {
                if (!ScriptAimPosition.HasValue) return false;
                screenPosition = ScriptAimPosition.Value;
                return true;
            }

            // Pass Through는 이벤트 이후 Waiting으로 돌아가므로 바인딩된 컨트롤의 현재 값을 읽는다.
            var control = lastAimControl;
            if (control == null || !control.device.added)
                control = aimPosition.controls.Count > 0 ? aimPosition.controls[0] as InputControl<Vector2> : null;
            if (control == null) return false;
            screenPosition = control.ReadValue();
            return true;
        }

        /// <summary>입력 막기/허용. 막을 때 한 프레임짜리 예약 입력도 지운다.</summary>
        public void SetEnabled(bool enabled)
        {
            Enabled = enabled;
            if (enabled) return;
            rescuePressed = false;
            EndFrame();
        }

        internal void BeginRescueMovement()
        {
            MovementOnly = true;
            SetEnabled(true);
        }

        internal bool ConsumeRescuePress()
        {
            bool pressed = rescuePressed;
            rescuePressed = false;
            return pressed;
        }

        // ---- 스크립트 입력 (테스트용) ----
        public bool Scripted { get; set; }
        public Vector2 ScriptMove { get; set; }
        public bool ScriptSprint { get; set; }
        public bool ScriptFire { get; set; }
        public Vector2? ScriptAimPosition { get; set; }
        private bool scriptDashPressed;
        private bool scriptReloadPressed;
        private bool scriptRailPressed;
        private int scriptWeaponSlot = -1;

        /// <summary>다음 한 프레임 동안 Space 눌림.</summary>
        public void ScriptPressDash() => scriptDashPressed = true;

        public void ScriptPressReload() => scriptReloadPressed = true;

        public void ScriptPressRail() => scriptRailPressed = true;

        public void ScriptPressWeaponSlot(int slot) => scriptWeaponSlot = slot;

        /// <summary>PlayerController.Tick 끝에 호출: 한 프레임짜리 눌림을 지운다.</summary>
        public void EndFrame()
        {
            scriptDashPressed = false;
            scriptReloadPressed = false;
            scriptRailPressed = false;
            scriptWeaponSlot = -1;
        }

        private void Awake()
        {
            // 공유 에셋의 액션 상태가 플레이 모드 사이에 남지 않도록 복사본을 쓴다.
            actions = Instantiate(actions);
            map = actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            sprint = map.FindAction("Sprint", true);
            dash = map.FindAction("Dash", true);
            fire = map.FindAction("Fire", true);
            reload = map.FindAction("Reload", true);
            for (int i = 0; i < weaponSlots.Length; i++)
                weaponSlots[i] = map.FindAction($"Weapon{i + 1}", true);
            weaponScroll = map.FindAction("WeaponScroll", true);
            cheat = map.FindAction("Cheat", true);
            rail = map.FindAction("RailMode", true);
            aimPosition = map.FindAction("AimPosition", true);
            aimPosition.performed += OnAimPosition;
            dash.performed += OnRescuePress;
            fire.canceled += OnFireReleased;
        }

        private void OnAimPosition(InputAction.CallbackContext context) =>
            lastAimControl = context.control as InputControl<Vector2>;

        private void OnRescuePress(InputAction.CallbackContext context)
        {
            if (Enabled && MovementOnly && !Scripted) rescuePressed = true;
        }

        private void OnFireReleased(InputAction.CallbackContext context) => suppressFireUntilRelease = false;

        private void OnEnable() => map.Enable();

        private void OnDisable() => map.Disable();

        private void OnDestroy()
        {
            aimPosition.performed -= OnAimPosition;
            dash.performed -= OnRescuePress;
            fire.canceled -= OnFireReleased;
            Destroy(actions);
        }
    }
}
