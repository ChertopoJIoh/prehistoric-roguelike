using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Level
{
    internal sealed class HealingMushroom : MonoBehaviour
    {
        private Health player;
        private int healing;
        private bool eaten;

        internal static void Spawn(Transform parent, Vector2 position, Health player, int healing)
        {
            var mushroom = new GameObject("Healing Mushroom");
            mushroom.transform.SetParent(parent, false);
            mushroom.transform.position = position;
            var trigger = mushroom.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.46f;
            var renderer = mushroom.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteArt.Load("Mushroom", SpriteFactory.Circle);
            renderer.sortingOrder = 1;

            var pickup = mushroom.AddComponent<HealingMushroom>();
            pickup.player = player;
            pickup.healing = healing;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (eaten || player.IsDead || player.Current >= player.Max || other.transform != player.transform)
                return;

            eaten = true;
            int restored = Mathf.Min(healing, player.Max - player.Current);
            player.Heal(restored);
            GameAudio.Play("Pickup");
            DamagePopups.Spawn(transform.position + Vector3.up, $"+{restored} HP", new Color(0.52f, 0.94f, 0.58f));
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
