using System.Collections.Generic;
using UnityEngine;

namespace PrehistoricRoguelike.Core
{
    internal static class SpriteArt
    {
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        internal static Sprite Load(string name, Sprite fallback)
        {
            if (!sprites.TryGetValue(name, out Sprite sprite))
            {
                sprite = Resources.Load<Sprite>("Art/" + name);
                sprites[name] = sprite;
            }
            return sprite != null ? sprite : fallback;
        }
    }
}
