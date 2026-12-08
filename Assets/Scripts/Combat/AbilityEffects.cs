using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Combat
{
    internal static class AbilityEffects
    {
        private static readonly Color Lightning = new Color(0.61f, 0.87f, 1f, 0.95f);

        internal static void Ring(Transform parent, Vector2 center, float radius, Color color, float duration = 0.24f)
        {
            var ring = new GameObject("Ability ring");
            ring.transform.SetParent(parent, false);
            ring.transform.position = center;
            var renderer = ring.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteArt.Load("AbilityRing", SpriteFactory.Circle);
            renderer.color = color;
            renderer.sortingOrder = 5;
            GameBootstrap.FitSprite(ring.transform, renderer.sprite, Vector2.one * (radius * 2f));
            Object.Destroy(ring, duration);
        }

        internal static void Bolt(Transform parent, Vector2 target)
        {
            var bolt = new GameObject("Lightning strike");
            bolt.transform.SetParent(parent, false);
            var from = target + new Vector2(0.37f, 3.2f);
            Vector2 previous = from;
            for (int i = 1; i <= 5; i++)
            {
                float t = i / 5f;
                Vector2 point = Vector2.Lerp(from, target, t);
                if (i < 5)
                    point.x += i % 2 == 0 ? 0.22f : -0.22f;
                Segment(bolt.transform, previous, point, 0.20f, Lightning);
                Segment(bolt.transform, previous, point, 0.08f, Color.white);
                previous = point;
            }
            Object.Destroy(bolt, 0.19f);
        }

        internal static void Sweep(Transform parent, Vector2 start, Vector2 end, Color color)
        {
            var sweep = new GameObject("Ability sweep");
            sweep.transform.SetParent(parent, false);
            Segment(sweep.transform, start, end, 0.16f, color);
            Segment(sweep.transform, start + Vector2.up * 0.18f, end + Vector2.up * 0.1f, 0.06f, color);
            Object.Destroy(sweep, 0.18f);
        }

        private static void Segment(Transform parent, Vector2 from, Vector2 to, float thickness, Color color)
        {
            var segment = new GameObject("Segment");
            segment.transform.SetParent(parent, false);
            segment.transform.position = (from + to) * 0.5f;
            Vector2 delta = to - from;
            segment.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            segment.transform.localScale = new Vector3(delta.magnitude + thickness, thickness, 1f);
            var renderer = segment.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFactory.Square;
            renderer.color = color;
            renderer.sortingOrder = thickness > 0.1f ? 5 : 6;
        }
    }
}
