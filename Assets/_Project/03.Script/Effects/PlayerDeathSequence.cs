using System;
using System.Collections;
using System.Collections.Generic;
using NightmareTeddy.Core;
using NightmareTeddy.Enemies;
using NightmareTeddy.Player;
using UnityEngine;

namespace NightmareTeddy.Effects
{
    /// <summary>사망한 테디를 솜과 여섯 파츠로 흩뜨리고, 살아 있는 적이 하나씩 운반한다.</summary>
    internal sealed class PlayerDeathSequence : MonoBehaviour
    {
        private const int LeftArmIndex = 2;
        private const float LeftShoulderHeight = 0.92f;
        private const float BurstTime = 0.55f;
        private const float DoorApproach = 0.85f;
        private const float DoorDepth = 1.25f;
        private const string ResourcePath = "TeddyDeath/";

        internal readonly struct Exit
        {
            public readonly Vector2 Center, Outward;
            public readonly float HalfWidth;
            public readonly Func<IEnumerator> Open;

            public Exit(Vector2 center, Vector2 outward, float halfWidth, Func<IEnumerator> open)
            {
                Center = center;
                Outward = outward;
                HalfWidth = halfWidth;
                Open = open;
            }
        }

        private static readonly (string Name, Vector2 Joint, Vector2 Scatter)[] Layout =
        {
            ("Head", new Vector2(0f, 0.96f), new Vector2(0f, 0.95f)),
            ("Torso", new Vector2(0f, 0.54f), new Vector2(0.32f, 0.26f)),
            ("LeftArm", new Vector2(-0.22f, 0.55f), new Vector2(-1.3f, 0.42f)),
            ("RightArm", new Vector2(0.22f, 0.55f), new Vector2(1.28f, 0.35f)),
            ("LeftLeg", new Vector2(-0.12f, 0.23f), new Vector2(-0.76f, -0.62f)),
            ("RightLeg", new Vector2(0.12f, 0.23f), new Vector2(0.79f, -0.62f))
        };

        private struct Part
        {
            public SpriteRenderer Renderer;
            public Vector2 Joint, Floor;
            public float Angle;
        }

        private struct Carrier
        {
            public Enemy Enemy;
            public Part[] Parts;
            public Vector2 Start, Pickup, DoorFront, DoorInside;
            public float CollectTime, CarryTime, EnterTime;
        }

        private enum MovePhase { Collect, Approach, Enter }

        private readonly List<Part> parts = new List<Part>(Layout.Length);
        private Transform group;
        private Transform playerRoot;
        private Part? detachedArm;
        private Coroutine armFall;

        internal void DropArm(PlayerHealth player, LayerMask walls, bool animate, Vector2 impactDirection = default)
        {
            if (detachedArm.HasValue) return;
            var source = player.GetComponentInChildren<PlayerVisual>()?.Renderer;
            Vector2 leftOnGround = LeftOnGround(player);
            Vector2 left = Direction8.ToScreen(leftOnGround);
            Vector2 foot = player.transform.position;
            Vector2 joint = ShoulderOffset(left);
            Vector2 launch = animate
                ? Direction8.ToScreen((leftOnGround + Direction8.ToGround(impactDirection).normalized * 0.48f).normalized * 3.8f)
                : left * 1.04f;
            detachedArm = CreatePart(LeftArmIndex, foot, joint, launch, walls, source, transform);
            if (!detachedArm.HasValue) return;
            if (!animate)
            {
                DrawPart(detachedArm.Value, 1f);
                return;
            }

            var effects = player.GetComponent<CombatEffects>();
            effects?.PlayerArmBurst(foot + joint, launch.normalized);
            armFall = StartCoroutine(Fall(detachedArm.Value, effects, launch.normalized));
        }

        internal static Vector2 LeftShoulder(PlayerHealth player) =>
            (Vector2)player.transform.position + ShoulderOffset(Direction8.ToScreen(LeftOnGround(player)));

        private static Vector2 LeftOnGround(PlayerHealth player)
        {
            var facing = player.GetComponent<PlayerFacing>();
            return Vector2.Perpendicular(Direction8.ToGroundVector(facing != null ? facing.Current : Dir8.SE));
        }

        private static Vector2 ShoulderOffset(Vector2 left) => left * 0.24f + Vector2.up * LeftShoulderHeight;

        internal bool RemoveDetachedArm()
        {
            if (!detachedArm.HasValue) return false;
            if (armFall != null) StopCoroutine(armFall);
            armFall = null;
            Destroy(detachedArm.Value.Renderer.gameObject);
            detachedArm = null;
            return true;
        }

