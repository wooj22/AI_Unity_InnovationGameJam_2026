using UnityEngine;
using UnityEngine.UI;

namespace NightmareTeddy.UI
{
    /// <summary>Connect Show, SetHealth, FlashPhase, and Hide to the boss lifecycle events.</summary>
    public sealed class BossHealthBar
    {
        private readonly GameObject root;
        private readonly Text name;
        private readonly Image frame;
        private readonly Image health;
        private readonly Image trail;
        private readonly Color frameColor;
        private float trailStart;
        private float trailFrom;
        private float flashUntil;
        private float phaseLabelUntil;
        private string bossName;

        internal BossHealthBar(GameObject root, Text name, Image frame, Image health, Image trail)
        {
            this.root = root;
            this.name = name;
            this.frame = frame;
            this.health = health;
            this.trail = trail;
            frameColor = frame.color;
            Hide();
        }

        public void Show(string bossName)
        {
            this.bossName = bossName;
            name.text = bossName;
            health.fillAmount = trail.fillAmount = 1f;
            flashUntil = 0f;
            phaseLabelUntil = 0f;
            frame.color = frameColor;
            root.SetActive(true);
        }

        public void SetHealth(float current, float max)
        {
            float ratio = max > 0 ? Mathf.Clamp01(current / max) : 0f;
            if (ratio < health.fillAmount)
            {
                trailFrom = trail.fillAmount;
                trailStart = Time.unscaledTime + 0.4f;
            }
            else
            {
                trail.fillAmount = ratio;
            }
            health.fillAmount = ratio;
        }

        public void FlashPhase(int phase, float labelDuration)
        {
            name.text = $"페이즈 {phase}";
            flashUntil = Time.unscaledTime + 0.45f;
            phaseLabelUntil = Time.unscaledTime + labelDuration;
        }

        public void Hide() => root.SetActive(false);

        internal void Tick(float time)
        {
            if (!root.activeSelf) return;
            if (phaseLabelUntil > 0f && time >= phaseLabelUntil)
            {
                name.text = bossName;
                phaseLabelUntil = 0f;
            }
            if (trail.fillAmount > health.fillAmount)
                trail.fillAmount = Mathf.Lerp(trailFrom, health.fillAmount, (time - trailStart) / 0.3f);
            frame.color = time < flashUntil && Mathf.Repeat(flashUntil - time, 0.15f) > 0.075f
                ? new Color32(255, 105, 105, 255)
                : frameColor;
        }
    }
}
