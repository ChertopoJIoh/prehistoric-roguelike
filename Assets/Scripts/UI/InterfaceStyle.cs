using UnityEngine;

namespace PrehistoricRoguelike.UI
{
    internal static class InterfaceStyle
    {
        internal static readonly Color Ink = new Color(0.06f, 0.07f, 0.09f, 0.96f);
        internal static readonly Color Surface = new Color(0.12f, 0.13f, 0.16f, 0.96f);
        internal static readonly Color Line = new Color(0.31f, 0.30f, 0.30f);
        internal static readonly Color Text = new Color(0.97f, 0.93f, 0.86f);
        internal static readonly Color Muted = new Color(0.72f, 0.73f, 0.77f);
        internal static readonly Color Gold = new Color(1f, 0.75f, 0.43f);
        internal static readonly Color HealthColor = new Color(0.82f, 0.31f, 0.25f);
        internal static readonly Color Experience = new Color(0.38f, 0.73f, 0.63f);

        internal static float Scale => Mathf.Min(1.6f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));

        internal static GUIStyle Label(int size, Color color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = alignment,
                fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                clipping = TextClipping.Clip
            };
            style.normal.textColor = color;
            return style;
        }

        internal static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        internal static void Panel(Rect rect, Color accent)
        {
            Fill(new Rect(rect.x + 3, rect.y + 4, rect.width, rect.height), new Color(0f, 0f, 0f, 0.40f));
            Fill(rect, Line);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), Ink);
            Fill(new Rect(rect.x, rect.y, rect.width, 2), accent);
        }

        internal static void Meter(Rect rect, float fraction, Color color)
        {
            Fill(rect, Surface);
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fraction), rect.height), color);
        }

        internal static void DrawSprite(Rect rect, Sprite sprite)
        {
            if (sprite == null)
                return;
            Texture2D texture = sprite.texture;
            Rect source = sprite.textureRect;
            float scale = Mathf.Min(rect.width / source.width, rect.height / source.height);
            float width = source.width * scale;
            float height = source.height * scale;
            Rect destination = new Rect(rect.center.x - width * 0.5f, rect.center.y - height * 0.5f, width, height);
            Rect uv = new Rect(source.x / texture.width, source.y / texture.height,
                source.width / texture.width, source.height / texture.height);
            GUI.DrawTextureWithTexCoords(destination, texture, uv);
        }

        internal static bool Button(Rect rect, string text, GUIStyle label, Color accent, bool enabled = true)
        {
            bool old = GUI.enabled;
            GUI.enabled = old && enabled;
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            Fill(rect, !GUI.enabled ? Surface : hover ? Color.Lerp(accent, Color.white, 0.2f) : accent);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.Label(rect, text, label);
            GUI.enabled = old;
            return pressed;
        }
    }
}
