using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using PrehistoricRoguelike.Player;
using PrehistoricRoguelike.Weapons;
using UnityEngine;

namespace PrehistoricRoguelike.UI
{
    /// <summary>Временный интерфейс на IMGUI: здоровье, опыт, оружие, всплывающий урон, экран смерти.</summary>
    public class GameHud : MonoBehaviour
    {
        private GUIStyle labelStyle;
        private GUIStyle smallStyle;
        private GUIStyle titleStyle;
        private GUIStyle buttonStyle;
        private GUIStyle popupStyle;

        private void OnGUI()
        {
            EnsureStyles();
            GameBootstrap game = GameBootstrap.Instance;
            if (game == null || game.Player == null)
                return;

            DrawPopups();
            GUI.Label(new Rect(Screen.width - 235, 20, 215, 26), game.CurrentEra.displayName, labelStyle);
            GUI.Label(new Rect(Screen.width - 325, 48, 305, 24), game.RoomLabel, smallStyle);
            if (game.Boss != null && !game.Boss.IsDead &&
                Mathf.Abs(game.Player.transform.position.x - game.Boss.transform.position.x) < game.CurrentEra.boss.detectionRange)
            {
                var rect = new Rect(Screen.width / 2f - 140, 20, 280, 26);
                DrawBar(rect, (float)game.Boss.Current / game.Boss.Max, new Color(0.65f, 0.19f, 0.12f),
                    $"{game.CurrentEra.boss.displayName} · {game.Boss.Current}/{game.Boss.Max}");
            }
            else if (!game.IsFinished && game.Boss != null && game.Boss.IsDead)
                GUI.Label(new Rect(20, 105, 480, 26), "Выход в следующую эпоху открыт", labelStyle);

            Health health = game.Player.Health;
            DrawBar(new Rect(20, 20, 280, 26), health.Max > 0 ? (float)health.Current / health.Max : 0f,
                new Color(0.8f, 0.15f, 0.15f), $"{health.Current} / {health.Max}");

            PlayerAttributes attributes = game.PlayerAttributes;
            if (attributes != null)
            {
                DrawBar(new Rect(20, 52, 280, 18), (float)attributes.Xp / attributes.XpToNextLevel,
                    new Color(0.95f, 0.8f, 0.2f), null);
                string stage = game.Evolution?.Current?.displayName;
                string status = stage == null ? $"Ур. {attributes.Level}" : $"Ур. {attributes.Level} · {stage}";
                GUI.Label(new Rect(310, 48, 400, 26), status, labelStyle);
                if (game.Evolution != null && game.Evolution.NoticeVisible && !game.IsFinished)
                    GUI.Label(new Rect((Screen.width - 560) / 2f, 92, 560, 62),
                        $"Эволюция: {stage}", titleStyle);
                if (attributes.UnspentPoints > 0)
                    GUI.Label(new Rect(20, 76, 500, 26), $"Есть очки прокачки: {attributes.UnspentPoints} — нажмите Tab", labelStyle);
            }

            PlayerWeapon weapon = game.PlayerWeapon;
            if (weapon != null && weapon.Current != null)
            {
                GUI.Label(new Rect(20, Screen.height - 70, 700, 26),
                    $"{weapon.Current.displayName} — урон {weapon.CurrentDamage} ({weapon.Current.ScalingText()})", labelStyle);
                string abilityStatus = weapon.AbilityRemaining > 0f ? $"{weapon.AbilityRemaining:0.0} с" : "готова";
                GUI.Label(new Rect(20, Screen.height - 96, 700, 26),
                    $"{weapon.Current.abilityName} · {abilityStatus}", labelStyle);
            }

            GUI.Label(new Rect(20, Screen.height - 40, 1000, 26),
                "A/D бег · Space прыжок · Shift перекат · ЛКМ атака · ПКМ/Q способность · 1–3 оружие · Tab прокачка · Esc пауза", smallStyle);

            if (game.IsFinished || game.Paused)
                DrawOverlay(game);
        }

        private void DrawPopups()
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;

            if (Event.current.type == EventType.Repaint)
                DamagePopups.RemoveExpired();

            foreach (DamagePopups.Popup popup in DamagePopups.Active)
            {
                float age = Time.time - popup.SpawnTime;
                Vector3 screen = cam.WorldToScreenPoint(popup.Position + Vector3.up * age * 1.2f);
                if (screen.z < 0f)
                    continue;

                Color color = popup.Color;
                color.a = 1f - age / DamagePopups.Lifetime;
                popupStyle.normal.textColor = color;
                GUI.Label(new Rect(screen.x - 60, Screen.height - screen.y - 15, 120, 30), popup.Text, popupStyle);
            }
        }

        private void DrawBar(Rect rect, float fill, Color color, string text)
        {
            DrawRect(rect, new Color(0f, 0f, 0f, 0.6f));
            DrawRect(new Rect(rect.x + 3, rect.y + 3, (rect.width - 6) * Mathf.Clamp01(fill), rect.height - 6), color);
            if (!string.IsNullOrEmpty(text))
                GUI.Label(new Rect(rect.x + 10, rect.y + 1, rect.width, rect.height), text, labelStyle);
        }

        private void DrawOverlay(GameBootstrap game)
        {
            DrawRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.55f));
            float cx = Screen.width / 2f;
            float cy = Screen.height / 2f;
            string title = game.Won ? "Победа" : game.IsFinished ? "Вы погибли" : "Пауза";
            GUI.Label(new Rect(cx - 300, cy - 90, 600, 60), title, titleStyle);
            var button = new Rect(cx - 140, cy, 280, 50);
            if (game.IsFinished)
            {
                if (GUI.Button(button, "Начать заново (R)", buttonStyle))
                    game.RestartRun();
            }
            else if (GUI.Button(button, "Продолжить (Esc)", buttonStyle))
                game.SetPaused(false);
        }

        private static void DrawRect(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void EnsureStyles()
        {
            if (labelStyle != null)
                return;

            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            labelStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(labelStyle) { fontSize = 15, fontStyle = FontStyle.Normal };
            titleStyle = new GUIStyle(labelStyle) { fontSize = 42, alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            popupStyle = new GUIStyle(labelStyle) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        }
    }
}
