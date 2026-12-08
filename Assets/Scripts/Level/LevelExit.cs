using System;
using UnityEngine;

namespace PrehistoricRoguelike.Level
{
    /// <summary>Переход между эпохами после гибели босса.</summary>
    internal sealed class LevelExit : MonoBehaviour
    {
        private Collider2D trigger;
        private SpriteRenderer marker;
        private Transform player;
        internal event Action Entered;

        internal void Init(Transform target)
        {
            player = target;
            trigger = GetComponent<Collider2D>();
            marker = GetComponent<SpriteRenderer>();
            trigger.enabled = false;
            marker.color = new Color(0.47f, 0.35f, 0.29f);
        }

        internal void Unlock()
        {
            marker.color = Color.white;
            trigger.enabled = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.transform != player || !trigger.enabled)
                return;
            trigger.enabled = false;
            Entered?.Invoke();
        }
    }
}
