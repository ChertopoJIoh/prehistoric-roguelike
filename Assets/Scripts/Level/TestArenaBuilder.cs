using PrehistoricRoguelike.Core;
using PrehistoricRoguelike.Enemies;
using UnityEngine;

namespace PrehistoricRoguelike.Level
{
    /// <summary>Строит тестовую арену для проверки управления: пол, платформы, стены, яму с шипами.
    /// Временная замена генератору уровня (WBS 4.1).</summary>
    public static class TestArenaBuilder
    {
        private static readonly Color GroundColor = new Color(0.36f, 0.27f, 0.2f);
        private static readonly Color PlatformColor = new Color(0.5f, 0.4f, 0.28f);
        private static readonly Color WallColor = new Color(0.27f, 0.22f, 0.18f);
        private static readonly Color SpikeColor = new Color(0.75f, 0.75f, 0.72f);

        /// <summary>Строит арену внутри parent и возвращает точку появления игрока.</summary>
        public static Vector2 Build(Transform parent)
        {
            var root = new GameObject("TestArena").transform;
            root.SetParent(parent, false);

            // Пол слева и справа от ямы (яма от x = 16 до x = 21)
            Block(root, "Ground_Left", new Vector2(-2f, -1f), new Vector2(36f, 2f), GroundColor);
            Block(root, "Ground_Right", new Vector2(33f, -1f), new Vector2(24f, 2f), GroundColor);
            // Дно ямы и шипы (глубина 2, из ямы можно выпрыгнуть)
            Block(root, "Pit_Bottom", new Vector2(18.5f, -2.5f), new Vector2(5f, 1f), GroundColor);
            Spikes(root, new Vector2(18.5f, -1.6f), 5);

            // Стены по краям
            Block(root, "Wall_Left", new Vector2(-20.5f, 6f), new Vector2(1f, 16f), WallColor);
            Block(root, "Wall_Right", new Vector2(45.5f, 6f), new Vector2(1f, 16f), WallColor);

            // Платформы
            Block(root, "Platform_1", new Vector2(-8f, 2f), new Vector2(4f, 0.5f), PlatformColor);
            Block(root, "Platform_2", new Vector2(-2f, 4f), new Vector2(4f, 0.5f), PlatformColor);
            Block(root, "Platform_3", new Vector2(5f, 2.5f), new Vector2(5f, 0.5f), PlatformColor);
            Block(root, "Platform_4", new Vector2(28f, 2.5f), new Vector2(4f, 0.5f), PlatformColor);
            Block(root, "Platform_5", new Vector2(35f, 5f), new Vector2(4f, 0.5f), PlatformColor);
            Block(root, "Step", new Vector2(40f, 0.75f), new Vector2(4f, 1.5f), GroundColor);

            // Тренировочные чучела: дают опыт и возрождаются
            TrainingDummy.Create(root, new Vector2(-6f, 0.9f), 60, 25);
            TrainingDummy.Create(root, new Vector2(2f, 0.9f), 60, 25);
            TrainingDummy.Create(root, new Vector2(10f, 0.9f), 120, 50);
            TrainingDummy.Create(root, new Vector2(30f, 0.9f), 200, 80);

            return new Vector2(-15f, 1f);
        }

        private static GameObject Block(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFactory.Square;
            renderer.color = color;
            renderer.sortingOrder = -10;

            go.AddComponent<BoxCollider2D>();
            return go;
        }

        private static void Spikes(Transform parent, Vector2 center, int count)
        {
            var spikes = new GameObject("Spikes");
            spikes.transform.SetParent(parent, false);
            spikes.transform.localPosition = center;

            float startX = -(count - 1) / 2f;
            for (int i = 0; i < count; i++)
            {
                var spike = new GameObject("Spike");
                spike.transform.SetParent(spikes.transform, false);
                spike.transform.localPosition = new Vector3(startX + i, 0f, 0f);
                spike.transform.localScale = new Vector3(0.9f, 0.8f, 1f);
                var renderer = spike.AddComponent<SpriteRenderer>();
                renderer.sprite = SpriteFactory.Triangle;
                renderer.color = SpikeColor;
                renderer.sortingOrder = -5;
            }

            var trigger = spikes.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(count, 0.8f);
            spikes.AddComponent<Hazard>().Configure(20, 12f);
        }
    }
}
