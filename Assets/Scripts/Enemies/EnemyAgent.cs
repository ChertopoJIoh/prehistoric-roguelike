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
        private int attackDamage;
        private float windup;
        private float stun;
        private Vector2 attackDirection;
        private Vector2 bossArena;
        private bool chargeAttack;
        private bool chargeHit;
        private bool playerEnteredArena;
        private float chargeTimer;
        private float specialCooldown;
        private bool specialAttack;

        internal static Health Spawn(Transform parent, Vector2 point, EnemyData config, Health player,
            float healthMultiplier = 1f, float damageMultiplier = 1f, float xpMultiplier = 1f,
            Vector2 bossArena = default)
        {
            var enemy = new GameObject(config.displayName);
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = point + Vector2.up * Mathf.Max(0f, config.size.y / 2f - 0.8f);
            var agent = enemy.AddComponent<EnemyAgent>();
            agent.data = config;
            agent.bossArena = bossArena;
            agent.player = player;
            agent.health = enemy.AddComponent<Health>();
            agent.health.SetMax(Mathf.RoundToInt(config.maxHealth * healthMultiplier), true);
            agent.attackDamage = Mathf.RoundToInt(config.damage * damageMultiplier);
            agent.health.Damaged += _ => GameAudio.Play("Impact", 0.65f);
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
            enemy.AddComponent<XpReward>().Init(agent.health, Mathf.RoundToInt(config.xp * xpMultiplier));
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
            chargeTimer = 0f;
            sprite.color = Color.cyan;
        }

        private void FixedUpdate()
        {
            if (player.IsDead)
                return;

            float dt = Time.fixedDeltaTime;
            Color idleColor = data.appearance != null ? Color.white : data.color;
            cooldown -= dt;
            specialCooldown -= dt;
            if (stun > 0f)
            {
                stun -= dt;
                Stop();
                return;
            }

            Vector2 origin = body.position;
            Vector2 destination = player.transform.position;
            Vector2 delta = destination - origin;
            if (data is BossData boss)
            {
                UpdateBoss(boss, origin, destination, dt);
                return;
            }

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
                    cooldown = data.attackCooldown;
                    Attack(origin, destination, attackDamage);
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

            body.linearVelocity = new Vector2(Mathf.Sign(delta.x) * data.speed, body.linearVelocity.y);
        }

        private void UpdateBoss(BossData boss, Vector2 origin, Vector2 target, float dt)
        {
            playerEnteredArena |= target.x >= bossArena.x && target.x < bossArena.y;
            if (!playerEnteredArena)
            {
                Stop();
                return;
            }

            bool enraged = (float)health.Current / health.Max <= boss.enragedThreshold;
            float speedFactor = enraged ? boss.enragedSpeed : 1f;
            float recovery = boss.attackCooldown * (enraged ? boss.enragedInterval : 1f);
            int damage = enraged ? Mathf.RoundToInt(attackDamage * boss.enragedDamage) : attackDamage;
            Vector2 delta = target - origin;
            float distance = Mathf.Abs(delta.x);

            if (chargeTimer > 0f)
            {
                chargeTimer -= dt;
                sprite.color = new Color(1f, 0.50f, 0.32f);
                float horizontal = BossVelocity(origin.x, attackDirection.x * boss.chargeSpeed * speedFactor, dt);
                float nextX = origin.x + horizontal * dt;
                float reach = boss.size.x * 0.5f + 0.42f;
                bool withinSweep = target.x >= Mathf.Min(origin.x, nextX) - reach &&
                    target.x <= Mathf.Max(origin.x, nextX) + reach;
                if (!chargeHit && withinSweep && Mathf.Abs(delta.y) <= boss.attackHeight && sight.CanReach(origin, target))
                {
                    chargeHit = true;
                    player.TakeDamage(damage);
                }

                if (chargeTimer <= 0f || Mathf.Abs(horizontal) < 0.05f)
                {
                    chargeTimer = 0f;
                    cooldown = recovery;
                    Stop();
                }
                else
                    body.linearVelocity = new Vector2(horizontal, body.linearVelocity.y);
                return;
            }

            if (windup > 0f)
            {
                Stop();
                windup -= dt;
                if (windup > 0f)
                    return;

                GameAudio.Play("GuardianStrike");
                if (specialAttack)
                {
                    cooldown = recovery;
                    specialCooldown = boss.specialCooldown * (enraged ? boss.enragedInterval : 1f);
                    LaunchBossSpecial(boss, origin, damage, enraged);
                }
                else if (chargeAttack)
                {
                    chargeTimer = boss.chargeDuration;
                    chargeHit = false;
                }
                else
                {
                    cooldown = recovery;
                    if (distance <= boss.attackRange && Mathf.Abs(delta.y) <= boss.attackHeight &&
                        sight.CanReach(origin, target))
                        player.TakeDamage(damage);
                }
                return;
            }

            sprite.color = enraged ? new Color(1f, 0.78f, 0.58f) : Color.white;
            if (distance > 0.05f)
                sprite.flipX = delta.x < 0f;

            bool canReach = sight.CanReach(origin, target);
            if (boss.special != BossSpecial.None && cooldown <= 0f && specialCooldown <= 0f &&
                distance <= boss.specialRange && canReach)
            {
                specialAttack = true;
                attackDirection = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.right;
                windup = boss.specialWindup;
                sprite.color = new Color(0.87f, 0.51f, 1f);
                Stop();
                GameAudio.Play("GuardianCue");
                return;
            }

            bool inMelee = distance <= boss.attackRange && Mathf.Abs(delta.y) <= boss.attackHeight;
            if (cooldown <= 0f && distance <= boss.chargeRange && canReach)
            {
                specialAttack = false;
                chargeAttack = !inMelee && distance > boss.attackRange;
                attackDirection = Vector2.right * Mathf.Sign(delta.x);
                windup = Mathf.Max(dt, boss.attackWindup * (enraged ? 0.78f : 1f));
                sprite.color = chargeAttack ? new Color(1f, 0.58f, 0.26f) : new Color(1f, 0.88f, 0.39f);
                Stop();
                GameAudio.Play("GuardianCue");
                return;
            }

            float velocity = distance > boss.attackRange * 0.55f
                ? BossVelocity(origin.x, Mathf.Sign(delta.x) * boss.speed * speedFactor, dt) : 0f;
            body.linearVelocity = new Vector2(velocity, body.linearVelocity.y);
        }

        private void LaunchBossSpecial(BossData boss, Vector2 origin, int damage, bool enraged)
        {
            if (boss.special == BossSpecial.GroundWaves)
            {
                float floor = origin.y - boss.size.y * 0.5f;
                Vector2 start = new Vector2(origin.x, floor + boss.projectileRadius + 0.12f);
                LaunchBossShot(boss, start, Vector2.left, damage);
                LaunchBossShot(boss, start, Vector2.right, damage);
                return;
            }

            int wings = enraged ? 2 : 1;
            for (int i = -wings; i <= wings; i++)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, i * 13f) * attackDirection;
                LaunchBossShot(boss, origin, direction, Mathf.RoundToInt(damage * 0.72f));
            }
        }

        private void LaunchBossShot(BossData boss, Vector2 from, Vector2 heading, int damage)
        {
            Projectile.Spawn(transform.parent, from, heading, health, player, damage, boss.projectileRadius,
                boss.projectileSpeed, boss.specialRange, Color.white, boss.specialAppearance);
        }

        private float BossVelocity(float x, float velocity, float dt)
        {
            float halfWidth = data.size.x * 0.5f;
            float minX = bossArena.x + halfWidth;
            float maxX = bossArena.y - 1f - halfWidth;
            return (Mathf.Clamp(x + velocity * dt, minX, maxX) - x) / dt;
        }

        private void Stop() => body.linearVelocity = new Vector2(0f, body.linearVelocity.y);

        private void Attack(Vector2 origin, Vector2 destination, int damage)
        {
            if (data.projectileSpeed > 0f)
            {
                GameAudio.Play("EnemyShot", 0.7f);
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
