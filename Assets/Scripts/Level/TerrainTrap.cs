using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Level
{
    internal sealed class TerrainTrap : MonoBehaviour
    {
        private const float RestTime = 1.55f;
        private const float WarningTime = 0.48f;
        private const float ActiveTime = 0.85f;
        private const float VentHeight = 1.22f;
        private static readonly Color RestColor = new Color(0.61f, 0.58f, 0.56f);
        private static readonly Color WarningColor = new Color(1f, 0.75f, 0.36f);

        private BoxCollider2D trigger;
        private SpriteRenderer grate;
        private SpriteRenderer jet;

        internal static void Spawn(Transform parent, Vector2 floor, Health player, EraData era, bool vent)
        {
            var root = new GameObject(vent ? "Steam vent" : "Spikes");
            root.transform.SetParent(parent, false);
            root.transform.position = floor;
            var hitbox = root.AddComponent<BoxCollider2D>();
            float height = vent ? VentHeight : 0.48f;
            hitbox.isTrigger = true;
            hitbox.size = new Vector2(vent ? 0.7f : 0.86f, height);
            hitbox.offset = Vector2.up * (height * 0.5f);
            int damage = vent ? era.steamDamage : era.spikeDamage;
            root.AddComponent<Hazard>().Configure(damage, 8f, player);

            SpriteRenderer baseSprite = MakeSprite(root.transform, vent ? "Vent" : "CaveSpikes",
                new Vector2(0.94f, vent ? 0.24f : 0.58f));
            if (!vent)
                return;

            var trap = root.AddComponent<TerrainTrap>();
            trap.trigger = hitbox;
            trap.grate = baseSprite;
            trap.jet = MakeSprite(root.transform, "Steam", new Vector2(0.82f, VentHeight));
            trap.Update();
        }

        private static SpriteRenderer MakeSprite(Transform parent, string sprite, Vector2 size)
        {
            var visual = new GameObject(sprite);
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = Vector2.up * (size.y * 0.5f);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteArt.Load(sprite, SpriteFactory.Triangle);
            renderer.sortingOrder = 1;
            GameBootstrap.FitSprite(visual.transform, renderer.sprite, size);
            return renderer;
        }

        private void Update()
        {
            float period = RestTime + WarningTime + ActiveTime;
            float phase = Mathf.Repeat(Time.time + transform.position.x * 0.31f, period);
            bool active = phase >= RestTime + WarningTime;
            bool warning = phase >= RestTime && !active;
            trigger.enabled = active;
            jet.enabled = active || warning;
            grate.color = active ? Color.white : warning ? WarningColor : RestColor;
            jet.color = active ? new Color(1f, 0.85f, 0.69f, 0.92f)
                : new Color(1f, 0.72f, 0.40f, 0.33f);
        }
    }
}
