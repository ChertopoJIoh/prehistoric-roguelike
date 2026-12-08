using UnityEngine;

namespace PrehistoricRoguelike.Core
{
    /// <summary>Опасная зона (например, шипы): наносит урон и подбрасывает того, кто в нее попал.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : MonoBehaviour
    {
        [SerializeField] private int damage = 20;
        [SerializeField] private float knockUpVelocity = 12f;

        /// <summary>Настраивает урон и силу отбрасывания.</summary>
        public void Configure(int damageAmount, float knockUp)
        {
            damage = damageAmount;
            knockUpVelocity = knockUp;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            Health health = other.GetComponentInParent<Health>();
            if (health == null || !health.TakeDamage(damage))
                return;

            Rigidbody2D body = other.attachedRigidbody;
            if (body != null)
                body.linearVelocity = new Vector2(body.linearVelocity.x, knockUpVelocity);
        }
    }
}
