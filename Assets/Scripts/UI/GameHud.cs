using PrehistoricRoguelike.Combat;
using PrehistoricRoguelike.Core;
using PrehistoricRoguelike.Player;
using PrehistoricRoguelike.Weapons;
using UnityEngine;
using static PrehistoricRoguelike.UI.InterfaceStyle;

namespace PrehistoricRoguelike.UI
{
    /// <summary>Состояние забега, оружие, прокачка и уведомления.</summary>
    public sealed class GameHud : MonoBehaviour
    {
        private GUIStyle title;
        private GUIStyle body;
        private GUIStyle muted;
        private GUIStyle small;
        private GUIStyle digits;
        private GUIStyle centered;
        private GUIStyle action;
        private GUIStyle popup;
        private GUIStyle gameTitle;

        private void OnGUI()
        {
            GameBootstrap game = GameBootstrap.Instance;
            if (game == null || (!game.AtTitle && (game.Player == null || game.PlayerAttributes == null)))
                return;

            EnsureStyles();
            if (!game.AtTitle)
                DrawPopups();
            float scale = Scale;
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            if (game.AtTitle)
            {
                DrawTitle(game, width, height);
                GUI.matrix = old;
                return;
            }

            Color accent = game.CurrentEra.accent;
            DrawVitals(game, accent);
            DrawLocation(game, width, accent);
            DrawBoss(game, width);
            DrawSelectedWeapon(game.PlayerWeapon, width, height, accent);

            if (game.IsFinished || game.Paused)
                DrawOverlay(game, width, height, accent);
            else if (Time.timeScale > 0f)
                DrawMilestone(game, width, accent);

            GUI.matrix = old;
        }

        private void DrawTitle(GameBootstrap game, float width, float height)
        {
            Fill(new Rect(0, 0, width, height), Ink);
            var menu = new Rect((width - 694) * 0.5f, (height - 305) * 0.5f, 694, 305);
            Panel(menu, Gold);

            GUI.Label(new Rect(menu.x + 33, menu.y + 42, 454, 48), "Prehistoric Roguelike", gameTitle);
            GUI.Label(new Rect(menu.x + 35, menu.y + 94, 420, 26),
                "Каменный век → Грозовая цитадель", muted);
            if (Button(new Rect(menu.x + 36, menu.y + 153, 244, 46), "Начать забег · Enter", action, Gold))
                game.RestartRun();
            if (Button(new Rect(menu.x + 36, menu.y + 213, 244, 43), "Выйти из игры", action, Muted))
                Application.Quit();

            var portrait = new Rect(menu.x + 495, menu.y + 30, 169, 244);
            Fill(portrait, Surface);
            var spriteRect = new Rect(portrait.x + 18, portrait.y + 11, 133, 219);
            DrawSprite(spriteRect, game.TitleSkin ?? SpriteArt.Load("Gatherer", SpriteFactory.Square));
        }

        private void DrawVitals(GameBootstrap game, Color accent)
        {
            var rect = new Rect(16, 16, 303, 108);
            Panel(rect, accent);

            var portrait = new Rect(28, 29, 59, 81);
            Fill(portrait, Surface);
            var spriteRect = new Rect(32, 32, 50, 73);
            DrawSprite(spriteRect, game.Evolution?.CurrentPortrait);
            PlayerAttributes stats = game.PlayerAttributes;
            string stage = game.Evolution?.Current?.displayName ?? "Собиратель";
            GUI.Label(new Rect(96, 25, 173, 26), stage, title);
            GUI.Label(new Rect(269, 27, 40, 24), $"Ур. {stats.Level}", small);

            var health = game.Player.Health;
            GUI.Label(new Rect(97, 52, 200, 21), $"Здоровье  {health.Current} / {health.Max}", body);
            Meter(new Rect(100, 74, 199, 6), (float)health.Current / health.Max, HealthColor);
            GUI.Label(new Rect(97, 83, 200, 20), $"Опыт  {stats.Xp} / {stats.XpToNextLevel}", muted);
            Meter(new Rect(100, 105, 199, 4), (float)stats.Xp / stats.XpToNextLevel, Experience);

            if (stats.UnspentPoints > 0)
            {
                var points = new Rect(16, 132, 303, 43);
                Panel(points, Gold);
                Fill(new Rect(25, 140, 45, 28), Gold);
                GUI.Label(new Rect(25, 140, 45, 28), "Tab", action);
                GUI.Label(new Rect(79, 136, 226, 31), $"Свободные очки: {stats.UnspentPoints}", body);
            }
        }

        private void DrawLocation(GameBootstrap game, float width, Color accent)
        {
            var rect = new Rect(width - 296, 16, 280, 94);
            Panel(rect, accent);
            GUI.Label(new Rect(rect.x + 13, rect.y + 8, 252, 22), $"Эпоха {game.EraNumber} из {game.EraCount}", small);
            GUI.Label(new Rect(rect.x + 13, rect.y + 28, 252, 27), game.CurrentEra.displayName, title);
            string room = game.Boss != null && game.Boss.IsDead && !game.IsFinished
                ? "Открыт выход в следующую эпоху" : game.RoomLabel;
            GUI.Label(new Rect(rect.x + 13, rect.y + 62, 252, 24), room, muted);
        }

        private void DrawBoss(GameBootstrap game, float width)
        {
            if (game.Boss == null || game.Boss.IsDead ||
                Mathf.Abs(game.Player.transform.position.x - game.Boss.transform.position.x) >= game.CurrentEra.boss.detectionRange)
                return;

            var rect = new Rect((width - 318) * 0.5f, 16, 318, 64);
            Panel(rect, HealthColor);
            GUI.Label(new Rect(rect.x + 9, rect.y + 8, rect.width - 18, 30),
                $"{game.CurrentEra.boss.displayName}  ·  {game.Boss.Current} / {game.Boss.Max}", centered);
            Meter(new Rect(rect.x + 12, rect.y + 47, rect.width - 24, 6),
                (float)game.Boss.Current / game.Boss.Max, HealthColor);
        }

