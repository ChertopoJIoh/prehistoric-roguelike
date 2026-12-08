using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Enemies
{
    /// <summary>Противник с преследованием, предупреждением об атаке и оглушением.</summary>
    internal sealed class EnemyAgent : MonoBehaviour
    {
        private readonly TerrainSight sight = new TerrainSight();
        private EnemyData data;
        private Health player;
        private Health health;
        private Rigidbody2D body;
        private SpriteRenderer sprite;
        private float cooldown;
        private float windup;
        private float stun;
        private Vector2 attackDirection;

        internal static Health Spawn(Transform parent, Vector2 point, EnemyData config, Health player)
        {
            var enemy = new GameObject(config.displayName);
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = point + Vector2.up * Mathf.Max(0f, config.size.y / 2f - 0.8f);
            var agent = enemy.AddComponent<EnemyAgent>();
            agent.data = config;
            agent.player = player;
            agent.health = enemy.AddComponent<Health>();
            agent.health.SetMax(config.maxHealth, true);
            agent.body = enemy.AddComponent<Rigidbody2D>();
            agent.body.constraints = RigidbodyConstraints2D.FreezeRotation;
            agent.body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = enemy.AddComponent<BoxCollider2D>();
            collider.size = config.size;
            Physics2D.IgnoreCollision(collider, player.GetComponent<Collider2D>());
            var visual = new GameObject("Visual");
            visual.transform.SetParent(enemy.transform, false);
            agent.sprite = visual.AddComponent<SpriteRenderer>();
            agent.sprite.sprite = config.appearance != null ? config.appearance : SpriteFactory.Square;
            GameBootstrap.FitSprite(visual.transform, agent.sprite.sprite, config.size);
            agent.sprite.sortingOrder = 1;
            agent.sprite.color = config.appearance != null ? Color.white : config.color;
            enemy.AddComponent<XpReward>().Init(agent.health, config.xp);
            agent.health.Died += () =>
            {
                enemy.SetActive(false);
                if (config is not BossData)
                    Destroy(enemy);
            };
            return agent.health;
        }

        internal void Stun(float seconds)
        {
            stun = Mathf.Max(stun, seconds);
            windup = 0f;
            sprite.color = Color.cyan;
        }

        private void FixedUpdate()
        {
            if (player.IsDead)
                return;

            var boss = data as BossData;
            bool enraged = boss != null && (float)health.Current / health.Max <= boss.enragedThreshold;
            Color idleColor = enraged ? new Color(1f, 0.78f, 0.58f) :
                data.appearance != null ? Color.white : data.color;
            float dt = Time.fixedDeltaTime;
            cooldown -= dt;
            if (stun > 0f)
            {
                stun -= dt;
                Stop();
                return;
            }

            Vector2 origin = body.position;
            Vector2 destination = player.transform.position;
            Vector2 delta = destination - origin;
            if (Mathf.Abs(delta.x) > 0.05f && windup <= 0f)
                sprite.flipX = delta.x < 0f;
            float distance = delta.magnitude;
            if (windup > 0f)
            {
                Stop();
                windup -= dt;
                if (windup <= 0f)
                {
                    sprite.color = idleColor;
                    cooldown = data.attackCooldown * (enraged ? boss.enragedInterval : 1f);
                    Attack(origin, destination, enraged ? Mathf.RoundToInt(data.damage * boss.enragedDamage) : data.damage);
                }
                return;
            }

            sprite.color = idleColor;
            if (distance > data.detectionRange || !sight.CanReach(origin, destination))
            {
                Stop();
                return;
            }

            if (distance <= data.attackRange)
            {
                Stop();
                if (cooldown <= 0f)
                {
                    attackDirection = delta.normalized;
                    windup = Mathf.Max(dt, data.attackWindup);
                    sprite.color = Color.yellow;
                }
                return;
            }

            body.linearVelocity = new Vector2(Mathf.Sign(delta.x) * data.speed *
                (enraged ? boss.enragedSpeed : 1f), body.linearVelocity.y);
        }

        private void Stop() => body.linearVelocity = new Vector2(0f, body.linearVelocity.y);

        private void Attack(Vector2 origin, Vector2 destination, int damage)
        {
            if (data.projectileSpeed > 0f)
            {
                Projectile.Spawn(transform.parent, origin, attackDirection, health, player, damage,
                    data.projectileRadius, data.projectileSpeed, data.attackRange, data.color);
                return;
            }

            if (Vector2.Distance(origin, destination) <= data.attackRange &&
                Vector2.Dot(attackDirection, destination - origin) >= 0f &&
                sight.CanReach(origin, destination))
                player.TakeDamage(damage);
        }
    }
}
