using PrehistoricRoguelike.Combat;
using UnityEngine;

namespace PrehistoricRoguelike.Player
{
    /// <summary>Данные будущей ступени эволюции персонажа.</summary>
    [CreateAssetMenu(menuName = "Prehistoric Roguelike/Evolution Stage")]
    public sealed class EvolutionStage : ScriptableObject
    {
        /// <summary>Название ступени эволюции.</summary>
        public string displayName;
        /// <summary>Уровень, открывающий ступень.</summary>
        [Min(1)] public int requiredLevel = 1;
        /// <summary>Будущий спрайт персонажа.</summary>
        public Sprite appearance;
        /// <summary>Атрибут будущего бонуса.</summary>
        public AttributeType bonusAttribute;
        /// <summary>Размер будущего бонуса.</summary>
        public int bonusAmount;
    }
}
