using System;
using System.Collections;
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
        internal const int MaximumRank = 3;
        private const float DamagePerRank = 0.18f;
        private const float StrikeFrame = 0.44f;
        private static readonly Vector3 RestPosition = new Vector3(0.35f, -0.07f, 0f);

        private readonly List<Collider2D> hits = new List<Collider2D>();
        private readonly HashSet<Health> damagedThisSwing = new HashSet<Health>();

        private PlayerController controller;
        private PlayerAttributes attributes;
        private PlayerEvolution evolution;
        private SpriteRenderer equippedRenderer;
        private float cooldownTimer;
        private WeaponData[] allWeapons;
        private WeaponData[] availableWeapons;
        private readonly Dictionary<WeaponData, int> ranks = new Dictionary<WeaponData, int>();
        private int availableEra;
        private Transform playerVisual;
        private float animationTime;
        private float animationDuration;
        private bool strikePending;
        internal Transform ProjectileParent { get; set; }
        private Transform EffectParent => ProjectileParent != null ? ProjectileParent : transform.parent;
        private readonly TerrainSight sight = new TerrainSight();
        private readonly Dictionary<WeaponData, float> abilityReadyAt = new Dictionary<WeaponData, float>();

        /// <summary>Остаток перезарядки способности в секундах.</summary>
        public float AbilityRemaining => Current != null && abilityReadyAt.TryGetValue(Current, out float time)
            ? Mathf.Max(0f, time - Time.time) : 0f;

        /// <summary>Оружие, которое сейчас в руках.</summary>
        public WeaponData Current { get; private set; }
        /// <summary>Доступное оружие.</summary>
        public IReadOnlyList<WeaponData> Loadout => availableWeapons;
        /// <summary>Урон текущего оружия с учетом атрибутов.</summary>
        public int CurrentDamage => DamageFor(Current);
        internal int CurrentRank => RankOf(Current);
        internal string CurrentAbilityName => ActiveAbilityName(Current);
        internal string ActiveAbilityName(WeaponData weapon) =>
            weapon?.AbilityNameForStage(evolution?.StageIndex ?? 0) ?? "—";

        internal int RankOf(WeaponData weapon) => weapon != null && ranks.TryGetValue(weapon, out int rank) ? rank : 1;

        internal int DamageFor(WeaponData weapon) => weapon != null
            ? DamageCalculator.Compute(weapon, attributes, RankMultiplier(weapon)) : 0;

        private float RankMultiplier(WeaponData weapon) => 1f + (RankOf(weapon) - 1) * DamagePerRank;

        internal bool TryUpgrade(WeaponData weapon)
        {
            if (weapon == null || weapon.unlockEra > availableEra)
                return false;

            int rank = RankOf(weapon);
            if (rank >= MaximumRank || attributes.Get(weapon.primaryAttribute) < rank ||
                !attributes.TrySpendUpgradePoint())
                return false;

            ranks[weapon] = rank + 1;
            return true;
        }

        /// <summary>Сменилось оружие.</summary>
        public event Action<WeaponData> WeaponChanged;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            attributes = GetComponent<PlayerAttributes>();
            evolution = GetComponent<PlayerEvolution>();
            controller.AttackRequested += TryAttack;
            controller.AbilityRequested += TryAbility;

            allWeapons = WeaponLibrary.LoadStarterWeapons();
            SetEra(1);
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
                foreach (WeaponData weapon in Loadout)
                {
                    if (weapon.sortOrder >= 0 && weapon.sortOrder < 9 &&
                        Input.GetKeyDown(KeyCode.Alpha1 + weapon.sortOrder))
                        Equip(weapon);
                }

                int step = Input.GetKeyDown(KeyCode.Z) ? -1 : Input.GetKeyDown(KeyCode.X) ? 1 : 0;
                if (step != 0 && Loadout.Count > 0)
                {
                    int selected = Array.IndexOf(availableWeapons, Current);
                    Equip(Loadout[(selected + step + Loadout.Count) % Loadout.Count]);
                }
            }
        }

        internal void SetEra(int era)
        {
            ResetAttackMotion();
            availableEra = era;
            availableWeapons = Array.FindAll(allWeapons, weapon => weapon.unlockEra <= era);
            if (availableWeapons.Length > 0 && (Current == null || Current.unlockEra > era))
                Equip(Loadout[0]);
        }

        /// <summary>Берет оружие в руки.</summary>
        public void Equip(WeaponData weapon)
        {
            if (weapon == null || weapon == Current || weapon.unlockEra > availableEra)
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
            equippedRenderer.sortingOrder = 4;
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
            float duration = IsThrustWeapon ? 0.24f : 0.32f;
            BeginAttackMotion(duration / speed, true);
        }

        private void TryAbility()
        {
            if (Current == null || AbilityRemaining > 0f || animationDuration > 0f ||
                controller.IsRolling || controller.Health.IsDead || Time.timeScale == 0f)
                return;

            AbilityKind ability = Current.AbilityForStage(evolution?.StageIndex ?? 0);
            if (ability == AbilityKind.None)
                return;

            abilityReadyAt[Current] = Time.time + Current.abilityCooldown * attributes.AbilityCooldownMultiplier;
            int damage = DamageCalculator.Compute(Current.abilityDamage * RankMultiplier(Current), Current.intelligenceScaling,
                attributes.Get(AttributeType.Intelligence), 0f, 0);
            Vector2 origin = transform.position;
            Vector2 direction = Vector2.right * controller.Facing;
            BeginAttackMotion(0.33f, false);
            bool rangedAbility = ability is AbilityKind.Fireball or AbilityKind.Volley or AbilityKind.FanBurst or
                AbilityKind.Meteor or AbilityKind.BurstingOrb or AbilityKind.CometTrail or AbilityKind.RapidShot;
            GameAudio.Play(rangedAbility ? "Cast" : "Thrust");
            float radius = Mathf.Max(1.65f, Current.abilityArea.x * 0.5f);
            float stun = Current.stunDuration;
            switch (ability)
            {
                case AbilityKind.StunArea:
                    HitCircle(origin, origin, radius, damage, stun, new Color(0.94f, 0.64f, 0.37f, 0.8f));
                    break;
                case AbilityKind.GroundWave:
                    ForwardSweep(origin, direction, radius * 2.5f, damage, stun * 0.7f, Current.color);
                    break;
                case AbilityKind.SeismicRing:
                    HitCircle(origin, origin, radius * 1.24f, damage, stun * 1.2f,
                        new Color(1f, 0.62f, 0.33f, 0.86f));
                    break;
                case AbilityKind.LightningZone:
                    LightningStrike(origin, origin, radius, damage, stun);
                    break;
                case AbilityKind.LightningSweep:
                    Vector2 strikeCenter = ReachablePoint(origin, direction, radius * 0.95f);
                    LightningStrike(origin, strikeCenter, radius, damage, stun * 1.2f);
                    break;
                case AbilityKind.Thunderstorm:
                    StartCoroutine(Thunderstorm(EffectParent, origin, radius * 1.2f, damage, stun));
                    break;
                case AbilityKind.PiercingDash:
                    DashStrike(origin, direction, damage);
                    break;
                case AbilityKind.WindCutter:
                    ForwardSweep(origin, direction, radius * 3.2f, damage, 0f, Current.color);
                    break;
                case AbilityKind.DashVolley:
                    DashStrike(origin, direction, Mathf.RoundToInt(damage * 0.65f));
                    Fan(transform.position, direction, damage, 1, 0.36f);
                    break;
                case AbilityKind.Fireball:
                    LaunchAbilityProjectile(origin, direction, damage, "Fire");
                    break;
                case AbilityKind.Volley:
                    Fan(origin, direction, damage, 1, 0.55f);
                    break;
                case AbilityKind.FanBurst:
                    Fan(origin, direction, damage, 2, 0.43f);
                    break;
                case AbilityKind.FrostBlast:
                    Vector2 frostCenter = ReachablePoint(origin, direction, radius);
                    HitCircle(origin, frostCenter, radius, damage, stun * 1.35f,
                        new Color(0.59f, 0.92f, 1f, 0.9f));
                    break;
                case AbilityKind.Meteor:
                    Vector2 landing = ReachablePoint(origin, direction, radius * 1.8f);
                    StartCoroutine(Meteor(EffectParent, landing, radius * 1.2f, damage));
                    break;
                case AbilityKind.ShieldBash:
                    ForwardSweep(origin, direction, radius * 1.2f, damage, stun * 1.5f, Current.color,
                        Mathf.Max(8f, Current.knockback * 1.5f));
                    break;
                case AbilityKind.Aftershock:
                    HitCircle(origin, origin, radius, Mathf.RoundToInt(damage * 0.72f), stun * 0.6f, Current.color);
                    StartCoroutine(Aftershock(EffectParent, origin, radius, damage, Current.color));
                    break;
                case AbilityKind.Fissure:
                    StartCoroutine(TravelingBursts(EffectParent, origin, direction, radius, damage, Current.color, false));
                    break;
                case AbilityKind.Crosscut:
                    int cutDamage = Mathf.Max(1, Mathf.RoundToInt(damage * 0.7f));
                    ForwardSweep(origin, direction, radius * 2f, cutDamage, 0f, Current.color);
                    ForwardSweep(origin, -direction, radius * 2f, cutDamage, 0f, Current.color);
                    break;
                case AbilityKind.BackstepVolley:
                    Dash(-direction, Current.dashDistance * 0.75f);
                    Fan(transform.position, direction, damage, 1, 0.55f);
                    break;
                case AbilityKind.RapidShot:
                    StartCoroutine(RapidShot(EffectParent, Current, direction, damage));
                    break;
                case AbilityKind.RuneWard:
                    controller.Health.GrantInvulnerability(0.75f);
                    HitCircle(origin, origin, radius * 0.9f, Mathf.RoundToInt(damage * 0.72f), stun * 0.65f,
                        new Color(0.62f, 0.92f, 0.74f, 0.94f));
                    break;
                case AbilityKind.BurstingOrb:
                    LaunchBurstingOrb(origin, direction, damage, radius);
                    break;
                case AbilityKind.CometTrail:
                    StartCoroutine(TravelingBursts(EffectParent, origin, direction, radius, damage,
                        new Color(0.68f, 0.77f, 1f, 0.95f), true));
                    break;
            }
        }

        private void DashStrike(Vector2 origin, Vector2 direction, int damage)
        {
            float distance = Dash(direction, Current.dashDistance);
            var area = new Vector2(distance + Current.abilityArea.x, Current.abilityArea.y);
            Vector2 center = direction * area.x * 0.5f;
            HitArea(origin, center, area, damage, Current.knockback, 0f);
        }

        private void ForwardSweep(Vector2 origin, Vector2 direction, float length, int damage, float stun, Color color,
            float knockback = -1f)
        {
            Vector2 end = ReachablePoint(origin, direction, length);
            float reach = Vector2.Distance(origin, end);
            AbilityEffects.Sweep(EffectParent, origin, end, color);
            HitArea(origin, direction * reach * 0.5f, new Vector2(reach, Current.abilityArea.y),
                damage, knockback < 0f ? Current.knockback : knockback, stun, direction.x);
        }

        private Vector2 ReachablePoint(Vector2 origin, Vector2 direction, float distance)
        {
            float clear = sight.ClearDistance(origin, origin + direction * distance);
            return origin + direction * Mathf.Max(0f, clear - 0.08f);
        }

        private void Fan(Vector2 origin, Vector2 direction, int damage, int wings, float damageFactor)
        {
            int shotDamage = Mathf.Max(1, Mathf.RoundToInt(damage * damageFactor));
            for (int i = -wings; i <= wings; i++)
                LaunchAbilityProjectile(origin, new Vector2(direction.x, i * 0.16f), shotDamage, "Bolt");
        }

        private void LightningStrike(Vector2 sightOrigin, Vector2 center, float radius, int damage, float stun)
        {
            AbilityEffects.Bolt(EffectParent, center + Vector2.left * radius * 0.55f);
            AbilityEffects.Bolt(EffectParent, center + Vector2.right * radius * 0.55f);
            HitCircle(sightOrigin, center, radius, damage, stun, new Color(0.65f, 0.86f, 1f, 0.95f), true);
            GameAudio.Play("GuardianStrike", 0.62f);
        }

        private IEnumerator Thunderstorm(Transform room, Vector2 center, float radius, int damage, float stun)
        {
            int pulse = Mathf.Max(1, Mathf.RoundToInt(damage * 0.48f));
            var delay = new WaitForSeconds(0.32f);
            for (int i = 0; i < 3; i++)
            {
                if (room == null || room != EffectParent || !room.gameObject.activeInHierarchy || controller.Health.IsDead)
                    yield break;

                LightningStrike(center, center, radius, pulse, stun * 0.85f);
                yield return delay;
            }
        }

        private IEnumerator Meteor(Transform room, Vector2 center, float radius, int damage)
        {
            AbilityEffects.Ring(room, center, radius, new Color(1f, 0.46f, 0.27f, 0.65f), 0.42f);
            yield return new WaitForSeconds(0.42f);
            if (room != null && room == EffectParent && room.gameObject.activeInHierarchy && !controller.Health.IsDead)
            {
                AbilityEffects.Sweep(room, center + Vector2.up * 3.3f, center, new Color(1f, 0.64f, 0.30f));
                HitCircle(center, center, radius, Mathf.RoundToInt(damage * 1.2f), 0.45f,
                    new Color(1f, 0.64f, 0.30f, 0.94f));
                GameAudio.Play("GuardianStrike", 0.72f);
            }
        }

        private bool CanContinueAbility(Transform room) =>
            room != null && room == EffectParent && room.gameObject.activeInHierarchy && !controller.Health.IsDead;

        private IEnumerator Aftershock(Transform room, Vector2 origin, float radius, int damage, Color color)
        {
            yield return new WaitForSeconds(0.29f);
            if (CanContinueAbility(room))
                HitCircle(origin, origin, radius * 1.28f, Mathf.RoundToInt(damage * 0.55f), 0.25f, color);
        }

        private IEnumerator TravelingBursts(Transform room, Vector2 origin, Vector2 direction, float radius,
            int damage, Color color, bool comets)
        {
            var delay = new WaitForSeconds(comets ? 0.19f : 0.14f);
            float reach = Vector2.Distance(origin, ReachablePoint(origin, direction, radius * 3f));
            float step = radius * 0.95f;
            int pulse = Mathf.Max(1, Mathf.RoundToInt(damage * 0.57f));
            for (int i = 0; i < 3; i++)
            {
                if (!CanContinueAbility(room))
                    yield break;

                float distance = (i + 1) * step;
                if (i > 0 && distance > reach)
                    yield break;
                Vector2 center = origin + direction * Mathf.Min(distance, reach);
                Vector2 start = comets ? center + new Vector2(-direction.x * 0.55f, 2.8f) :
                    origin + direction * Mathf.Min(i * step, reach);
                AbilityEffects.Sweep(room, start, center, color);
                HitCircle(origin, center, radius * (comets ? 0.6f : 0.7f), pulse, comets ? 0f : 0.32f, color);
                yield return delay;
            }
        }

        private IEnumerator RapidShot(Transform room, WeaponData weapon, Vector2 direction, int damage)
        {
            var delay = new WaitForSeconds(0.13f);
            for (int i = 0; i < 3; i++)
            {
                if (!CanContinueAbility(room))
                    yield break;

                LaunchAbilityProjectile(transform.position, direction, Mathf.Max(1, Mathf.RoundToInt(damage * 0.51f)),
                    "Bolt", weapon);
                yield return delay;
            }
        }

        private void LaunchBurstingOrb(Vector2 origin, Vector2 direction, int damage, float radius)
        {
            Transform room = EffectParent;
            Color color = Current.color;
            Sprite appearance = Current.abilityProjectileAppearance ?? SpriteArt.Load("Fire", SpriteFactory.Circle);
            Projectile.Spawn(room, origin, direction, controller.Health, null,
                Mathf.Max(1, Mathf.RoundToInt(damage * 0.45f)), Current.projectileRadius * 1.7f,
                Current.projectileSpeed * 0.62f, Current.projectileRange, color, appearance,
                point =>
                {
                    if (CanContinueAbility(room))
                        HitCircle(point, point, radius * 0.8f, Mathf.RoundToInt(damage * 0.8f), 0.2f, color);
                });
        }

        private void LaunchAbilityProjectile(Vector2 origin, Vector2 direction, int damage, string fallback,
            WeaponData weapon = null)
        {
            weapon ??= Current;
            Sprite appearance = weapon.abilityProjectileAppearance != null
                ? weapon.abilityProjectileAppearance : SpriteArt.Load(fallback, SpriteFactory.Circle);
            Projectile.Spawn(EffectParent, origin, direction, controller.Health, null, damage,
                weapon.projectileRadius, weapon.projectileSpeed, weapon.projectileRange, Color.white, appearance);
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

        private void HitArea(Vector2 origin, Vector2 offset, Vector2 size, int damage, float knockback, float stun,
            float? knockDirection = null)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.OverlapBox(origin + offset, size, 0f, filter, hits);
            ApplyHits(count, origin, damage, knockback, stun, false, knockDirection ?? controller.Facing);
        }

        private void HitCircle(Vector2 sightOrigin, Vector2 center, float radius, int damage, float stun,
            Color color, bool lightning = false)
        {
            AbilityEffects.Ring(EffectParent, center, radius, color);
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.OverlapCircle(center, radius, filter, hits);
            ApplyHits(count, sightOrigin, damage, 0f, stun, lightning, controller.Facing);
        }

        private void ApplyHits(int count, Vector2 origin, int damage, float knockback, float stun, bool lightning,
            float knockDirection)
        {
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
                if (lightning)
                    AbilityEffects.Bolt(EffectParent, targetCenter);
                if (stun > 0f && !targetHealth.IsDead && targetHealth.TryGetComponent(out EnemyAgent enemy))
                    enemy.Stun(stun);

                Rigidbody2D body = target.attachedRigidbody;
                if (!targetHealth.IsDead && knockback > 0f && body != null && body.bodyType == RigidbodyType2D.Dynamic)
                    body.linearVelocity = new Vector2(knockDirection * knockback, 3f);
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
                PerformBasicAttack();
            }

            if (progress >= 1f)
                ResetAttackMotion();
        }

        private void PerformBasicAttack()
        {
            Vector2 origin = transform.position;
            Vector2 direction = Vector2.right * controller.Facing;
            if (Current.attackProjectileSpeed > 0f)
            {
                GameAudio.Play("Cast", 0.48f);
                Projectile.Spawn(ProjectileParent != null ? ProjectileParent : transform.parent,
                    origin + Vector2.up * 0.12f, direction, controller.Health, null, CurrentDamage,
                    Current.attackProjectileRadius, Current.attackProjectileSpeed, Current.attackProjectileRange,
                    Current.color, Current.attackProjectileAppearance != null ? Current.attackProjectileAppearance :
                        SpriteArt.Load("Bolt", SpriteFactory.Circle));
                return;
            }

            GameAudio.Play(IsThrustWeapon ? "Thrust" : "Swing");
            var offset = new Vector2(direction.x * Current.hitboxOffset, 0.1f);
            HitArea(origin, offset, Current.hitboxSize, CurrentDamage, Current.knockback, 0f);
        }

        private bool IsThrustWeapon => Current.primaryAttribute == AttributeType.Agility && Current.attackProjectileSpeed <= 0f;

        private void ApplyAttackPose(float progress)
        {
            if (equippedRenderer == null)
                return;

            bool thrust = IsThrustWeapon;
            bool staff = Current.attackProjectileSpeed > 0f;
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
