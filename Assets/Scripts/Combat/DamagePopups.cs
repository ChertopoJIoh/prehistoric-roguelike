using System.Collections.Generic;
using UnityEngine;

namespace PrehistoricRoguelike.Combat
{
    /// <summary>Всплывающие числа урона и опыта. Рисуются в <see cref="PrehistoricRoguelike.UI.GameHud"/>.</summary>
    public static class DamagePopups
    {
        /// <summary>Время жизни надписи, секунды.</summary>
        public const float Lifetime = 0.9f;

        private static readonly List<Popup> popups = new List<Popup>();

        /// <summary>Активные надписи.</summary>
        public static IReadOnlyList<Popup> Active => popups;

        /// <summary>Добавляет надпись в мировой точке.</summary>
        public static void Spawn(Vector3 worldPosition, string text, Color color)
        {
            popups.Add(new Popup(worldPosition, text, color, Time.time));
        }

        /// <summary>Удаляет устаревшие надписи.</summary>
        public static void RemoveExpired()
        {
            popups.RemoveAll(p => Time.time - p.SpawnTime > Lifetime);
        }

        /// <summary>Удаляет все надписи (при перезапуске забега).</summary>
        public static void Clear() => popups.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => popups.Clear();

        /// <summary>Одна надпись.</summary>
        public readonly struct Popup
        {
            public readonly Vector3 Position;
            public readonly string Text;
            public readonly Color Color;
            public readonly float SpawnTime;

            public Popup(Vector3 position, string text, Color color, float spawnTime)
            {
                Position = position;
                Text = text;
                Color = color;
                SpawnTime = spawnTime;
            }
        }
    }
}
