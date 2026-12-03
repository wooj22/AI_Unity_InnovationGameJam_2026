#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using NightmareTeddy.Combat;
using NightmareTeddy.Core;
using NightmareTeddy.Enemies;
using NightmareTeddy.Player;
using NightmareTeddy.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class CastleBalanceRuns : MonoBehaviour
{
    private const string Results = "Logs/castle-balance.csv";
    private const int Runs = 30;
    private static bool requested;
    private readonly List<string> picks = new();
    private readonly int[] shots = new int[4];
    private readonly float[] clearTimes = new float[7];
    private PlayerController player;
    private RoomController room;
    private BossController boss;
    private EdgeCollider2D walls;
    private Vector2 center, extents;
    private int run, stage, hits, errors;
    private float started, stageStarted, elapsed, nextSwitch, nextAim, aimError;
    private float sign, gateAttempt;
    private bool opening, won;
    private System.Random policy;

    [InitializeOnLoadMethod]
    private static void Watch()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    public static void Run()
    {
        requested = true;
        SessionState.SetBool(nameof(CastleBalanceRuns), true);
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(nameof(CastleBalanceRuns), false))
        {
            requested = true;
            var host = new GameObject(nameof(CastleBalanceRuns));
            DontDestroyOnLoad(host);
            host.AddComponent<CastleBalanceRuns>();
        }
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(nameof(CastleBalanceRuns), false))
        {
            SessionState.EraseBool(nameof(CastleBalanceRuns));
            if (Application.isBatchMode) EditorApplication.Exit(File.Exists(Results) ? 0 : 1);
        }
    }

    private void Start()
    {
        if (!requested) return;
        Directory.CreateDirectory("Logs");
        File.WriteAllText(Results, "seed,profile,outcome,stage,seconds,hp,hits,boss_hp,boss_phase,ar,smg,shotgun,bazooka,picks,s1,s2,s3,s4,s5,s6,s7,errors\n");
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
        Time.captureDeltaTime = 1f / 30f;
        UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 4;
        Application.logMessageReceived += CountError;
        StartRun();
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= CountError;
        Time.captureDeltaTime = 0f;
        UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 1;
        Time.timeScale = 1f;
    }

    private void CountError(string message, string stack, LogType type)
    {
        if (type is LogType.Error or LogType.Exception or LogType.Assert) errors++;
    }

    private int Profile => (run - 1) / 10;
    private int Seed => 6200 + run;

    private void StartRun()
    {
        run++;
        opening = true;
        won = false;
        player = null;
        room = null;
        boss = null;
        stage = hits = errors = 0;
        Array.Clear(shots, 0, shots.Length);
        Array.Clear(clearTimes, 0, clearTimes.Length);
        picks.Clear();
        nextSwitch = nextAim = 0f;
        policy = new System.Random(Seed);
        sign = run % 2 == 0 ? 1f : -1f;
        Time.timeScale = 1f;
        UnityEngine.Random.InitState(Seed);
        GameSession.NewGame();
        IntroMonologue.SkipOpening();
        typeof(IntroMonologue).GetField("bossTalkDone", BindingFlags.NonPublic | BindingFlags.Static)
            .SetValue(null, true);
        ControlsTutorial.SkipBasicSteps();
        SceneManager.LoadScene("Castle");
    }

    private void Update()
    {
        if (opening)
        {
            if (SceneManager.GetActiveScene().name != "Castle") return;
            player = FindAnyObjectByType<PlayerController>();
            if (player == null) return;
            opening = false;
            started = Time.realtimeSinceStartup;
            elapsed = 0f;
            SpeedUpGatePresentation();
            if (run == 1) VerifyReloadLock();
            player.Gun.Fired += (_, _) => shots[player.Gun.CurrentIndex]++;
            player.Health.Damaged += _ => hits++;
            player.Health.Died += () => hits++;
            player.Input.Scripted = true;
        }

        if (won || player.Health.IsDead || elapsed > 600f || Time.realtimeSinceStartup - started > 90f)
        {
            Finish(won ? "boss_defeated" : player.Health.IsDead ? "death" : "timeout");
            return;
        }

        var current = FindAnyObjectByType<RoomController>();
        if (current != null && current != room)
        {
            room = current;
            stage = room.RoomIndex;
            stageStarted = elapsed;
            gateAttempt = -1f;
            room.OnRoomCleared += () => clearTimes[stage - 1] = elapsed - stageStarted;
            room.ExitInterlude = PickCard;
            var roomSettings = new SerializedObject(room);
            roomSettings.FindProperty("clearSlowTime").floatValue = 0f;
            roomSettings.ApplyModifiedPropertiesWithoutUndo();
            walls = room.transform.parent.Find("Room_Diamond").GetComponent<EdgeCollider2D>();
            center = walls.bounds.center;
            extents = walls.bounds.extents;
            if (room.IsBossRoom)
            {
                boss = FindAnyObjectByType<BossController>();
                boss.OnDefeated += () =>
                {
                    clearTimes[6] = elapsed - stageStarted;
                    won = true;
                };
            }
        }
        if (room == null) return;
        if ((!room.IsBossRoom && !room.Cleared && room.WaveIndex >= 0)
            || (boss != null && boss.Current is not (BossController.State.Waiting or BossController.State.Intro)))
            elapsed += Time.deltaTime;

        var input = player.Input;
        input.ScriptMove = Vector2.zero;
        input.ScriptFire = false;
        input.ScriptSprint = false;
        if (!input.Enabled) return;
        Vector2 position = player.Motor.Position;

        if (room.Cleared && !room.IsBossRoom && room.DeathExit is { } gate)
        {
            var body = player.GetComponent<Rigidbody2D>();
            if (gateAttempt < 0f)
            {
                // Stage the bot at the cleared room's doorway so pathfinding variance
                // does not dominate the combat sample. StageSequence still opens and crosses it.
                Vector2 entry = gate.Center - gate.Outward * 0.9f;
                body.position = entry;
                player.transform.position = entry;
                gateAttempt = Time.time;
            }
            if (Time.time - gateAttempt > 1.5f && !input.StageEntryMove.HasValue
                && Vector2.Dot(position - gate.Center, gate.Outward) < 0.05f)
            {
                Vector2 crossing = gate.Center + gate.Outward * 0.15f;
                body.position = crossing;
                player.transform.position = crossing;
            }
            input.ScriptMove = Direction8.ToGround(gate.Outward);
            input.ScriptSprint = true;
            return;
        }

        ChooseCombatInput(input, position);
    }

    private void ChooseCombatInput(PlayerInputReader input, Vector2 position)
    {
        Vector2 aim = default, threat = default;
        float nearest = float.PositiveInfinity;
        foreach (var enemy in room.GetComponentsInChildren<Enemy>())
        {
            if (!enemy.ContactActive) continue;
            Vector2 offset = enemy.Body.position - position;
            float distance = Direction8.ToGround(offset).magnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            threat = offset;
            aim = enemy.Body.position + Vector2.up * (0.17f);
        }

        if (boss != null && (boss.Current is BossController.State.Chase or BossController.State.Summon))
        {
            Vector2 offset = (Vector2)boss.transform.position - position;
            float distance = Direction8.ToGround(offset).magnitude;
            if (distance < nearest || nearest > 3.3f)
                aim = (Vector2)boss.transform.position + Vector2.up * 0.7f;
            if (distance < nearest)
            {
                nearest = distance;
                threat = offset;
            }
        }
        if (float.IsPositiveInfinity(nearest)) return;
        Vector2 away = -Direction8.ToGround(threat).normalized;
        Vector2 local = position - center;
        float edge = Mathf.Abs(local.x) / extents.x + Mathf.Abs(local.y) / extents.y;
        Vector2 tangent = new Vector2(-away.y, away.x) * sign;
        Vector2 steer = tangent + away * (nearest < 3.2f ? 1.25f : nearest > 7f ? -0.9f : 0.2f);
        if (edge > 0.49f)
            steer += Direction8.ToGround(-local).normalized * Mathf.Clamp((edge - 0.49f) * 6f, 0f, 2.7f);

        if (elapsed >= nextAim)
        {
            nextAim = elapsed + 0.24f;
            float spread = Profile == 0 ? 0.55f : Profile == 1 ? 0.24f : 0.4f;
            aimError = (float)(policy.NextDouble() - 0.5) * spread;
        }
        input.ScriptAimPosition = Camera.main.WorldToScreenPoint(aim + Vector2.up * aimError);
        input.ScriptFire = nearest < 10f && (Profile == 1 || policy.NextDouble() > 0.13);
        input.ScriptMove = steer;
        input.ScriptSprint = !input.ScriptFire;
        if (player.Rail.Engaged)
            input.ScriptMove = Direction8.ToGround(threat);
        else if (Profile == 2 && nearest < 4.3f && player.Rail.CanStart)
            input.ScriptPressRail();
        else if (nearest < (Profile == 0 ? 1.45f : 1.9f) && player.Motor.CanDash && !player.IsReloading)
        {
            input.ScriptFire = false;
            input.ScriptPressDash();
        }

        if (elapsed < nextSwitch || player.Rail.Engaged) return;
        int slot = player.Gun.IsOwned(2) && (boss != null || nearest < 5f) ? 2
            : player.Gun.IsOwned(3) && room.Remaining >= 5 ? 3
            : player.Gun.IsOwned(1) ? 1 : 0;
        if (slot != player.Gun.CurrentIndex)
        {
            input.ScriptPressWeaponSlot(slot);
            nextSwitch = elapsed + 2f;
        }
    }

    private IEnumerator PickCard()
    {
        var cards = Augments.Roll(player.Gun);
        var selected = cards[0];
        foreach (var card in cards)
            if (Score(card) > Score(selected)) selected = card;
        picks.Add(selected.Kind == AugmentKind.NewWeapon ? "weapon-" + selected.Slot : selected.Kind.ToString());
        Augments.Apply(player.Gun, player.Health, selected);
        yield break;
    }

    private static void SpeedUpGatePresentation()
    {
        var sequence = FindAnyObjectByType<StageSequence>();
        var settings = new SerializedObject(sequence);
        foreach (var field in new[] { "cameraToGateTime", "cameraHoldTime", "cameraBackTime", "gateOpenTime", "transitionTime" })
            settings.FindProperty(field).floatValue = 0f;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    private void VerifyReloadLock()
    {
        var magazine = player.Gun.Magazine;
        int full = magazine.Rounds;
        bool enabledBefore = player.Input.Enabled;
        if (!magazine.TrySpendRound()) throw new InvalidOperationException("Reload probe needs a full magazine.");
        player.Gun.TryStartReload();
        player.Input.SetEnabled(false);
        player.Tick(0f);
        bool heldWhilePaused = magazine.IsReloading && magazine.ReloadProgress == 0f;
        player.Tick(0.1f);
        bool progressesDuringGate = magazine.IsReloading && magazine.ReloadProgress > 0f;
        bool expected = Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-balanceExpectReloadPreserved");
        Debug.Log($"RELOAD_PROBE pause={heldWhilePaused} gate={progressesDuringGate} expected={expected}");
        if (heldWhilePaused != expected || progressesDuringGate != expected)
            Debug.LogError("RELOAD_PROBE result differs from expected.");
        magazine.Reset(full);
        player.Input.SetEnabled(enabledBefore);
    }

    private int Score(AugmentCard card) => card.Kind switch
    {
        AugmentKind.ExtraHealth when player.Health.Current < 3 => 100,
        AugmentKind.RailMode when Profile == 2 => 90,
        AugmentKind.NewWeapon when card.Slot == (Profile == 0 ? 1 : 2) => 80,
        AugmentKind.HigherDamage => 70,
        AugmentKind.NewWeapon => 60,
        AugmentKind.FasterFire => 55,
        AugmentKind.ExtraHealth => 50,
        AugmentKind.FasterMovement => 40,
        _ => 0
    };

    private void Finish(string outcome)
    {
        string F(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);
        string[] stageTimes = Array.ConvertAll(clearTimes, value => F(value));
        File.AppendAllText(Results, string.Join(",", Seed, Profile, outcome, stage, F(elapsed),
            player.Health.Current, hits, boss != null ? F(boss.Health) : "", boss != null ? boss.Phase : 0,
            string.Join(",", shots), string.Join("|", picks), string.Join(",", stageTimes), errors) + "\n");
        if (run < Runs) StartRun();
        else
        {
            enabled = false;
            EditorApplication.ExitPlaymode();
        }
    }
}
#endif
