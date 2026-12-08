using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using PrehistoricRoguelike.Player;
using PrehistoricRoguelike.Weapons;
using UnityEngine;

namespace PrehistoricRoguelike.UI
{
    /// <summary>Меню прокачки (Tab): распределение очков атрибутов, игра на паузе.</summary>
    public class LevelUpMenu : MonoBehaviour
    {
        private static readonly AttributeType[] Attributes =
            { AttributeType.Strength, AttributeType.Agility, AttributeType.Intelligence };

        private GUIStyle titleStyle;
        private GUIStyle textStyle;
        private GUIStyle smallStyle;
        private GUIStyle buttonStyle;

        /// <summary>Открыто ли меню.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Открывает или закрывает меню.</summary>
        public void SetOpen(bool open)
        {
            if (IsOpen != open)
                GameAudio.Play("Click", 0.7f);
            IsOpen = open;
            Time.timeScale = open ? 0f : 1f;
        }

        private void OnGUI()
        {
            if (!IsOpen)
                return;

            GameBootstrap game = GameBootstrap.Instance;
            if (game == null || game.PlayerAttributes == null)
                return;

            EnsureStyles();
            PlayerAttributes attributes = game.PlayerAttributes;
            PlayerWeapon weapon = game.PlayerWeapon;

            var panel = new Rect(Screen.width / 2f - 300, Screen.height / 2f - 210, 600, 420);
            GUI.Box(panel, GUIContent.none);
            GUI.Box(panel, GUIContent.none);

            float y = panel.y + 15;
            GUI.Label(new Rect(panel.x, y, panel.width, 40), "Прокачка", titleStyle);
            y += 50;
            GUI.Label(new Rect(panel.x + 25, y, panel.width - 50, 30),
                $"Уровень {attributes.Level}   Опыт {attributes.Xp}/{attributes.XpToNextLevel}   Свободных очков: {attributes.UnspentPoints}", textStyle);
            y += 45;

            foreach (AttributeType type in Attributes)
            {
                GUI.Label(new Rect(panel.x + 25, y, 220, 30), $"{AttributeInfo.Name(type)}: {attributes.Get(type)}", textStyle);
                GUI.Label(new Rect(panel.x + 25, y + 26, 440, 24), AttributeInfo.Description(type), smallStyle);

                GUI.enabled = attributes.UnspentPoints > 0;
                if (GUI.Button(new Rect(panel.x + panel.width - 95, y + 5, 70, 40), "+", buttonStyle))
                    attributes.TrySpendPoint(type);
                GUI.enabled = true;
                y += 65;
            }

            if (weapon != null && weapon.Current != null)
            {
                y += 5;
                GUI.Label(new Rect(panel.x + 25, y, panel.width - 50, 30),
                    $"{weapon.Current.displayName}: урон {weapon.CurrentDamage} (скейлинг: {weapon.Current.ScalingText()})", textStyle);
            }

            GUI.Label(new Rect(panel.x, panel.yMax - 40, panel.width, 30), "Tab или Esc — закрыть", smallStyle);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            textStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(textStyle) { fontSize = 15, fontStyle = FontStyle.Normal };
            smallStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
            titleStyle = new GUIStyle(textStyle) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold };
        }
    }
}
