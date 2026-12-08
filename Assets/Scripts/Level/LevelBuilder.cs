using System;
using System.Collections.Generic;
using PrehistoricRoguelike.Core;
using PrehistoricRoguelike.Enemies;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PrehistoricRoguelike.Level
{
    /// <summary>Собирает горизонтальную цепочку комнат из шаблонов эпохи.</summary>
    internal sealed class LevelBuilder : MonoBehaviour
    {
        // Covers the view even when the camera is centered on an outer wall.
        private const int ExteriorPadding = 48;
        private static readonly string[] Surfaces = { "Moss", "Sand", "Frost" };
        private static readonly string[] Plants = { "Fern", "Reeds", "Reeds" };
        private static readonly Color[] RockTints =
        {
            new Color(0.62f, 0.66f, 0.52f),
            new Color(0.84f, 0.62f, 0.51f),
            new Color(0.59f, 0.58f, 0.73f)
        };
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly List<int> roomEnds = new List<int>();
        private readonly List<RoomEncounter> encounters = new List<RoomEncounter>();
        private readonly List<Vector2> mushrooms = new List<Vector2>();
        private readonly List<Vector2> spikes = new List<Vector2>();
        private readonly List<Vector2> steamVents = new List<Vector2>();
        internal Vector2 BossArena { get; private set; }

        internal string RoomLabelAt(float x)
        {
            int index = 0;
            while (index < roomEnds.Count - 1 && x >= roomEnds[index])
                index++;

            if (index == 0)
                return "Старт";
            if (index == roomEnds.Count - 1)
                return "Логово босса";
            int remaining = encounters[index - 1].Remaining;
            string objective = remaining > 0 ? $"Врагов осталось: {remaining}" : "Проход открыт";
            return $"Комната {index} из {roomEnds.Count - 2} · {objective}";
        }

        internal Vector2 Build(EraData era, out Vector2 boss, out Vector2 exit)
        {
            var rooms = new List<TextAsset> { era.startRoom };
            var pool = new List<TextAsset>(era.combatRooms);
            for (int i = 0; i < era.combatRoomCount; i++)
            {
                if (pool.Count == 0)
                    pool.AddRange(era.combatRooms);
                int index = UnityEngine.Random.Range(0, pool.Count);
                rooms.Add(pool[index]);
                pool.RemoveAt(index);
            }
            rooms.Add(era.bossRoom);

            var grid = new GameObject("Grid", typeof(Grid));
            grid.transform.SetParent(transform, false);
            var terrain = new GameObject("Terrain", typeof(Tilemap), typeof(TilemapRenderer));
            terrain.transform.SetParent(grid.transform, false);
            Tilemap map = terrain.GetComponent<Tilemap>();
            var terrainCollider = terrain.AddComponent<TilemapCollider2D>();
            Tile barricade = NewTile("Door", new Color(0.84f, 0.55f, 0.40f), true);
            var backdropObject = new GameObject("Backdrop", typeof(Tilemap), typeof(TilemapRenderer));
            backdropObject.transform.SetParent(grid.transform, false);
            backdropObject.GetComponent<TilemapRenderer>().sortingOrder = -3;
            var backdrop = backdropObject.GetComponent<Tilemap>();
            Tile flag = NewTile("Flag", new Color(0.65f, 0.49f, 0.48f), false);
            var rock = new Tile[Surfaces.Length];
            var exteriorRock = new Tile[Surfaces.Length];
            var surface = new Tile[Surfaces.Length];
            var plants = new Tile[Surfaces.Length];
            for (int i = 0; i < Surfaces.Length; i++)
            {
                Color rockTint = Color.Lerp(RockTints[i], era.wallColor, 0.45f);
                rock[i] = NewTile("Rock", rockTint, true);
                exteriorRock[i] = NewTile("Rock", rockTint * new Color(0.82f, 0.82f, 0.86f), false);
                surface[i] = NewTile(Surfaces[i], Color.Lerp(Color.white, era.accent, 0.27f), true);
                plants[i] = NewTile(Plants[i], new Color(0.72f, 0.74f, 0.68f), false);
            }

            int offset = 0;
            Vector2 start = default;
            boss = default;
            exit = default;
            for (int roomIndex = 0; roomIndex < rooms.Count; roomIndex++)
            {
                TextAsset room = rooms[roomIndex];
                string[] rows = room.text.Replace("\r", "").TrimEnd('\n').Split('\n');
                int width = rows[0].Length;
                int templateIndex = Array.IndexOf(era.combatRooms, room);
                bool first = roomIndex == 0;
                bool last = roomIndex == rooms.Count - 1;
                bool combat = !first && !last;
                if (last)
                    BossArena = new Vector2(offset, offset + width);
                int theme = last ? 1 : (templateIndex + Surfaces.Length) % Surfaces.Length;
                FillExterior(backdrop, offset, width, rows.Length, exteriorRock[theme], first, last);
                var gate = new BoundsInt(offset + width - 1, 1, 0, 1, rows.Length - 2, 1);
                var encounter = combat ? new RoomEncounter(map, terrainCollider, gate, templateIndex) : null;
                if (offset > 0)
                    backdrop.SetTile(new Vector3Int(offset + 1, 2, 0), flag);
                for (int line = 0; line < rows.Length; line++)
                {
                    if (rows[line].Length != width)
                        throw new FormatException($"Room {room.name} must be rectangular.");

                    int y = rows.Length - line - 1;
                    for (int x = 0; x < width; x++)
                    {
                        var cell = new Vector3Int(offset + x, y, 0);
                        var position = new Vector2(cell.x + 0.5f, cell.y + 0.8f);
                        switch (rows[line][x])
                        {
                            case '#':
                                bool exposed = line > 0 && rows[line - 1][x] != '#';
                                map.SetTile(cell, exposed ? surface[theme] : rock[theme]);
                                break;
                            case 'P': start = position; break;
                            case 'E': encounter?.SpawnPoints.Add(position); break;
                            case 'B': boss = position; break;
                            case 'X': exit = position; break;
                            case '^': spikes.Add(new Vector2(cell.x + 0.5f, cell.y)); break;
                            case '!': steamVents.Add(new Vector2(cell.x + 0.5f, cell.y)); break;
                            case '.':
                                if (((combat && x == 1) || (last && x == 2)) && y == 1 &&
                                    rows[line + 1][x] == '#' && rows[line - 1][x] == '.')
                                    mushrooms.Add(new Vector2(cell.x + 0.5f, cell.y + 0.38f));
                                if (x > 1 && x < width - 1 && (x + width) % 5 == 0 &&
                                    line + 1 < rows.Length && rows[line + 1][x] == '#')
                                    backdrop.SetTile(cell, plants[theme]);
                                break;
                            default: throw new FormatException($"Unknown marker in room {room.name}.");
                        }
                    }
                }
                if (encounter != null)
                {
                    encounters.Add(encounter);
                    if (encounter.SpawnPoints.Count > 0)
                        FillRock(map, gate.x, gate.y, gate.size.x, gate.size.y, barricade);
                }
                offset += width;
                roomEnds.Add(offset);
            }
            terrainCollider.ProcessTilemapChanges();
            return start;
        }

        internal void SpawnEncounters(EraData era, Health player)
        {
            for (int room = 0; room < encounters.Count; room++)
            {
                RoomEncounter encounter = encounters[room];
                float healthMultiplier = 1f + room * era.enemyHealthStep;
                float damageMultiplier = 1f + room * era.enemyDamageStep;
                float xpMultiplier = 1f + room * era.enemyXpStep;
                for (int i = 0; i < encounter.SpawnPoints.Count; i++)
                {
                    int type = (encounter.EnemyOffset + i) % era.enemies.Length;
                    Health enemy = EnemyAgent.Spawn(transform, encounter.SpawnPoints[i], era.enemies[type],
                        player, healthMultiplier, damageMultiplier, xpMultiplier);
                    encounter.Track(enemy);
                }
            }

            foreach (Vector2 point in mushrooms)
                HealingMushroom.Spawn(transform, point, player, era.mushroomHealing);
            foreach (Vector2 point in spikes)
                TerrainTrap.Spawn(transform, point, player, era, false);
            foreach (Vector2 point in steamVents)
                TerrainTrap.Spawn(transform, point, player, era, true);
        }

        private static void FillExterior(Tilemap backdrop, int x, int width, int height,
            Tile rock, bool firstRoom, bool lastRoom)
        {
            int left = firstRoom ? x - ExteriorPadding : x;
            int right = lastRoom ? x + width + ExteriorPadding : x + width;
            FillRock(backdrop, left, -ExteriorPadding, right - left, ExteriorPadding, rock);
            FillRock(backdrop, left, height, right - left, ExteriorPadding, rock);
            if (firstRoom)
                FillRock(backdrop, left, 0, ExteriorPadding, height, rock);
            if (lastRoom)
                FillRock(backdrop, x + width, 0, ExteriorPadding, height, rock);
        }

        private static void FillRock(Tilemap backdrop, int x, int y, int width, int height, Tile rock)
        {
            var bounds = new BoundsInt(x, y, 0, width, height, 1);
            var fill = new TileBase[width * height];
            Array.Fill(fill, rock);
            backdrop.SetTilesBlock(bounds, fill);
        }

        internal LevelExit CreateExit(Transform player, Vector2 position)
        {
            var door = new GameObject("Exit");
            door.transform.SetParent(transform, false);
            door.transform.position = position;
            door.transform.localScale = new Vector3(0.75f, 1.5f, 1f);
            door.AddComponent<BoxCollider2D>().isTrigger = true;
            var marker = door.AddComponent<SpriteRenderer>();
            marker.sprite = SpriteArt.Load("Door", SpriteFactory.Square);
            var exit = door.AddComponent<LevelExit>();
            exit.Init(player);
            return exit;
        }

        private Tile NewTile(string spriteName, Color color, bool solid)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = SpriteArt.Load(spriteName, SpriteFactory.Square);
            tile.color = color;
            tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            tiles.Add(tile);
            return tile;
        }

        private void OnDestroy()
        {
            foreach (Tile tile in tiles)
                Destroy(tile);
        }
    }
}
