using System;
using System.Collections.Generic;
using PrehistoricRoguelike.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PrehistoricRoguelike.Combat
{
    /// <summary>Снаряд с проверкой попаданий по всему пройденному отрезку.</summary>
    internal sealed class Projectile : MonoBehaviour
    {
        private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        private Vector2 direction;
        private Health owner;
        private Health target;
        private int damage;
        private float radius;
        private float speed;
        private float remaining;
        private Action<Vector2> onImpact;

        internal static void Spawn(Transform parent, Vector2 position, Vector2 heading, Health source,
            Health target, int damage, float radius, float speed, float range, Color color, Sprite appearance = null,
            Action<Vector2> onImpact = null)
        {
            var shot = new GameObject("Projectile");
            shot.transform.SetParent(parent, false);
            shot.transform.position = position;
            var visual = shot.AddComponent<SpriteRenderer>();
            bool stone = appearance == null;
            visual.sprite = stone ? SpriteArt.Load("Stone", SpriteFactory.Circle) : appearance;
            GameBootstrap.FitSprite(shot.transform, visual.sprite,
                new Vector2(radius * (stone ? 2f : 4f), radius * 2f));
            visual.flipX = heading.x < 0f;
            visual.color = color;
            visual.sortingOrder = 3;
            var projectile = shot.AddComponent<Projectile>();
            projectile.direction = heading.normalized;
            projectile.owner = source;
            projectile.target = target;
            projectile.damage = damage;
            projectile.radius = radius;
            projectile.speed = speed;
            projectile.remaining = range;
            projectile.onImpact = onImpact;
        }

        private void FixedUpdate()
        {
            float distance = Mathf.Min(remaining, speed * Time.fixedDeltaTime);
            var filter = new ContactFilter2D { useTriggers = false };
            Physics2D.CircleCast(transform.position, radius, direction, filter, hits, distance);

            float nearest = float.PositiveInfinity;
            Health victim = null;
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.distance >= nearest)
                    continue;

                Health health = hit.collider.GetComponentInParent<Health>();
                if (health != null && health != owner && !health.IsDead && (target == null || health == target))
                {
                    nearest = hit.distance;
                    victim = health;
                }
                else if (hit.collider is TilemapCollider2D)
                {
                    nearest = hit.distance;
                    victim = null;
                }
            }

            if (nearest < float.PositiveInfinity)
            {
                if (victim != null && victim.TakeDamage(damage))
                    DamagePopups.Spawn(victim.transform.position + Vector3.up, damage.ToString(), Color.white);
                onImpact?.Invoke((Vector2)transform.position + direction * Mathf.Max(0f, nearest - 0.06f));
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(direction * distance);
            remaining -= distance;
            if (remaining <= 0f)
            {
                onImpact?.Invoke(transform.position);
                Destroy(gameObject);
            }
        }
    }
}
