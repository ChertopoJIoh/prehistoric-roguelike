using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Enemies
{
    /// <summary>Тренировочное чучело: получает урон, дает опыт и возрождается через несколько секунд.</summary>
    [RequireComponent(typeof(Health))]
    public class TrainingDummy : MonoBehaviour
    {
        private const float RespawnDelay = 3f;
        private static readonly Color DummyColor = new Color(0.65f, 0.55f, 0.3f);

        private Health health;
        private SpriteRenderer bodyRenderer;
        private Collider2D bodyCollider;
        private float respawnTimer;

        /// <summary>Создает чучело в точке position.</summary>
        public static TrainingDummy Create(Transform parent, Vector2 position, int maxHealth, int xp)
        {
            var go = new GameObject("TrainingDummy");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;

            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.9f, 1.8f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.9f, 1.8f, 1f);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFactory.Square;
            renderer.color = DummyColor;

            var health = go.AddComponent<Health>();
            health.SetMax(maxHealth, true);

            var dummy = go.AddComponent<TrainingDummy>();
            dummy.bodyRenderer = renderer;
            dummy.bodyCollider = collider;

            go.AddComponent<DamageFlash>().Init(renderer, health);
            go.AddComponent<XpReward>().Init(health, xp);
            return dummy;
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (health != null)
                health.Died -= OnDied;
        }

        private void Update()
        {
            if (respawnTimer <= 0f)
                return;

            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
            {
                health.Revive();
                bodyRenderer.enabled = true;
                bodyCollider.enabled = true;
            }
        }

        private void OnDied()
        {
            bodyRenderer.enabled = false;
            bodyCollider.enabled = false;
            respawnTimer = RespawnDelay;
        }
    }
}
