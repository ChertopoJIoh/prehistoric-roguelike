using System;
using System.Collections.Generic;
using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Player
{
    /// <summary>Управление персонажем: бег, прыжок с переменной высотой, перекат с неуязвимостью.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    public class PlayerController : MonoBehaviour
    {
        private readonly PlayerInputReader input = new PlayerInputReader();
        private readonly List<Collider2D> groundHits = new List<Collider2D>();

        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private Health health;
        private Transform visual;

        private float coyoteTimer;
        private float jumpBufferTimer;
        private float rollTimer;
        private float rollCooldownTimer;

        /// <summary>Параметры персонажа.</summary>
        public PlayerStats Stats { get; private set; }
        /// <summary>Здоровье персонажа.</summary>
        public Health Health => health;
        /// <summary>Направление взгляда: 1 вправо, -1 влево.</summary>
        public int Facing { get; private set; } = 1;
        /// <summary>Стоит ли персонаж на земле.</summary>
        public bool IsGrounded { get; private set; }
        /// <summary>Выполняется ли перекат.</summary>
        public bool IsRolling => rollTimer > 0f;
        /// <summary>Ввод игрока за текущий кадр (для других систем, например оружия).</summary>
        public PlayerInputReader InputState => input;
        /// <summary>Множитель скорости переката (растет от ловкости).</summary>
        public float RollSpeedMultiplier { get; set; } = 1f;

        /// <summary>Игрок нажал атаку.</summary>
        public event Action AttackRequested;
        /// <summary>Игрок нажал особую способность.</summary>
        public event Action AbilityRequested;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            health = GetComponent<Health>();

            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            Init(PlayerStats.LoadOrDefault());
            health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (health != null)
                health.Died -= OnDied;
        }

        /// <summary>Применяет параметры персонажа.</summary>
        public void Init(PlayerStats stats)
        {
            Stats = stats;
            body.gravityScale = stats.gravityScale;
            health.SetMax(stats.maxHealth, true);
            health.HurtInvulnerability = stats.hurtInvulnerability;
        }

        /// <summary>Задает объект с визуалом, который разворачивается по направлению взгляда.</summary>
        public void SetVisual(Transform visualRoot) => visual = visualRoot;

        /// <summary>Переносит игрока к началу комнаты и сбрасывает инерцию.</summary>
        public void Teleport(Vector2 position)
        {
            body.position = position;
            transform.position = position;
            body.linearVelocity = Vector2.zero;
            if (IsRolling)
                EndRoll();
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            Physics2D.SyncTransforms();
        }

        private void Update()
        {
            if (health.IsDead || Time.timeScale == 0f)
                return;

            input.Read();

            if (jumpBufferTimer > 0f) jumpBufferTimer -= Time.deltaTime;
            if (rollCooldownTimer > 0f) rollCooldownTimer -= Time.deltaTime;

            if (input.JumpPressed)
                jumpBufferTimer = Stats.jumpBufferTime;

            if (input.JumpReleased && !IsRolling && body.linearVelocity.y > 0f)
                body.linearVelocity = new Vector2(body.linearVelocity.x, body.linearVelocity.y * Stats.jumpCutMultiplier);

            if (!IsRolling && input.Horizontal != 0f)
                Facing = input.Horizontal > 0f ? 1 : -1;

            if (input.RollPressed && !IsRolling && rollCooldownTimer <= 0f)
                StartRoll();

            if (input.AttackPressed)
                AttackRequested?.Invoke();
            if (input.AbilityPressed)
                AbilityRequested?.Invoke();

            if (visual != null)
            {
                Vector3 scale = visual.localScale;
                scale.x = Mathf.Abs(scale.x) * Facing;
                visual.localScale = scale;
            }
        }

        private void FixedUpdate()
        {
            if (health.IsDead)
                return;

            float dt = Time.fixedDeltaTime;
            IsGrounded = CheckGrounded();
            coyoteTimer = IsGrounded ? Stats.coyoteTime : coyoteTimer - dt;

            Vector2 velocity = body.linearVelocity;

            if (IsRolling)
            {
                rollTimer -= dt;
                velocity.x = Facing * Stats.rollSpeed * RollSpeedMultiplier;
                if (rollTimer <= 0f)
                    EndRoll();
            }
            else
            {
                float target = input.Horizontal * Stats.moveSpeed;
                float acceleration = IsGrounded ? Stats.groundAcceleration : Stats.airAcceleration;
                velocity.x = Mathf.MoveTowards(velocity.x, target, acceleration * dt);
            }

            if (jumpBufferTimer > 0f && coyoteTimer > 0f && !IsRolling)
            {
                velocity.y = Stats.jumpVelocity;
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
            }

            body.gravityScale = velocity.y < 0f ? Stats.gravityScale * Stats.fallGravityMultiplier : Stats.gravityScale;
            velocity.y = Mathf.Max(velocity.y, -Stats.maxFallSpeed);
            body.linearVelocity = velocity;
        }

        private void StartRoll()
        {
            rollTimer = Stats.rollDuration;
            rollCooldownTimer = Stats.rollCooldown;
            health.PushInvulnerable();
            GameAudio.Play("Roll", 0.65f);
        }

        private void EndRoll()
        {
            rollTimer = 0f;
            health.PopInvulnerable();
        }

        private bool CheckGrounded()
        {
            Bounds bounds = bodyCollider.bounds;
            var center = new Vector2(bounds.center.x, bounds.min.y - 0.05f);
            var size = new Vector2(bounds.size.x * 0.9f, 0.1f);

            var filter = new ContactFilter2D();
            filter.useTriggers = false;

            int count = Physics2D.OverlapBox(center, size, 0f, filter, groundHits);
            for (int i = 0; i < count; i++)
            {
                if (groundHits[i] != bodyCollider && groundHits[i].attachedRigidbody == null)
                    return true;
            }
            return false;
        }

        private void OnDied()
        {
            if (IsRolling)
                EndRoll();
            body.linearVelocity = Vector2.zero;
        }
    }
}
