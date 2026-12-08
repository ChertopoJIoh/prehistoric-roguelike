using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using PrehistoricRoguelike.Player;
using PrehistoricRoguelike.Weapons;
using UnityEngine;
using static PrehistoricRoguelike.UI.InterfaceStyle;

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
        private GUIStyle pointsStyle;
        private GUIStyle arsenalTitleStyle;
        private GUIStyle arsenalDetailsStyle;
        private readonly GUIContent measuredText = new GUIContent();
        private bool showArsenal;
        private int weaponFilter = -1;
        private Vector2 arsenalScroll;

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

            float scale = Scale;
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            Matrix4x4 oldMatrix = GUI.matrix;
            int oldDepth = GUI.depth;
            GUI.depth = -10;
            GUI.matrix = oldMatrix * Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Fill(new Rect(0, 0, width, height), new Color(0.03f, 0.035f, 0.05f, 0.72f));
            var panel = new Rect(width / 2f - 300, height / 2f - 227, 600, 454);
            Panel(panel, Gold);

            float y = panel.y + 15;
            GUI.Label(new Rect(panel.x, y, panel.width, 40), "Прокачка", titleStyle);
            y += 50;
            string stage = game.Evolution?.Current?.displayName ?? "Собиратель";
            GUI.Label(new Rect(panel.x + 25, y, 335, 30), $"Уровень {attributes.Level} · {stage}", textStyle);
            var points = new Rect(panel.x + 366, y, 208, 30);
            Fill(points, Surface);
            GUI.Label(points, $"Свободные очки: {attributes.UnspentPoints}", pointsStyle);
            y += 43;
            if (Button(new Rect(panel.x + 20, y, 176, 30), "Атрибуты", buttonStyle,
                showArsenal ? Muted : Gold))
                showArsenal = false;
            if (Button(new Rect(panel.x + 203, y, 176, 30), "Арсенал", buttonStyle,
                showArsenal ? Gold : Muted))
                showArsenal = true;

            if (showArsenal && weapon != null)
                DrawArsenal(panel, y + 38, weapon, attributes);
            else
                DrawAttributes(panel, y + 38, attributes);

            if (Button(new Rect(panel.xMax - 203, panel.yMax - 52, 177, 34), "Продолжить · Tab", buttonStyle, Gold))
                SetOpen(false);
            GUI.matrix = oldMatrix;
            GUI.depth = oldDepth;
        }

        private void DrawAttributes(Rect panel, float y, PlayerAttributes attributes)
        {
            foreach (AttributeType type in Attributes)
            {
                Fill(new Rect(panel.x + 20, y, panel.width - 40, 58), Surface);
                GUI.Label(new Rect(panel.x + 35, y, 220, 30), $"{AttributeInfo.Name(type)}: {attributes.Get(type)}", textStyle);
                GUI.Label(new Rect(panel.x + 35, y + 26, 440, 24), AttributeInfo.Description(type), smallStyle);

                if (Button(new Rect(panel.x + panel.width - 95, y + 8, 63, 40),
                    "+1", buttonStyle, Gold, attributes.UnspentPoints > 0) && attributes.TrySpendPoint(type))
                    GameAudio.Play("Click");
                y += 65;
            }

        }

        private void DrawArsenal(Rect panel, float y, PlayerWeapon weapon, PlayerAttributes attributes)
        {
            for (int i = -1; i < Attributes.Length; i++)
            {
                string name = i < 0 ? "Все" : AttributeInfo.Name(Attributes[i]);
                if (Button(new Rect(panel.x + 20 + (i + 1) * 114, y, 108, 27), name, buttonStyle,
                    weaponFilter == i ? Gold : Muted))
                {
                    weaponFilter = i;
                    arsenalScroll = Vector2.zero;
                }
            }

            const float textX = 64f;
            const float textTop = 8f;
            const float textGap = 2f;
            const float rowGap = 4f;
            float listWidth = panel.width - 60;
            float textWidth = listWidth - 196 - textX - 10;
            float contentHeight = 0f;
            foreach (WeaponData item in weapon.Loadout)
            {
                if (MatchesFilter(item))
                    contentHeight += RowHeight(Measure(arsenalTitleStyle, item.displayName, textWidth),
                        Measure(arsenalDetailsStyle, ArsenalDetails(weapon, item), textWidth)) + rowGap;
            }

            var list = new Rect(panel.x + 20, y + 34, panel.width - 40, 208);
            arsenalScroll = GUI.BeginScrollView(list, arsenalScroll, new Rect(0, 0, listWidth, contentHeight));

            float rowY = 0f;
            foreach (WeaponData item in weapon.Loadout)
            {
                if (!MatchesFilter(item))
                    continue;

                string details = ArsenalDetails(weapon, item);
                float titleHeight = Measure(arsenalTitleStyle, item.displayName, textWidth);
                float detailsHeight = Measure(arsenalDetailsStyle, details, textWidth);
                float height = RowHeight(titleHeight, detailsHeight);
                var row = new Rect(0, rowY, listWidth, height);
                Fill(row, Surface);
                DrawSprite(new Rect(8, row.center.y - 23.5f, 48, 47), item.appearance);
                GUI.Label(new Rect(textX, rowY + textTop, textWidth, titleHeight), item.displayName, arsenalTitleStyle);
                GUI.Label(new Rect(textX, rowY + textTop + titleHeight + textGap, textWidth, detailsHeight),
                    details, arsenalDetailsStyle);

                bool equipped = item == weapon.Current;
                float actionY = row.center.y - 14f;
                if (Button(new Rect(listWidth - 196, actionY, 86, 28), equipped ? "В руках" : "Взять",
                    buttonStyle, Muted, !equipped))
                {
                    weapon.Equip(item);
                    GameAudio.Play("Click");
                }

                int rank = weapon.RankOf(item);
                bool canUpgrade = rank < PlayerWeapon.MaximumRank && attributes.UnspentPoints > 0 &&
                    attributes.Get(item.primaryAttribute) >= rank;
                if (Button(new Rect(listWidth - 103, actionY, 94, 28), "Улучшить", buttonStyle, Gold, canUpgrade)
                    && weapon.TryUpgrade(item))
                    GameAudio.Play("LevelUp", 0.75f);
                rowY += height + rowGap;
            }

            GUI.EndScrollView();

            float RowHeight(float titleHeight, float detailsHeight) =>
                textTop * 2f + textGap + titleHeight + detailsHeight;
        }

        private static string ArsenalDetails(PlayerWeapon weapon, WeaponData item)
        {
            int rank = weapon.RankOf(item);
            string requirement = rank >= PlayerWeapon.MaximumRank
                ? "Максимальный ранг"
                : $"{AttributeInfo.Name(item.primaryAttribute)} ≥ {rank} · 1 очко за +18% урона";
            return $"Ранг {rank}/{PlayerWeapon.MaximumRank} · Урон {weapon.DamageFor(item)}\n" +
                $"ПКМ: {weapon.ActiveAbilityName(item)}\n{requirement}";
        }

        private float Measure(GUIStyle style, string text, float width)
        {
            measuredText.text = text;
            return Mathf.Ceil(style.CalcHeight(measuredText, width));
        }

        private bool MatchesFilter(WeaponData weapon) =>
            weaponFilter < 0 || weapon.primaryAttribute == Attributes[weaponFilter];

        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            textStyle = Label(18, Text, true);
            smallStyle = Label(14, Muted);
            arsenalTitleStyle = new GUIStyle(textStyle) { alignment = TextAnchor.UpperLeft, wordWrap = true, fixedHeight = 0 };
            arsenalDetailsStyle = new GUIStyle(smallStyle) { alignment = TextAnchor.UpperLeft, wordWrap = true, fixedHeight = 0 };
            titleStyle = Label(29, Text, true, TextAnchor.MiddleCenter);
            buttonStyle = Label(15, Ink, true, TextAnchor.MiddleCenter);
            pointsStyle = Label(15, Gold, true, TextAnchor.MiddleCenter);
        }
    }
}
