using NightmareTeddy.Enemies;
using UnityEngine;

namespace NightmareTeddy.Effects
{
    /// <summary>몬스터의 그림자와 스프라이트만 움직인다. 바닥의 몸체 위치는 고정한다.</summary>
    internal sealed class WaveEntrance
    {
        private const float BoxDropStart = 0.16f;
        private const float BoxLand = 0.56f;
        private const float BoxSettle = 0.72f;
        private const float BoxOpen = 0.86f;
        private const float BoxReady = 1f;
        private const float SoldierStep = 0.43f;
        private const float SoldierReady = 0.55f;
        private const float DollLand = 0.56f;
        private const float DollReady = 0.72f;

        private readonly Transform foot;
        private readonly SpriteRenderer sprite;
        private readonly DropShadow shadow;
        private readonly EnemyData.ImpactMaterial material;
        private readonly float delay;
        private readonly float warningTime;
        private readonly bool fromShadow;
        private readonly CombatEffects effects;
        private readonly Camera camera;
        private readonly Vector3 basePosition;
        private readonly Vector3 baseScale;
        private readonly Quaternion baseRotation;
        private readonly Color baseColor;
        private readonly float readyTime;
        private float time;
        private float boxDropHeight;

        public float Duration => delay + warningTime + readyTime;
        public bool ShowClosedBox => material == EnemyData.ImpactMaterial.Spring && time < BoxOpen;

        public WaveEntrance(Transform foot, SpriteRenderer sprite, DropShadow shadow,
            EnemyData.ImpactMaterial material, float delay, CombatEffects effects, Camera camera, float warningTime,
            bool fromShadow)
        {
            this.foot = foot;
            this.sprite = sprite;
            this.shadow = shadow;
            this.material = material;
            this.delay = delay;
            this.warningTime = warningTime;
            this.fromShadow = fromShadow;
            this.effects = effects;
            this.camera = camera;
            var visual = sprite.transform;
            basePosition = visual.localPosition;
            baseScale = visual.localScale;
            baseRotation = visual.localRotation;
            baseColor = sprite.color;
            readyTime = material switch
            {
                EnemyData.ImpactMaterial.Spring => BoxReady,
                EnemyData.ImpactMaterial.Wood => SoldierReady,
                _ => DollReady
            };
            // Instantiate와 같은 프레임에도 전투 스프라이트나 그림자가 한 번 먼저 보이지 않게 한다.
            time = -delay - warningTime;
            shadow.EntranceStrength = 0f;
            if (fromShadow && warningTime > 0f && delay <= 0f) shadow.SpawnWarning = 0.6f;
            Pose(0f, 0f, 1f, 1f, Color.clear);
        }

        public void Step(float elapsed)
        {
            float previous = time;
            time = elapsed - delay - warningTime;
            switch (material)
            {
                case EnemyData.ImpactMaterial.Spring:
                    if (Crossed(previous, BoxLand)) effects?.EnemyEntranceImpact(foot.position, material);
                    if (Crossed(previous, BoxOpen)) effects?.PlayBoxOpening();
                    break;
                case EnemyData.ImpactMaterial.Wood:
                    if (Crossed(previous, SoldierStep)) effects?.EnemyEntranceImpact(foot.position, material);
                    break;
                case EnemyData.ImpactMaterial.Cloth:
                    if (Crossed(previous, DollLand)) effects?.EnemyEntranceImpact(foot.position, material);
                    break;
            }
        }

        private bool Crossed(float previous, float cue) => previous < cue && time >= cue;

        public void Draw()
        {
            if (warningTime > 0f && time >= -warningTime)
            {
                // The warning grows at the final foot position, then blends into the entrance shadow.
                shadow.SpawnWarning = time < 0f
                    ? Mathf.Lerp(0.6f, 1f, Ease(-warningTime, 0f))
                    : 1f - Ease(0f, 0.32f);
            }
            if (time < 0f) return;
            switch (material)
            {
                case EnemyData.ImpactMaterial.Spring: DrawBox(); break;
                case EnemyData.ImpactMaterial.Wood: DrawSoldier(); break;
                case EnemyData.ImpactMaterial.Cloth: DrawDoll(); break;
            }
        }

