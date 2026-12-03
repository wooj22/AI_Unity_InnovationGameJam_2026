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
        private const int MaxCarriers = 5;
        private const float BurstTime = 0.55f;
        private const string ResourcePath = "TeddyDeath/";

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
            public Part Part;
            public Vector2 Start, Pickup, Destination;
            public float CollectTime, CarryTime;
        }

        private readonly List<Part> parts = new List<Part>(Layout.Length);
        private Transform group;
        private Transform playerRoot;

        internal IEnumerator Burst(PlayerHealth player, LayerMask walls, float holdTime)
        {
            playerRoot = player.transform;
            Vector2 foot = playerRoot.position;
            var visual = player.GetComponentInChildren<PlayerVisual>();
            var source = visual != null ? visual.Renderer : null;
            var material = source != null ? source.sharedMaterial : null;
            group = new GameObject("Teddy death parts").transform;
            group.SetParent(transform, false);

            for (int i = 0; i < Layout.Length; i++)
            {
                var slot = Layout[i];
                var sprite = Resources.Load<Sprite>(ResourcePath + slot.Name);
                if (sprite == null) continue;

                var renderer = new GameObject(slot.Name).AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(group, false);
                renderer.sprite = sprite;
                renderer.sortingLayerName = "Actors";
                if (material != null) renderer.sharedMaterial = material;
                var wall = Physics2D.Raycast(foot, slot.Scatter.normalized, slot.Scatter.magnitude, walls);
                Vector2 floor = wall.collider == null ? foot + slot.Scatter
                    : foot + slot.Scatter.normalized * Mathf.Max(0f, wall.distance - 0.12f);
                parts.Add(new Part
                {
                    Renderer = renderer, Joint = foot + slot.Joint, Floor = floor,
                    Angle = (i % 2 == 0 ? 1f : -1f) * (57f + i * 19f)
                });
            }

            if (parts.Count == Layout.Length) visual?.HideForDeathSequence();
            else group.gameObject.SetActive(false);
            gameObject.AddComponent<DeathCottonBurst>().Emit(foot + Vector2.up * 0.2f, material);

            float duration = Mathf.Max(BurstTime, holdTime);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                DrawBurst(Mathf.Clamp01(elapsed / BurstTime));
                yield return null;
            }
            DrawBurst(1f);
        }

        private void DrawBurst(float progress)
        {
            float travel = Mathf.Sin(progress * Mathf.PI * 0.5f);
            float lift = Mathf.Sin(progress * Mathf.PI) * 0.55f;
            foreach (var part in parts)
            {
                Vector2 position = Vector2.Lerp(part.Joint, part.Floor + Vector2.up * 0.12f, travel);
                part.Renderer.transform.SetPositionAndRotation(position + Vector2.up * lift,
                    Quaternion.Euler(0f, 0f, part.Angle * travel));
                part.Renderer.sortingOrder = ActorDepth.OrderAt(part.Floor.y);
            }
        }

        internal IEnumerator Carry(Enemy[] enemies, Vector2 door, Vector2 lane, float collectSpeed, float carrySpeed)
        {
            if (parts.Count != Layout.Length) yield break;
            Vector2 origin = playerRoot.position;
            Array.Sort(enemies, (first, second) => Distance(first.transform.position, origin)
                .CompareTo(Distance(second.transform.position, origin)));

            var available = new List<Part>(parts);
            var carriers = new List<Carrier>(MaxCarriers);
            foreach (var enemy in enemies)
            {
                if (enemy.IsDead || enemy.Data == null || enemy.Renderer == null) continue;
                Vector2 start = enemy.transform.position;
                int nearest = 0;
                for (int i = 1; i < available.Count; i++)
                    if (Distance(start, available[i].Floor) < Distance(start, available[nearest].Floor))
                        nearest = i;
                var part = available[nearest];
                available.RemoveAt(nearest);
                enemy.BeginDeathCarry();
                carriers.Add(new Carrier { Enemy = enemy, Part = part, Start = start, Pickup = part.Floor });
                if (carriers.Count == MaxCarriers) break;
            }
            if (carriers.Count == 0) yield break;

            for (int i = 0; i < carriers.Count; i++)
            {
                var carrier = carriers[i];
                carrier.Destination = door + lane * ((i - (carriers.Count - 1) * 0.5f) * 0.3f);
                carrier.CollectTime = TravelTime(carrier.Start, carrier.Pickup, collectSpeed, 2f);
                carrier.CarryTime = TravelTime(carrier.Pickup, carrier.Destination, carrySpeed, 3.2f);
                carriers[i] = carrier;
            }

            yield return MoveCarriers(carriers, false);
            yield return new WaitForSeconds(0.16f);

            var cameraTarget = new GameObject("Teddy part carriers camera target").transform;
            cameraTarget.SetParent(group, false);
            cameraTarget.position = origin;
            StageCameraBounds.ForCamera(Camera.main, playerRoot)?.TrackDeathCarry(cameraTarget);
            yield return MoveCarriers(carriers, true, cameraTarget);
            yield return new WaitForSeconds(0.25f);
        }

        private static IEnumerator MoveCarriers(List<Carrier> carriers, bool carrying,
            Transform cameraTarget = null)
        {
            float duration = 0f;
            foreach (var carrier in carriers)
                duration = Mathf.Max(duration, carrying ? carrier.CarryTime : carrier.CollectTime);

            for (float elapsed = 0f; ; elapsed += Time.deltaTime)
            {
                Vector2 center = Vector2.zero;
                foreach (var carrier in carriers)
                {
                    var enemy = carrier.Enemy;
                    Vector2 from = carrying ? carrier.Pickup : carrier.Start;
                    Vector2 to = carrying ? carrier.Destination : carrier.Pickup;
                    float progress = Mathf.Clamp01(elapsed / (carrying ? carrier.CarryTime : carrier.CollectTime));
                    Vector2 position = Vector2.Lerp(from, to, progress);
                    enemy.MoveDeathCarry(position);
                    center += position;
                    if (!carrying) continue;

                    var renderer = carrier.Part.Renderer;
                    Vector2 facing = Direction8.ToVector(enemy.Facing);
                    float lift = Mathf.Min(0.52f, enemy.Renderer.bounds.size.y * 0.46f);
                    float bob = Mathf.Sin(progress * Mathf.PI * 8f) * 0.075f;
                    renderer.transform.SetPositionAndRotation(position + facing * 0.25f + Vector2.up * (lift + bob),
                        Quaternion.Euler(0f, 0f, carrier.Part.Angle * 0.45f + bob * 90f));
                    renderer.sortingLayerID = enemy.Renderer.sortingLayerID;
                    renderer.sortingOrder = ActorDepth.OrderAt(position.y) + 1;
                }
                if (cameraTarget != null)
                    cameraTarget.position = center / carriers.Count + Vector2.up * 0.45f;
                if (elapsed >= duration) break;
                yield return null;
            }

            foreach (var carrier in carriers)
                carrier.Enemy.MoveDeathCarry(carrying ? carrier.Destination : carrier.Pickup);
        }

        private static float TravelTime(Vector2 from, Vector2 to, float speed, float limit) =>
            Mathf.Clamp(Mathf.Sqrt(Distance(from, to)) / Mathf.Max(0.1f, speed), 0.23f, limit);

        private static float Distance(Vector2 from, Vector2 to) =>
            Direction8.ToGround(to - from).sqrMagnitude;
    }
}
