#if NT_CAPTURE
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Effects;
using NightmareTeddy.Enemies;
using NightmareTeddy.Player;
using NightmareTeddy.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace NightmareTeddy.Capture
{
    /// <summary>
    /// 홍보 영상 촬영용 자동 플레이 (캡처 빌드 NT_CAPTURE + 실행 인자 -autopilot에서만 켜진다).
    /// 가상 키보드·마우스로 사람과 같은 입력을 넣어 타이틀부터 구출 엔딩까지 진행하고, 장면마다 스크린샷을 남긴다.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class Autopilot : MonoBehaviour
    {
        private static readonly float[] Ranges = { 18f, 16f, 15f, 18f }; // AR, SMG, 샷건, 바주카 (바닥 단위)

        private Keyboard kb;
        private Mouse mouse;
        private readonly HashSet<Key> held = new HashSet<Key>();
        private readonly Dictionary<Key, int> taps = new Dictionary<Key, int>();
        private Vector2 mousePos;
        private bool mouseDown;

        private CaptureRecorder recorder;
        private AudioListener listener;
        private string shotDir;
        private readonly HashSet<string> shots = new HashSet<string>();
        private int savedEndingSeen;
        private float nextStyleDash;
        private float sceneTime, lastSpace, lastSwitch, lastPick, hoverSince = -1f, strafeFlip;
        private float strafeSign = 1f;
        private bool sawEnding, deadLogged, forcedStart;
        private int lastRoom = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("-capture");
            if (dir == null) return;
            var go = new GameObject("Autopilot");
            DontDestroyOnLoad(go);
            var recorder = go.AddComponent<CaptureRecorder>();
            recorder.Begin(dir);
            bootDir = dir;
            go.AddComponent<Autopilot>().recorder = recorder;
        }

        private static string bootDir;

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        private void Awake()
        {
            shotDir = Path.Combine(bootDir, "shots");
            Directory.CreateDirectory(shotDir);
            savedEndingSeen = PlayerPrefs.GetInt("NightmareTeddy.EndingSeen", 0);
            GameSession.ResetEndingSeen(); // 처음 타이틀은 감염 전 모습으로
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            kb = InputSystem.AddDevice<Keyboard>("AutopilotKeyboard");
            mouse = InputSystem.AddDevice<Mouse>("AutopilotMouse");
            // 최종 믹스를 받으려면 AudioSource가 없는 오브젝트의 리스너여야 한다. 게임 쪽 리스너는 Update에서 끈다.
            listener = gameObject.AddComponent<AudioListener>();
            gameObject.AddComponent<AudioTap>();
            mousePos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            SceneManager.sceneLoaded += (s, _) => { sceneTime = 0f; recorder.Mark("scene " + s.name); };
        }

        private void Update()
        {
            sceneTime += Mathf.Min(Time.unscaledDeltaTime, 0.1f); // 로딩 프레임의 긴 시간은 세지 않는다
            held.Clear();
            mouseDown = false;
            foreach (var other in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (other != listener && other.enabled) other.enabled = false;

            if (SceneManager.GetActiveScene().name == GameSession.TitleScene) Title();
            else Castle();

            Send();
        }

        // ---------------------------------------------------------------- 타이틀

        private void Title()
        {
            if (sawEnding)
            {
                if (sceneTime > 4f) Shot("12-title-after-ending");
                if (sceneTime > 6f) Finish();
                return;
            }
            if (sceneTime > 3.5f) Shot("01-title");
            if (sceneTime > 5f && sceneTime - lastSpace > 2f)
            {
                lastSpace = sceneTime;
                Tap(Key.Enter);
            }
            if (sceneTime > 10f && !forcedStart && (forcedStart = true)) // 선택이 다른 버튼에 가 있으면 직접 시작
                typeof(TitleScreen).GetMethod("StartGame", BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.Invoke(FindAnyObjectByType<TitleScreen>(), null);
        }

        private void Finish()
        {
            PlayerPrefs.SetInt("NightmareTeddy.EndingSeen", savedEndingSeen);
            PlayerPrefs.Save();
            if (finishing) return;
            finishing = true;
            recorder.End();
            Invoke(nameof(Quit), 2f); // 남은 프레임 JPG 저장을 기다린다
        }

        private bool finishing;

        private void Quit()
        {
            Application.Quit();
        }

        // ---------------------------------------------------------------- 성

        private void Castle()
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player == null) return;
            var input = player.Input;
            Vector2 pos = player.transform.position;
            var room = ActiveRoom();
            if (room != null && room.RoomIndex != lastRoom)
            {
                lastRoom = room.RoomIndex;
                recorder.Mark("room " + lastRoom);
            }

            if (player.Health.IsDead)
            {
                if (!deadLogged) recorder.Mark("death");
                deadLogged = true;
                return;
            }
            deadLogged = false;

            if (TryPickCard(room)) return;

            if (input.MovementOnly && input.Enabled)
            {
                Rescue(pos);
                return;
            }

            bool combat = input.TryGetAimPosition(out _);
            if (!combat)
            {
                if (input.Enabled && room != null && room.Cleared) WalkOutGate(pos);
                else Dialogue(room);
                return;
            }
            sawEnding = false;
            Fight(player, pos, room);
        }

        private static RoomController ActiveRoom()
        {
            foreach (var r in FindObjectsByType<RoomController>(FindObjectsSortMode.None))
                if (r.isActiveAndEnabled) return r;
            return null;
        }

        private void Dialogue(RoomController room)
        {
            var boss = FindAnyObjectByType<BossController>();
            if (room != null && room.RoomIndex == 1 && sceneTime > 2.5f) Shot("02-opening-monologue");
            if (boss != null && boss.Current != BossController.State.Waiting && boss.Health > 0f && sceneTime > 1f)
                Shot("09-boss-talk");
            if (Time.unscaledTime - lastSpace < 2.2f) return; // 대사를 읽을 시간
            lastSpace = Time.unscaledTime;
            Tap(Key.Space);
        }

        private void Rescue(Vector2 pos)
        {
            var rescue = FindAnyObjectByType<BossRescue>();
            if (rescue == null) return;
            Shot("11a-boss-cleared");
            Vector2 target = (Vector2)rescue.transform.position + Vector2.down * 0.55f;
            if (Direction8.ToGround(target - pos).magnitude > 0.35f) Move(target - pos);
            else if (Time.unscaledTime - lastSpace > 0.5f)
            {
                lastSpace = Time.unscaledTime;
                Tap(Key.Space);
                sawEnding = true;
            }
        }

        private void WalkOutGate(Vector2 pos)
        {
            CastleGate gate = null;
            foreach (var g in FindObjectsByType<CastleGate>(FindObjectsSortMode.None))
                if (g.IsOpen && (gate == null || Vector2.Distance(g.Center, pos) < Vector2.Distance(gate.Center, pos))) gate = g;
            if (gate == null) return;
            Shot($"07-gate-stage{lastRoom}");
            Vector2 to = gate.Center - pos;
            if (Direction8.ToGround(to).magnitude > 0.7f) Move(to);
            else Move(new Vector2(2f, 1f)); // 북동쪽으로 벽 선을 넘는다
        }

        // ---------------------------------------------------------------- 카드

        private bool TryPickCard(RoomController room)
        {
            var picker = room != null ? room.GetComponent<AugmentPicker>() : null;
            if (picker == null) return false;
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var direct = typeof(AugmentPicker).GetField("direct", flags).GetValue(picker) as InputAction[];
            if (direct == null || !direct[0].enabled) { hoverSince = -1f; return false; }
            if (!(typeof(AugmentPicker).GetField("cards", flags).GetValue(picker) is Array cards)) return false;

            int best = 0, bestScore = int.MinValue;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards.GetValue(i);
                var data = (AugmentCard)card.GetType().GetField("Data").GetValue(card);
                int score = Score(data);
                if (score > bestScore) { bestScore = score; best = i; }
            }
            if (hoverSince < 0f) hoverSince = Time.unscaledTime;
            float shown = Time.unscaledTime - hoverSince;
            if (shown > 2.0f)
            {
                var root = (RectTransform)cards.GetValue(best).GetType().GetField("Root").GetValue(cards.GetValue(best));
                mousePos = Vector2.Lerp(mousePos, RectTransformUtility.WorldToScreenPoint(null, root.position), 0.2f);
            }
            if (shown > 2.4f) Shot($"06-cards-stage{lastRoom}");
            if (shown > 3.2f && Time.unscaledTime - lastPick > 1f)
            {
                lastPick = Time.unscaledTime;
                Tap(Key.Digit1 + best);
                recorder.Mark($"pick {((AugmentCard)cards.GetValue(best).GetType().GetField("Data").GetValue(cards.GetValue(best))).Kind}");
            }
            return true;
        }

        private static int Score(AugmentCard c) => c.Kind switch
        {
            AugmentKind.RailMode => 120,
            AugmentKind.NewWeapon => c.Slot == 2 ? 110 : 90,
            AugmentKind.ExtraHealth => 105,
            AugmentKind.FasterDashRecovery => 70,
            AugmentKind.HigherDamage => 65,
            AugmentKind.FasterFire => 60,
            AugmentKind.FasterMovement => 55,
            AugmentKind.FasterReload => 35,
            AugmentKind.BiggerMagazine => 30,
            _ => 20,
        };

        // ---------------------------------------------------------------- 전투

        private struct Target { public Vector2 Pos, Vel; public float Dist; public bool Boss; }

        private void Fight(PlayerController player, Vector2 pos, RoomController room)
        {
            var targets = new List<Target>();
            foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (e.IsDead || e.IsSpawning || !e.isActiveAndEnabled) continue;
                Vector2 p = e.transform.position;
                targets.Add(new Target { Pos = p, Vel = e.Body != null ? e.Body.linearVelocity : Vector2.zero, Dist = Ground(p - pos) });
            }
            var boss = FindAnyObjectByType<BossController>();
            bool bossUp = boss != null && boss.Health > 0f &&
                          boss.Current is BossController.State.Chase or BossController.State.Summon or BossController.State.PhaseTransition;
            if (bossUp) targets.Add(new Target { Pos = boss.transform.position, Dist = Ground((Vector2)boss.transform.position - pos), Boss = true });

            var gun = player.Gun;
            var mag = gun.Magazine;
            Vector2 center = room != null ? RoomCenter(room) : pos;

            if (targets.Count == 0 && room != null && room.Cleared)
            {
                WalkOutGate(pos);
                return;
            }
            if (targets.Count == 0)
            {
                Vector2 toCenter = center - pos;
                if (Ground(toCenter) > 1.5f) { Move(toCenter); held.Add(Key.LeftShift); }
                if (!mag.IsReloading && mag.Rounds < gun.CapacityAt(gun.CurrentIndex, gun.MagazineUpgrades) && Time.unscaledTime - lastSwitch > 0.5f)
                {
                    lastSwitch = Time.unscaledTime;
                    Tap(Key.R);
                }
                Aim(center + Vector2.up * 0.6f, 0.15f);
                return;
            }

            targets.Sort((a, b) => a.Dist.CompareTo(b.Dist));
            Target nearest = targets[0];
            Target focus = nearest;
            if (bossUp && !nearest.Boss && nearest.Dist > 3.5f) focus = targets.Find(t => t.Boss);
            int crowd = targets.FindAll(t => t.Dist < 3.5f).Count;

            // 레일: 보스나 몰려든 적에게 돌진
            var rail = player.Rail;
            if (rail.Engaged)
            {
                Vector2 goal = bossUp ? (Vector2)boss.transform.position : Densest(targets);
                Move(goal - pos);
                Aim(goal, 0.3f);
                return;
            }
            bool hurt = player.Health.Current <= 2;
            int pressedNow = targets.FindAll(t => t.Dist < 2.2f).Count;
            if (rail.CanStart && (bossUp ? nearest.Boss || focus.Boss || (hurt && crowd >= 2) : crowd >= 5 || pressedNow >= 3 || (hurt && crowd >= 2)))
            {
                Tap(Key.LeftCtrl);
                Shot("10-rail-mode");
            }

            // 무기: 가까우면 샷건, 무리에는 바주카, 보스에는 바주카·기관총, 나머지는 기관총/AR
            int want = 0;
            if (Owned(gun, 1)) want = 1;
            if (Owned(gun, 3) && (focus.Boss || CountNear(targets, focus.Pos, 2.6f) >= 4) && focus.Dist > 3f) want = 3;
            if (Owned(gun, 2) && nearest.Dist < 3.2f) want = 2;
            if (nearest.Dist < 2.5f) want = PreferLoaded(gun, want); // 급할 때만 장전 대신 무기 교체
            if (want != gun.CurrentIndex && Time.unscaledTime - lastSwitch > 0.6f)
            {
                lastSwitch = Time.unscaledTime;
                Tap(Key.Digit1 + want);
            }

            Vector2 aimAt = focus.Pos + focus.Vel * 0.12f + Vector2.up * 0.15f;
            Aim(aimAt, 0.45f);
            mouseDown = focus.Dist < Ranges[gun.CurrentIndex] * 0.9f;

            // 이동: 다가오는 적(돌진 중이면 더 크게)에게서 물러나며 원을 그리고, 방 가운데 쪽으로 돌아온다
            Vector2 away = Vector2.zero;
            bool charging = false;
            foreach (var t in targets)
            {
                if (t.Dist > 5f) continue;
                Vector2 g = Direction8.ToGround(pos - t.Pos);
                float rush = Vector2.Dot(Direction8.ToGround(t.Vel), g.normalized);
                if (rush > 4f && t.Dist < 3.2f) charging = true;
                away += g.normalized * (t.Boss ? 2.5f : 1f) * (rush > 4f ? 3f : 1f) / Mathf.Max(0.4f, t.Dist * t.Dist);
            }
            Vector2 toFocus = Direction8.ToGround(focus.Pos - pos).normalized;
            Vector2 tangent = new Vector2(-toFocus.y, toFocus.x) * strafeSign;
            if (Time.unscaledTime > strafeFlip) { strafeFlip = Time.unscaledTime + UnityEngine.Random.Range(2.5f, 5f); strafeSign = -strafeSign; }
            float keep = focus.Boss ? 4.5f : FindAnyObjectByType<AmbushDasher>() != null ? 5.5f : 4f; // 상자 돌진 사거리 밖
            Vector2 radial = toFocus * Mathf.Clamp((focus.Dist - keep) * 0.4f, -1f, 1f);
            Vector2 home = Direction8.ToGround(center - pos);
            Vector2 homePull = home * Mathf.Clamp01((home.magnitude - 2.5f) * 0.3f);
            Vector2 escape = away.normalized * 2f + homePull;
            int pressed = targets.FindAll(t => t.Dist < 2.2f).Count;
            Vector2 sidestep = DashThreat(pos, away + homePull * 0.5f, out bool dashIncoming);

            if (sidestep != Vector2.zero && pressed < 3)
            {
                // 깜짝 상자가 노리는 직선에서 옆으로 달려 빠지고, 이미 튀어나왔으면 구른다
                mouseDown = false;
                Move(Direction8.ToScreen(sidestep * 3f + homePull));
                held.Add(Key.LeftShift);
                if (dashIncoming && player.Motor.CanDash) Tap(Key.Space);
            }
            else if ((nearest.Dist < 1.5f || charging) && player.Motor.CanDash)
            {
                // 사격을 떼고 구르면 이동 방향으로 멀리(일반 대시) 빠진다
                mouseDown = false;
                Move(Direction8.ToScreen(escape));
                Tap(Key.Space);
            }
            else if (pressed >= 3)
            {
                mouseDown = false; // 포위되면 쏘기보다 달려서 빠져나온다
                Move(Direction8.ToScreen(escape));
                held.Add(Key.LeftShift);
            }
            else if (gun.Magazine.IsReloading)
            {
                // 장전 중에는 달리면서 거리를 벌린다
                Move(Direction8.ToScreen(away * 3f + tangent * 1.2f + radial + homePull));
                held.Add(Key.LeftShift);
            }
            else
            {
                Move(Direction8.ToScreen(away * 3f + tangent * 0.7f + radial + homePull));
                if (nearest.Dist < 2.5f) held.Add(Key.LeftShift);
                // 쏘면서 뒤로 빠지는 사격 대시를 틈틈이 섞는다
                if (mouseDown && nearest.Dist < 4f && player.Motor.CanDash && Time.unscaledTime > nextStyleDash)
                {
                    nextStyleDash = Time.unscaledTime + UnityEngine.Random.Range(1.2f, 2.5f);
                    Tap(Key.Space);
                }
            }
            // 탄이 반쯤 비었고 사거리 안에 적이 없으면 미리 재장전
            if (!gun.Magazine.IsReloading && focus.Dist > Ranges[gun.CurrentIndex] && gun.Magazine.Rounds * 2 < gun.CapacityAt(gun.CurrentIndex, gun.MagazineUpgrades))
                Tap(Key.R);
            if (targets.Count >= 8 && mouseDown && room != null) Shot($"05-combat-stage{room.RoomIndex}");
            if (lastRoom == 1 && targets.Count >= 3 && mouseDown) Shot("04-first-wave");
            if (bossUp && boss.Phase >= 2 && mouseDown) Shot($"10-boss-phase{boss.Phase}");
            if (bossUp && mouseDown && crowd >= 2) Shot("10-boss-fight");
        }

        private static readonly FieldInfo DashDirField =
            typeof(AmbushDasher).GetField("dashDirection", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>조준·돌진 중인 깜짝 상자의 돌진선 위에 있으면 바닥 기준 옆으로 피할 방향. 없으면 0.</summary>
        private static Vector2 DashThreat(Vector2 pos, Vector2 open, out bool incoming)
        {
            incoming = false;
            Vector2 dodge = Vector2.zero;
            foreach (var box in FindObjectsByType<AmbushDasher>(FindObjectsSortMode.None))
            {
                if (box.Current != AmbushDasher.Phase.Aim && box.Current != AmbushDasher.Phase.Dash) continue;
                var enemy = box.GetComponent<Enemy>();
                if (enemy == null || enemy.IsDead) continue;
                Vector2 rel = Direction8.ToGround(pos - (Vector2)box.transform.position);
                if (rel.magnitude > 6f) continue;
                Vector2 d = Direction8.ToGround((Vector2)DashDirField.GetValue(box)).normalized;
                float along = Vector2.Dot(rel, d);
                Vector2 perp = rel - d * along;
                if (along < -0.5f || along > 5.5f || perp.magnitude > 1.3f) continue;
                Vector2 side = new Vector2(-d.y, d.x);
                // 두 옆 중 적이 적은(트인) 쪽으로 비킨다
                if (Vector2.Dot(side, open) < 0f) side = -side;
                dodge += side;
                if (box.Current == AmbushDasher.Phase.Dash && along < 3f) incoming = true;
            }
            return dodge == Vector2.zero ? Vector2.zero : (dodge.normalized * 2f + open.normalized).normalized;
        }

        private static bool Owned(PlayerArsenal gun, int i) => gun.IsOwned(i);

        // 고른 무기가 장전 중이면 탄이 남은 다른 무기로 바꿔 쏜다
        private static int PreferLoaded(PlayerArsenal gun, int want)
        {
            var m = gun.GetSlot(want).Magazine;
            if (m.CanFire) return want;
            foreach (int i in new[] { 1, 2, 0, 3 })
                if (gun.IsOwned(i) && gun.GetSlot(i).Magazine.CanFire) return i;
            return want;
        }

        private static int CountNear(List<Target> ts, Vector2 p, float r)
        {
            int n = 0;
            foreach (var t in ts) if (Ground(t.Pos - p) < r) n++;
            return n;
        }

        private static Vector2 Densest(List<Target> ts)
        {
            Vector2 best = ts[0].Pos;
            int most = 0;
            foreach (var t in ts)
            {
                int n = CountNear(ts, t.Pos, 2f);
                if (n > most) { most = n; best = t.Pos; }
            }
            return best;
        }

        private static Vector2 RoomCenter(RoomController room)
        {
            Collider2D walls = null;
            for (var t = room.transform; t != null && walls == null; t = t.parent)
                walls = t.Find("Room_Diamond")?.GetComponent<Collider2D>();
            return walls != null ? (Vector2)walls.bounds.center : (Vector2)room.transform.position;
        }

        private static float Ground(Vector2 v) => Direction8.ToGround(v).magnitude;

        // ---------------------------------------------------------------- 입력

        private void Aim(Vector2 world, float smoothing)
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector2 screen = cam.WorldToScreenPoint(world);
            mousePos = Vector2.Lerp(mousePos, screen, smoothing);
        }

        /// <summary>월드(화면) 방향에 가장 가까운 8방향 키를 누른다.</summary>
        private void Move(Vector2 world)
        {
            if (world.sqrMagnitude < 0.0001f) return;
            int best = 0;
            float bestDot = -2f;
            for (int i = 0; i < 8; i++)
            {
                float d = Vector2.Dot(Direction8.ToVector((Dir8)i), world.normalized);
                if (d > bestDot) { bestDot = d; best = i; }
            }
            switch ((Dir8)best)
            {
                case Dir8.E: held.Add(Key.D); break;
                case Dir8.NE: held.Add(Key.D); held.Add(Key.W); break;
                case Dir8.N: held.Add(Key.W); break;
                case Dir8.NW: held.Add(Key.A); held.Add(Key.W); break;
                case Dir8.W: held.Add(Key.A); break;
                case Dir8.SW: held.Add(Key.A); held.Add(Key.S); break;
                case Dir8.S: held.Add(Key.S); break;
                case Dir8.SE: held.Add(Key.D); held.Add(Key.S); break;
            }
        }

        private void Tap(Key key)
        {
            if (!taps.ContainsKey(key)) taps[key] = 2; // 두 프레임 누른 뒤 뗀다
        }

        private void Send()
        {
            var release = new List<Key>();
            foreach (var pair in taps) if (pair.Value > 0) held.Add(pair.Key);
            foreach (var key in new List<Key>(taps.Keys))
            {
                taps[key]--;
                if (taps[key] < -1) release.Add(key); // 뗀 뒤 한 프레임 쉬어야 다시 누를 수 있다
            }
            foreach (var key in release) taps.Remove(key);

            var keys = new Key[held.Count];
            held.CopyTo(keys);
            InputSystem.QueueStateEvent(kb, new KeyboardState(keys));
            var state = new MouseState { position = mousePos }.WithButton(MouseButton.Left, mouseDown);
            InputSystem.QueueStateEvent(mouse, state);
        }

        private void Shot(string name)
        {
            if (!shots.Add(name)) return;
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, name + ".png"));
            recorder.Mark("shot " + name);
        }

        private void OnDestroy()
        {
            if (kb != null) InputSystem.RemoveDevice(kb);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
        }
    }
}
#endif
