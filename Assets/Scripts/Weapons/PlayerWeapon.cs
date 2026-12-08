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
        private const float StrikeFrame = 0.44f;
        private static readonly Vector3 RestPosition = new Vector3(0.35f, -0.07f, 0f);

        private readonly List<Collider2D> hits = new List<Collider2D>();
        private readonly HashSet<Health> damagedThisSwing = new HashSet<Health>();

        private PlayerController controller;
        private PlayerAttributes attributes;
        private SpriteRenderer equippedRenderer;
        private float cooldownTimer;
        private Transform playerVisual;
        private float animationTime;
        private float animationDuration;
        private bool strikePending;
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

            UpdateAttackMotion();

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
            ResetAttackMotion();
            Current = weapon;
            cooldownTimer = 0f;
            UpdateWeaponVisual();
            WeaponChanged?.Invoke(weapon);
        }

        internal void SetWeaponVisual(Transform playerVisual)
        {
            this.playerVisual = playerVisual;
            var held = new GameObject("Equipped Weapon");
            held.transform.SetParent(playerVisual, false);
            held.transform.localPosition = RestPosition;
            equippedRenderer = held.AddComponent<SpriteRenderer>();
            equippedRenderer.sortingOrder = 3;
            UpdateWeaponVisual();
        }

        private void UpdateWeaponVisual()
        {
            if (equippedRenderer != null)
                equippedRenderer.sprite = Current != null ? Current.appearance : null;
        }

        private void TryAttack()
        {
            if (Current == null || cooldownTimer > 0f || animationDuration > 0f ||
                controller.IsRolling || controller.Health.IsDead || Time.timeScale == 0f)
                return;

            float speed = attributes.AttackSpeedMultiplier;
            cooldownTimer = Current.attackCooldown / speed;
            float duration = Current.ability == AbilityKind.PiercingDash ? 0.24f : 0.32f;
            BeginAttackMotion(duration / speed, true);
        }

        private void TryAbility()
        {
            if (Current == null || Current.ability == AbilityKind.None || AbilityRemaining > 0f || animationDuration > 0f ||
                controller.IsRolling || controller.Health.IsDead || Time.timeScale == 0f)
                return;

            abilityReadyAt[Current] = Time.time + Current.abilityCooldown * attributes.AbilityCooldownMultiplier;
            int damage = DamageCalculator.Compute(Current.abilityDamage, Current.intelligenceScaling,
                attributes.Get(AttributeType.Intelligence), 0f, 0);
            Vector2 origin = transform.position;
            Vector2 direction = Vector2.right * controller.Facing;
            BeginAttackMotion(0.33f, false);
            GameAudio.Play(Current.ability == AbilityKind.Fireball ? "Cast" : "Thrust");
            switch (Current.ability)
            {
                case AbilityKind.StunArea:
                    HitArea(origin, Vector2.zero, Current.abilityArea, damage, 0f, Current.stunDuration);
                    break;
                case AbilityKind.PiercingDash:
                    float distance = Dash(direction, Current.dashDistance);
                    Vector2 area = new Vector2(distance + Current.abilityArea.x, Current.abilityArea.y);
                    Vector2 center = direction * (distance + Current.abilityArea.x) * 0.5f;
                    HitArea(origin, center, area, damage, Current.knockback, 0f);
                    break;
                case AbilityKind.Fireball:
                    Projectile.Spawn(ProjectileParent != null ? ProjectileParent : transform.parent, origin, direction, controller.Health, null, damage,
                        Current.projectileRadius, Current.projectileSpeed, Current.projectileRange,
                        Color.white, SpriteArt.Load("Fire", SpriteFactory.Circle));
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

        private void BeginAttackMotion(float duration, bool applyDamageAtStrike)
        {
            animationDuration = duration;
            strikePending = applyDamageAtStrike;
            animationTime = applyDamageAtStrike ? 0f : duration * StrikeFrame;
            ApplyAttackPose(animationTime / animationDuration);
        }

        private void UpdateAttackMotion()
        {
            if (animationDuration <= 0f)
                return;

            if (controller.IsRolling || controller.Health.IsDead)
            {
                ResetAttackMotion();
                return;
            }

            animationTime += Time.deltaTime;
            float progress = Mathf.Clamp01(animationTime / animationDuration);
            ApplyAttackPose(progress);
            if (strikePending && progress >= StrikeFrame)
            {
                strikePending = false;
                GameAudio.Play(Current.ability == AbilityKind.PiercingDash ? "Thrust" : "Swing");
                var offset = new Vector2(controller.Facing * Current.hitboxOffset, 0.1f);
                HitArea(transform.position, offset, Current.hitboxSize, CurrentDamage, Current.knockback, 0f);
            }

            if (progress >= 1f)
                ResetAttackMotion();
        }

        private void ApplyAttackPose(float progress)
        {
            if (equippedRenderer == null)
                return;

            bool thrust = Current.ability == AbilityKind.PiercingDash;
            bool staff = Current.ability == AbilityKind.Fireball;
            var windup = new Vector3(thrust ? 0.1f : 0.18f, thrust ? -0.07f : 0.38f, 0f);
            var contact = new Vector3(thrust ? 0.95f : 0.67f, thrust ? -0.03f : 0.03f, 0f);
            float windupAngle = thrust ? 6f : staff ? 65f : 105f;
            float contactAngle = thrust ? -7f : staff ? -30f : -52f;
            const float windupEnd = 0.28f;

            Vector3 position;
            float angle;
            if (progress < windupEnd)
            {
                float t = Mathf.SmoothStep(0f, 1f, progress / windupEnd);
                position = Vector3.Lerp(RestPosition, windup, t);
                angle = Mathf.Lerp(0f, windupAngle, t);
            }
            else if (progress < StrikeFrame)
            {
                float t = Mathf.InverseLerp(windupEnd, StrikeFrame, progress);
                position = Vector3.Lerp(windup, contact, t);
                angle = Mathf.Lerp(windupAngle, contactAngle, t);
            }
            else
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(StrikeFrame, 1f, progress));
                position = Vector3.Lerp(contact, RestPosition, t);
                angle = Mathf.Lerp(contactAngle, 0f, t);
            }

            Transform held = equippedRenderer.transform;
            held.localPosition = position;
            held.localRotation = Quaternion.Euler(0f, 0f, angle);
            playerVisual.localRotation = Quaternion.Euler(0f, 0f,
                -controller.Facing * 12f * Mathf.Sin(progress * Mathf.PI));
        }

        private void ResetAttackMotion()
        {
            animationTime = 0f;
            animationDuration = 0f;
            strikePending = false;
            if (equippedRenderer != null)
            {
                equippedRenderer.transform.localPosition = RestPosition;
                equippedRenderer.transform.localRotation = Quaternion.identity;
                playerVisual.localRotation = Quaternion.identity;
            }
        }
    }
}
