using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Enemies
{
    /// <summary>Дает игроку опыт, когда объект погибает.</summary>
    public class XpReward : MonoBehaviour
    {
        private static readonly Color XpColor = new Color(1f, 0.85f, 0.2f);

        [SerializeField] private int amount = 25;
        private Health health;

        /// <summary>Сколько опыта дается за убийство.</summary>
        public int Amount => amount;

        /// <summary>Привязывает награду к здоровью объекта.</summary>
        public void Init(Health target, int xp)
        {
            amount = xp;
            health = target;
            health.Died += Grant;
        }

        private void OnDestroy()
        {
            if (health != null)
                health.Died -= Grant;
        }

        private void Grant()
        {
            GameBootstrap game = GameBootstrap.Instance;
            if (game == null || game.PlayerAttributes == null)
                return;

            game.PlayerAttributes.AddXp(amount);
            DamagePopups.Spawn(transform.position + Vector3.up * 1.6f, $"+{amount} XP", XpColor);
        }
    }
}
