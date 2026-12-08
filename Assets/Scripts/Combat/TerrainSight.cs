using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PrehistoricRoguelike.Combat
{
    /// <summary>Проверяет, перекрывает ли тайловая геометрия отрезок.</summary>
    internal sealed class TerrainSight
    {
        private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();

        internal float ClearDistance(Vector2 from, Vector2 to)
        {
            float distance = Vector2.Distance(from, to);
            Physics2D.Linecast(from, to, new ContactFilter2D { useTriggers = false }, hits);
            foreach (RaycastHit2D hit in hits)
                if (hit.collider is TilemapCollider2D)
                    distance = Mathf.Min(distance, hit.distance);
            return distance;
        }

        internal bool CanReach(Vector2 from, Vector2 to) => ClearDistance(from, to) >= Vector2.Distance(from, to);
    }
}