        private void DrawBox()
        {
            shadow.EntranceStrength = Mathf.Lerp(0.55f * Ease(0f, BoxDropStart),
                1f, Ease(BoxDropStart, BoxLand));
            if (time < BoxDropStart) return;

            if (time < BoxLand)
            {
                if (fromShadow)
                {
                    float rise = Ease(BoxDropStart, BoxLand);
                    Color color = Color.Lerp(new Color(0.28f, 0.19f, 0.30f, baseColor.a), baseColor, rise);
                    color.a *= Ease(BoxDropStart, BoxDropStart + 0.12f);
                    Pose(0f, -7f * (1f - rise), 1f, Mathf.Lerp(0.16f, 1f, rise), color);
                    return;
                }
                if (boxDropHeight == 0f)
                {
                    // 카메라 상단에서 진입하도록 첫 낙하 프레임에 높이를 정한다.
                    float top = camera != null && camera.orthographic
                        ? camera.transform.position.y + camera.orthographicSize : foot.position.y;
                    boxDropHeight = Mathf.Max(2.8f, top - foot.position.y + 0.45f);
                }
                float fall = Mathf.InverseLerp(BoxDropStart, BoxLand, time);
                Pose(boxDropHeight * (1f - fall * fall), Mathf.Lerp(-13f, 0f, fall), 1f, 1f, baseColor);
            }
            else if (time < BoxSettle)
            {
                float bounce = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(BoxLand, BoxSettle, time));
                float squeeze = 1f - Ease(BoxLand, BoxLand + 0.06f);
                Pose(0.17f * bounce, 5f * bounce, 1f + 0.12f * squeeze, 1f - 0.18f * squeeze, baseColor);
            }
            else if (ShowClosedBox)
            {
                float windup = Mathf.InverseLerp(BoxSettle, BoxOpen, time);
                Pose(0f, 8f * Mathf.Sin(2f * Mathf.PI * windup), 1f, 1f - 0.05f * windup, baseColor);
            }
            else
            {
                // 닫힌 상자 높이에서 머리가 스프링처럼 튀어나왔다가 제자리로 돌아온다.
                float pop = Mathf.InverseLerp(BoxOpen, BoxReady, time);
                float stretch = Mathf.Lerp(0.56f, 1f, Ease(BoxOpen, BoxOpen + 0.065f)) +
                    0.12f * Mathf.Sin(Mathf.PI * pop);
                Pose(0f, 0f, 1f, stretch, baseColor);
            }
        }

        private void DrawSoldier()
        {
            shadow.EntranceStrength = Ease(0f, 0.26f);
            float rise = Ease(0.12f, SoldierStep);
            float step = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(SoldierStep, SoldierReady, time));
            float ratchet = Mathf.Sin(rise * 3f * Mathf.PI) * (1f - rise);
            Color color = baseColor;
            color.a *= Ease(0.12f, 0.25f);
            Pose(0.06f * step, -10f * (1f - rise) + 5f * ratchet,
                1f + 0.06f * (1f - rise), Mathf.Lerp(0.43f, 1f, rise), color);
        }

        private void DrawDoll()
        {
            float shadowSpread = Ease(0f, 0.3f);
            shadow.EntranceStrength = Mathf.Lerp(0.85f * shadowSpread, 1f, Ease(0.3f, DollLand));
            float rise = Ease(0.16f, DollLand);
            float liftHead = Ease(DollLand, DollReady);
            Color color = Color.Lerp(new Color(0.24f, 0.2f, 0.3f, baseColor.a), baseColor, Ease(0.24f, 0.65f));
            color.a *= Ease(0.16f, 0.31f);
            Pose(0.045f * Mathf.Sin(Mathf.PI * liftHead), -8f * (1f - liftHead),
                1f, Mathf.Lerp(0.16f, 0.94f, rise) + 0.06f * liftHead, color);
        }

        private float Ease(float start, float end) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

        private void Pose(float lift, float tilt, float width, float height, Color color)
        {
            var visual = sprite.transform;
            visual.localPosition = basePosition + Vector3.up * lift;
            visual.localRotation = baseRotation * Quaternion.Euler(0f, 0f, tilt);
            visual.localScale = Vector3.Scale(baseScale, new Vector3(width, height, 1f));
            sprite.color = color;
        }

        public void Finish()
        {
            Pose(0f, 0f, 1f, 1f, baseColor);
            shadow.SpawnWarning = 0f;
            shadow.EntranceStrength = 1f;
        }
    }
}
