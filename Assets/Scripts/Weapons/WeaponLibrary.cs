using System.Linq;
using UnityEngine;

namespace PrehistoricRoguelike.Weapons
{
    /// <summary>Загружает стартовое оружие из Resources/Weapons.</summary>
    public static class WeaponLibrary
    {
        /// <summary>Возвращает конфигурации в порядке горячих клавиш.</summary>
        public static WeaponData[] LoadStarterWeapons() =>
            Resources.LoadAll<WeaponData>("Weapons").OrderBy(weapon => weapon.sortOrder).ToArray();
    }
}