        private IEnumerator Fall(Part arm, CombatEffects effects, Vector2 direction)
        {
            const float flightTime = 0.48f;
            const float bounceTime = 0.18f;
            Vector2 rest = arm.Floor + Vector2.up * 0.12f;
            Vector2 impact = Vector2.Lerp(rest, arm.Joint - Vector2.up * LeftShoulderHeight, 0.09f);
            float spin = direction.x >= 0f ? -1f : 1f;
            float impactAngle = arm.Angle + 600f * spin;
            arm.Renderer.sortingOrder = ActorDepth.OrderAt(arm.Floor.y);

            for (float elapsed = 0f; elapsed < flightTime; elapsed += Time.deltaTime)
            {
                float t = elapsed / flightTime;
                Vector2 position = Vector2.Lerp(arm.Joint, impact, t * (1.45f - 0.45f * t))
                    + Vector2.up * (3.2f * t * (1f - t));
                arm.Renderer.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, impactAngle * t));
                yield return null;
            }

            effects?.PlayerArmLanding(impact - Vector2.up * 0.12f, direction);
            for (float elapsed = 0f; elapsed < bounceTime; elapsed += Time.deltaTime)
            {
                float t = elapsed / bounceTime;
                Vector2 position = Vector2.Lerp(impact, rest, t) + Vector2.up * (0.64f * t * (1f - t));
                float angle = Mathf.Lerp(impactAngle, arm.Angle + 720f * spin, t);
                arm.Renderer.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
                yield return null;
            }
            DrawPart(arm, 1f);
            armFall = null;
        }

        internal IEnumerator Burst(PlayerHealth player, LayerMask walls, float holdTime)
        {
            playerRoot = player.transform;
            Vector2 foot = playerRoot.position;
            var visual = player.GetComponentInChildren<PlayerVisual>();
            var source = visual != null ? visual.Renderer : null;
            var material = source != null ? source.sharedMaterial : null;
            group = new GameObject("Teddy death parts").transform;
            group.SetParent(transform, false);

            if (player.HasLostArm)
            {
                DropArm(player, walls, animate: false);
                if (armFall != null) StopCoroutine(armFall);
                armFall = null;
            }
            else RemoveDetachedArm();

            for (int i = 0; i < Layout.Length; i++)
            {
                if (i == LeftArmIndex && detachedArm.HasValue) continue;
                var slot = Layout[i];
                var part = CreatePart(i, foot, slot.Joint, slot.Scatter, walls, source, group);
                if (part.HasValue) parts.Add(part.Value);
            }

            if (parts.Count + (detachedArm.HasValue ? 1 : 0) == Layout.Length) visual?.HideForDeathSequence();
            else group.gameObject.SetActive(false);
            gameObject.AddComponent<DeathCottonBurst>().Emit(foot + Vector2.up * 0.2f, material);

            if (detachedArm is Part arm)
            {
                DrawPart(arm, 1f);
                arm.Renderer.transform.SetParent(group, true);
            }
            float duration = Mathf.Max(BurstTime, holdTime);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                DrawBurst(Mathf.Clamp01(elapsed / BurstTime));
                yield return null;
            }
            DrawBurst(1f);
            if (detachedArm.HasValue) parts.Add(detachedArm.Value);
        }

        private void DrawBurst(float progress)
        {
            foreach (var part in parts) DrawPart(part, progress);
        }

        private static Part? CreatePart(int index, Vector2 foot, Vector2 joint, Vector2 scatter, LayerMask walls,
            SpriteRenderer source, Transform parent)
        {
            var sprite = Resources.Load<Sprite>(ResourcePath + Layout[index].Name);
            if (sprite == null) return null;
            var renderer = new GameObject(Layout[index].Name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.sortingLayerName = "Actors";
            if (source != null) renderer.sharedMaterial = source.sharedMaterial;
            var wall = Physics2D.Raycast(foot, scatter.normalized, scatter.magnitude, walls);
            Vector2 floor = wall.collider == null ? foot + scatter
                : foot + scatter.normalized * Mathf.Max(0f, wall.distance - 0.12f);
            return new Part
            {
                Renderer = renderer, Joint = foot + joint, Floor = floor,
                Angle = (index % 2 == 0 ? 1f : -1f) * (57f + index * 19f)
            };
        }

        private static void DrawPart(Part part, float progress)
        {
            float travel = Mathf.Sin(progress * Mathf.PI * 0.5f);
            float lift = Mathf.Sin(progress * Mathf.PI) * 0.55f;
            Vector2 position = Vector2.Lerp(part.Joint, part.Floor + Vector2.up * 0.12f, travel);
            part.Renderer.transform.SetPositionAndRotation(position + Vector2.up * lift,
                Quaternion.Euler(0f, 0f, part.Angle * travel));
            part.Renderer.sortingOrder = ActorDepth.OrderAt(part.Floor.y);
        }

        internal IEnumerator Carry(Enemy[] enemies, Exit exit, float collectSpeed, float carrySpeed)
        {
            if (parts.Count != Layout.Length) yield break;
            Vector2 origin = playerRoot.position;
            Array.Sort(enemies, (first, second) => Distance(first.transform.position, origin)
                .CompareTo(Distance(second.transform.position, origin)));

            var eligible = new List<Enemy>(Layout.Length);
            foreach (var enemy in enemies)
            {
                if (enemy.IsDead || enemy.Data == null || enemy.Renderer == null) continue;
                eligible.Add(enemy);
                if (eligible.Count == parts.Count) break;
            }
            if (eligible.Count == 0) yield break;

            bool bundled = eligible.Count < parts.Count;
            int carrierCount = bundled ? 1 : eligible.Count;
            var available = new List<Part>(parts);
            var carriers = new List<Carrier>(carrierCount);
            for (int i = 0; i < carrierCount; i++)
            {
                Enemy enemy = eligible[i];
                Vector2 start = enemy.transform.position;
                var load = new Part[bundled ? parts.Count : 1];
                Vector2 pickup = start;
                for (int j = 0; j < load.Length; j++)
                {
                    load[j] = TakeNearest(available, pickup);
                    pickup = load[j].Floor;
                }
                enemy.BeginDeathCarry();
                carriers.Add(new Carrier { Enemy = enemy, Parts = load, Start = start, Pickup = pickup });
            }

            Vector2 lane = Vector2.Perpendicular(exit.Outward);
            float spacing = Mathf.Min(0.3f, Mathf.Max(0f, exit.HalfWidth - 0.22f) * 2f / Mathf.Max(1, carriers.Count - 1));
            for (int i = 0; i < carriers.Count; i++)
            {
                var carrier = carriers[i];
                Vector2 doorway = exit.Center + lane * ((i - (carriers.Count - 1) * 0.5f) * spacing);
                carrier.DoorFront = doorway - exit.Outward * DoorApproach;
                carrier.DoorInside = doorway + exit.Outward * DoorDepth;
                carrier.CollectTime = TravelTime(carrier.Start, carrier.Pickup, collectSpeed, 2f);
                carrier.CarryTime = TravelTime(carrier.Pickup, carrier.DoorFront, carrySpeed, 3.2f);
                carrier.EnterTime = TravelTime(carrier.DoorFront, carrier.DoorInside, carrySpeed * 0.65f, 1.5f);
                carriers[i] = carrier;
            }

            var cameraTarget = new GameObject("Teddy part carriers camera target").transform;
            cameraTarget.SetParent(group, false);
            cameraTarget.position = origin;
            var camera = StageCameraBounds.ForCamera(Camera.main, playerRoot);
            if (bundled)
            {
                camera?.TrackDeathCarry(cameraTarget);
                yield return GatherBundle(carriers[0], collectSpeed, cameraTarget);
            }
            else
            {
                yield return MoveCarriers(carriers, MovePhase.Collect);
                yield return new WaitForSeconds(0.16f);
                camera?.TrackDeathCarry(cameraTarget);
            }
            yield return MoveCarriers(carriers, MovePhase.Approach, cameraTarget);
            // The focus stays at its final approach position while the gate opens and the carriers enter.
            yield return exit.Open();
            yield return MoveCarriers(carriers, MovePhase.Enter);
            yield return new WaitForSeconds(0.25f);
        }

        private static Part TakeNearest(List<Part> available, Vector2 position)
        {
            int nearest = 0;
            for (int i = 1; i < available.Count; i++)
                if (Distance(position, available[i].Floor) < Distance(position, available[nearest].Floor))
                    nearest = i;
            var part = available[nearest];
            available.RemoveAt(nearest);
            return part;
        }

        private static IEnumerator GatherBundle(Carrier carrier, float speed, Transform cameraTarget)
        {
            Vector2 start = carrier.Start;
            for (int i = 0; i < carrier.Parts.Length; i++)
            {
                Vector2 pickup = carrier.Parts[i].Floor;
                float time = TravelTime(start, pickup, speed * 1.4f, 1.5f);
                for (float elapsed = 0f; ; elapsed += Time.deltaTime)
                {
                    float progress = Mathf.Clamp01(elapsed / time);
                    Vector2 position = Vector2.Lerp(start, pickup, progress);
                    carrier.Enemy.MoveDeathCarry(position);
                    DrawLoad(carrier, i, position, progress, 1f);
                    cameraTarget.position = position + Vector2.up * 0.9f;
                    if (elapsed >= time) break;
                    yield return null;
                }
                DrawLoad(carrier, i + 1, pickup, 1f, 1f);
                start = pickup;
            }
            yield return new WaitForSeconds(0.16f);
        }

        private static IEnumerator MoveCarriers(List<Carrier> carriers, MovePhase phase,
            Transform cameraTarget = null)
        {
            float duration = 0f;
            foreach (var carrier in carriers)
                duration = Mathf.Max(duration, Leg(carrier, phase).Duration);

            for (float elapsed = 0f; ; elapsed += Time.deltaTime)
            {
                Vector2 center = Vector2.zero;
                foreach (var carrier in carriers)
                {
                    var enemy = carrier.Enemy;
                    var (from, to, time) = Leg(carrier, phase);
                    float progress = Mathf.Clamp01(elapsed / time);
                    Vector2 position = Vector2.Lerp(from, to, progress);
                    enemy.MoveDeathCarry(position);
                    center += position;
                    if (phase == MovePhase.Collect) continue;

                    float opacity = 1f;
                    if (phase == MovePhase.Enter)
                    {
                        // Start disappearing only after the carrier is past the threshold.
                        opacity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 1f, progress));
                        SetOpacity(enemy.Renderer, opacity);
                        if (progress >= 1f) enemy.Renderer.enabled = false;
                    }
                    DrawLoad(carrier, carrier.Parts.Length, position, progress, opacity);
                }
                if (cameraTarget != null)
                    cameraTarget.position = center / carriers.Count + Vector2.up * 0.9f;
                if (elapsed >= duration) break;
                yield return null;
            }

            foreach (var carrier in carriers)
                carrier.Enemy.MoveDeathCarry(Leg(carrier, phase).To);
        }

        private static void DrawLoad(Carrier carrier, int count, Vector2 position, float progress, float opacity)
        {
            var enemy = carrier.Enemy;
            Vector2 facing = Direction8.ToVector(enemy.Facing);
            float lift = Mathf.Min(0.52f, enemy.Renderer.bounds.size.y * 0.46f);
            float bob = Mathf.Sin(progress * Mathf.PI * 8f) * 0.075f;
            Vector2 hand = position + facing * 0.25f + Vector2.up * (lift + bob);
            bool bundled = carrier.Parts.Length > 1;
            for (int i = 0; i < count; i++)
            {
                var part = carrier.Parts[i];
                Vector2 offset = bundled ? new Vector2((i % 3 - 1) * 0.17f, (i / 3) * 0.17f) : Vector2.zero;
                var renderer = part.Renderer;
                renderer.transform.SetPositionAndRotation(hand + offset,
                    Quaternion.Euler(0f, 0f, part.Angle * 0.45f + bob * 90f));
                renderer.transform.localScale = Vector3.one * (bundled ? 0.82f : 1f);
                renderer.sortingLayerID = enemy.Renderer.sortingLayerID;
                renderer.sortingOrder = ActorDepth.OrderAt(position.y) + i + 1;
                SetOpacity(renderer, opacity);
            }
        }

        private static (Vector2 From, Vector2 To, float Duration) Leg(Carrier carrier, MovePhase phase) => phase switch
        {
            MovePhase.Collect => (carrier.Start, carrier.Pickup, carrier.CollectTime),
            MovePhase.Approach => (carrier.Pickup, carrier.DoorFront, carrier.CarryTime),
            _ => (carrier.DoorFront, carrier.DoorInside, carrier.EnterTime)
        };

        private static void SetOpacity(SpriteRenderer renderer, float opacity)
        {
            var color = renderer.color;
            color.a = opacity;
            renderer.color = color;
        }

        private static float TravelTime(Vector2 from, Vector2 to, float speed, float limit) =>
            Mathf.Clamp(Mathf.Sqrt(Distance(from, to)) / Mathf.Max(0.1f, speed), 0.23f, limit);

        private static float Distance(Vector2 from, Vector2 to) =>
            Direction8.ToGround(to - from).sqrMagnitude;
    }
}
