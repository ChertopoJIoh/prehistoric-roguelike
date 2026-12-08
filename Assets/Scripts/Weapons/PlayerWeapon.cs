using System;
using System.Collections.Generic;
using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using PrehistoricRoguelike.Enemies;
using PrehistoricRoguelike.Player;
using UnityEngine;

namespace PrehistoricRoguelike.Weapons
{
    /// <summary>Оружие игрока: атака по зоне перед персонажем с уроном от атрибутов.</summary>
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(PlayerAttributes))]
    public class PlayerWeapon : MonoBehaviour
    {
        private const float SwingVisibleTime = 0.1f;

        private readonly List<Collider2D> hits = new List<Collider2D>();
        private readonly HashSet<Health> damagedThisSwing = new HashSet<Health>();

        private PlayerController controller;
        private PlayerAttributes attributes;
        private SpriteRenderer swingRenderer;
        private float cooldownTimer;
        private float swingTimer;
        internal Transform ProjectileParent { get; set; }
        private readonly TerrainSight sight = new TerrainSight();
        private readonly Dictionary<WeaponData, float> abilityReadyAt = new Dictionary<WeaponData, float>();

        /// <summary>Остаток перезарядки способности в секундах.</summary>
        public float AbilityRemaining => Current != null && abilityReadyAt.TryGetValue(Current, out float time)
            ? Mathf.Max(0f, time - Time.time) : 0f;

        /// <summary>Оружие, которое сейчас в руках.</summary>
        public WeaponData Current { get; private set; }
        /// <summary>Доступное оружие.</summary>
        public IReadOnlyList<WeaponData> Loadout { get; private set; }
        /// <summary>Урон текущего оружия с учетом атрибутов.</summary>
        public int CurrentDamage => Current != null ? DamageCalculator.Compute(Current, attributes) : 0;

        /// <summary>Сменилось оружие.</summary>
        public event Action<WeaponData> WeaponChanged;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            attributes = GetComponent<PlayerAttributes>();
            controller.AttackRequested += TryAttack;
            controller.AbilityRequested += TryAbility;

            CreateSwingVisual();
            Loadout = WeaponLibrary.LoadStarterWeapons();
            if (Loadout.Count > 0)
                Equip(Loadout[0]);
        }

        private void OnDestroy()
        {
            if (controller == null)
                return;
            controller.AttackRequested -= TryAttack;
            controller.AbilityRequested -= TryAbility;
        }

        private void Update()
        {
            if (cooldownTimer > 0f)
                cooldownTimer -= Time.deltaTime;

            if (swingTimer > 0f)
            {
                swingTimer -= Time.deltaTime;
                if (swingTimer <= 0f)
                    swingRenderer.enabled = false;
            }

            if (Time.timeScale > 0f && !controller.Health.IsDead)
            {
                for (int i = 0; i < Loadout.Count && i < 9; i++)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                        Equip(Loadout[i]);
                }
            }
        }

        /// <summary>Берет оружие в руки.</summary>
        public void Equip(WeaponData weapon)
        {
            if (weapon == null || weapon == Current)
                return;
            Current = weapon;
            cooldownTimer = 0f;
            WeaponChanged?.Invoke(weapon);
        }

        private void TryAttack()
        {
            if (Current == null || cooldownTimer > 0f || controller.IsRolling || controller.Health.IsDead)
                return;

            cooldownTimer = Current.attackCooldown / attributes.AttackSpeedMultiplier;
            var offset = new Vector2(controller.Facing * Current.hitboxOffset, 0.1f);
            ShowSwing(offset, Current.hitboxSize);
            HitArea(transform.position, offset, Current.hitboxSize, CurrentDamage, Current.knockback, 0f);
        }

        private void TryAbility()
        {
            if (Current == null || Current.ability == AbilityKind.None || AbilityRemaining > 0f ||
                controller.IsRolling || controller.Health.IsDead || Time.timeScale == 0f)
                return;

            abilityReadyAt[Current] = Time.time + Current.abilityCooldown * attributes.AbilityCooldownMultiplier;
            int damage = DamageCalculator.Compute(Current.abilityDamage, Current.intelligenceScaling,
                attributes.Get(AttributeType.Intelligence), 0f, 0);
            Vector2 origin = transform.position;
            Vector2 direction = Vector2.right * controller.Facing;
            switch (Current.ability)
            {
                case AbilityKind.StunArea:
                    ShowSwing(Vector2.zero, Current.abilityArea);
                    HitArea(origin, Vector2.zero, Current.abilityArea, damage, 0f, Current.stunDuration);
                    break;
                case AbilityKind.PiercingDash:
                    float distance = Dash(direction, Current.dashDistance);
                    Vector2 area = new Vector2(distance + Current.abilityArea.x, Current.abilityArea.y);
                    Vector2 center = direction * (distance + Current.abilityArea.x) * 0.5f;
                    ShowSwing(center - direction * distance, area);
                    HitArea(origin, center, area, damage, Current.knockback, 0f);
                    break;
                case AbilityKind.Fireball:
                    Projectile.Spawn(ProjectileParent != null ? ProjectileParent : transform.parent, origin, direction, controller.Health, null, damage,
                        Current.projectileRadius, Current.projectileSpeed, Current.projectileRange,
                        new Color(1f, 0.43f, 0.12f));
                    break;
            }
        }

        private float Dash(Vector2 direction, float desiredDistance)
        {
            var capsule = GetComponent<CapsuleCollider2D>();
            var filter = new ContactFilter2D { useTriggers = false };
            var obstacles = new List<RaycastHit2D>();
            capsule.Cast(direction, filter, obstacles, desiredDistance);
            float distance = desiredDistance;
            foreach (RaycastHit2D hit in obstacles)
                if (hit.collider is UnityEngine.Tilemaps.TilemapCollider2D && Vector2.Dot(hit.normal, direction) < -0.5f)
                    distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - 0.03f));
            var body = GetComponent<Rigidbody2D>();
            body.position += direction * distance;
            transform.position = body.position;
            Physics2D.SyncTransforms();
            return distance;
        }

        private void HitArea(Vector2 origin, Vector2 offset, Vector2 size, int damage, float knockback, float stun)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.OverlapBox(origin + offset, size, 0f, filter, hits);
            damagedThisSwing.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider2D target = hits[i];
                if (target.transform.IsChildOf(transform))
                    continue;

                Health targetHealth = target.GetComponentInParent<Health>();
                if (targetHealth == null || targetHealth == controller.Health || !damagedThisSwing.Add(targetHealth))
                    continue;

                Vector3 targetCenter = target.bounds.center;
                if (!sight.CanReach(origin, targetCenter) || !targetHealth.TakeDamage(damage))
                    continue;

                DamagePopups.Spawn(targetCenter + Vector3.up * 0.8f, damage.ToString(), Color.white);
                if (stun > 0f && !targetHealth.IsDead && targetHealth.TryGetComponent(out EnemyAgent enemy))
                    enemy.Stun(stun);

                Rigidbody2D body = target.attachedRigidbody;
                if (!targetHealth.IsDead && knockback > 0f && body != null && body.bodyType == RigidbodyType2D.Dynamic)
                    body.linearVelocity = new Vector2(controller.Facing * knockback, 3f);
            }
        }

        private void CreateSwingVisual()
        {
            var swing = new GameObject("Swing");
            swing.transform.SetParent(transform, false);
            swingRenderer = swing.AddComponent<SpriteRenderer>();
            swingRenderer.sprite = SpriteFactory.Square;
            swingRenderer.sortingOrder = 2;
            swingRenderer.enabled = false;
        }

        private void ShowSwing(Vector2 localCenter, Vector2 size)
        {
            Transform swing = swingRenderer.transform;
            swing.localPosition = localCenter;
            swing.localScale = new Vector3(size.x, size.y, 1f);
            Color color = Current.color;
            color.a = 0.5f;
            swingRenderer.color = color;
            swingRenderer.enabled = true;
            swingTimer = SwingVisibleTime;
        }
    }
}
