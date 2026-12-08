using UnityEngine;

namespace PrehistoricRoguelike.Core
{
    /// <summary>Подсвечивает спрайт при получении урона и мигает во время неуязвимости.</summary>
    public class DamageFlash : MonoBehaviour
    {
        private const float FlashDuration = 0.12f;
        private static readonly Color FlashColor = new Color(1f, 0.25f, 0.25f);

        private SpriteRenderer target;
        private Health health;
        private Color baseColor;
        private float flashTimer;

        /// <summary>Настраивает компонент: какой спрайт подсвечивать и за чьим здоровьем следить.</summary>
        public void Init(SpriteRenderer renderer, Health healthToWatch)
        {
            target = renderer;
            baseColor = renderer.color;
            health = healthToWatch;
            health.Damaged += OnDamaged;
        }

        private void OnDestroy()
        {
            if (health != null)
                health.Damaged -= OnDamaged;
        }

        private void OnDamaged(int amount) => flashTimer = FlashDuration;

        private void LateUpdate()
        {
            if (target == null)
                return;

            Color color = baseColor;
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                color = FlashColor;
            }
            else if (health != null && health.IsDead)
            {
                color = baseColor * 0.4f;
                color.a = 1f;
            }

            if (health != null && health.IsInvulnerable && !health.IsDead)
                color.a = Mathf.PingPong(Time.time * 12f, 1f) > 0.5f ? 1f : 0.45f;

            target.color = color;
        }
    }
}