        private void DrawSelectedWeapon(PlayerWeapon weapon, float width, float height, Color accent)
        {
            if (weapon?.Current == null)
                return;
            var rect = new Rect((width - 379) * 0.5f, height - 94, 379, 73);
            Panel(rect, accent);
            var icon = new Rect(rect.x + 11, rect.y + 10, 70, 53);
            Fill(icon, Surface);
            DrawSprite(new Rect(icon.x + 8, icon.y + 6, 54, 41), weapon.Current.appearance);
            GUI.Label(new Rect(rect.x + 93, rect.y + 8, 273, 25), weapon.Current.displayName, title);
            string ability = weapon.AbilityRemaining > 0f ? $"{weapon.AbilityRemaining:0.0} с" : "готова";
            GUI.Label(new Rect(rect.x + 93, rect.y + 31, 273, 17),
                $"Ранг {weapon.CurrentRank}  ·  Урон {weapon.CurrentDamage}", muted);
            GUI.Label(new Rect(rect.x + 93, rect.y + 49, 273, 18),
                $"ПКМ: {weapon.CurrentAbilityName} · {ability}", small);
            GUI.Label(new Rect(0, height - 17, width, 16),
                "A/D — бег    ·    Space — прыжок    ·    Shift — перекат    ·    ЛКМ — атака    ·    Q — способность    ·    Z/X — оружие    ·    Esc — пауза",
                digits);
        }

        private void DrawMilestone(GameBootstrap game, float width, Color accent)
        {
            PlayerEvolution evolution = game.Evolution;
            if (evolution != null && evolution.NoticeVisible && evolution.Current != null)
            {
                var rect = new Rect((width - 425) * 0.5f, 184, 425, 126);
                Panel(rect, Gold);
                var previousPortrait = new Rect(rect.x + 21, rect.y + 20, 72, 81);
                DrawSprite(previousPortrait, evolution.PortraitFor(evolution.Previous));
                GUI.Label(new Rect(rect.x + 96, rect.y + 36, 34, 36), "→", centered);
                var currentPortrait = new Rect(rect.x + 132, rect.y + 13, 75, 96);
                DrawSprite(currentPortrait, evolution.CurrentPortrait);
                GUI.Label(new Rect(rect.x + 217, rect.y + 25, 204, 24), $"ЭВОЛЮЦИЯ · УР. {evolution.Current.requiredLevel}", small);
                GUI.Label(new Rect(rect.x + 217, rect.y + 54, 204, 40), evolution.Current.displayName, title);
                return;
            }

            if (game.EraNumber > 1 && Time.time - game.EraStartedAt < 3.2f)
            {
                var rect = new Rect((width - 346) * 0.5f, 124, 346, 74);
                Panel(rect, accent);
                GUI.Label(new Rect(rect.x + 10, rect.y + 6, 326, 35), game.CurrentEra.displayName, centered);
                GUI.Label(new Rect(rect.x + 10, rect.y + 39, 326, 25), "Открыто новое оружие · Tab → Арсенал", digits);
            }
        }

        private void DrawOverlay(GameBootstrap game, float width, float height, Color accent)
        {
            Fill(new Rect(0, 0, width, height), new Color(0.025f, 0.025f, 0.04f, 0.68f));
            var rect = new Rect((width - 400) * 0.5f, (height - 223) * 0.5f, 400, 223);
            Panel(rect, accent);
            string message = game.Won ? "Все эпохи пройдены" : game.IsFinished ? "Забег окончен" : "Пауза";
            GUI.Label(new Rect(rect.x, rect.y + 25, rect.width, 45), message, centered);
            string button = game.IsFinished ? "Новый забег · R" : "Продолжить · Esc";
            if (Button(new Rect(rect.x + 80, rect.y + 93, 240, 42), button, action, accent))
            {
                if (game.IsFinished)
                    game.RestartRun();
                else
                    game.SetPaused(false);
            }
            if (Button(new Rect(rect.x + 80, rect.y + 151, 240, 42), "В главное меню", action, Muted))
                game.ShowTitle();
        }

        private void DrawPopups()
        {
            Camera camera = Camera.main;
            if (camera == null)
                return;
            if (Event.current.type == EventType.Repaint)
                DamagePopups.RemoveExpired();

            foreach (DamagePopups.Popup hit in DamagePopups.Active)
            {
                float age = Time.time - hit.SpawnTime;
                Vector3 screen = camera.WorldToScreenPoint(hit.Position + Vector3.up * age * 1.2f);
                if (screen.z < 0f)
                    continue;
                Color color = hit.Color;
                color.a = Mathf.Clamp01(1f - age / DamagePopups.Lifetime);
                popup.normal.textColor = color;
                GUI.Label(new Rect(screen.x - 60, Screen.height - screen.y - 15, 120, 30), hit.Text, popup);
            }
        }

        private void EnsureStyles()
        {
            if (title != null)
                return;
            title = Label(18, Text, true);
            gameTitle = Label(34, Text, true);
            body = Label(14, Text, true);
            muted = Label(13, Muted);
            small = Label(13, Gold, true);
            digits = Label(12, Text, true, TextAnchor.MiddleCenter);
            centered = Label(19, Text, true, TextAnchor.MiddleCenter);
            action = Label(14, Ink, true, TextAnchor.MiddleCenter);
            popup = Label(22, Text, true, TextAnchor.MiddleCenter);
        }
    }
}
