using UnityEngine;

namespace PrehistoricRoguelike.Level
{
    /// <summary>Порядок эпох в забеге.</summary>
    [CreateAssetMenu(menuName = "Prehistoric Roguelike/Run")]
    public sealed class RunData : ScriptableObject
    {
        /// <summary>Эпохи в порядке прохождения.</summary>
        public EraData[] eras;
    }
}
