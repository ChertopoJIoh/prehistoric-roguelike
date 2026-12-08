using UnityEngine;

namespace PrehistoricRoguelike.Core
{
    /// <summary>Генерирует простые спрайты-заглушки, пока в проекте нет арта.</summary>
    public static class SpriteFactory
    {
        private const int Size = 16;
        private static Sprite square;
        private static Sprite circle;
        private static Sprite triangle;

        /// <summary>Белый квадрат 1×1 юнит.</summary>
        public static Sprite Square => square != null ? square : square = Create(Shape.Square);
        /// <summary>Белый круг диаметром 1 юнит.</summary>
        public static Sprite Circle => circle != null ? circle : circle = Create(Shape.Circle);
        /// <summary>Белый треугольник (шип) 1×1 юнит.</summary>
        public static Sprite Triangle => triangle != null ? triangle : triangle = Create(Shape.Triangle);

        private enum Shape { Square, Circle, Triangle }

        private static Sprite Create(Shape shape)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Generated" + shape
            };

            var pixels = new Color32[Size * Size];
            float half = Size / 2f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    bool filled = shape switch
                    {
                        Shape.Circle => (x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half) <= half * half,
                        Shape.Triangle => Mathf.Abs(x + 0.5f - half) <= (Size - y) / 2f,
                        _ => true
                    };
                    pixels[y * Size + x] = filled ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }
}
