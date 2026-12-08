using System;
using System.Collections.Generic;
using PrehistoricRoguelike.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PrehistoricRoguelike.Level
{
    /// <summary>Собирает горизонтальную цепочку комнат из шаблонов эпохи.</summary>
    internal sealed class LevelBuilder : MonoBehaviour
    {
        private Tile wall;

        internal Vector2 Build(EraData era, List<Vector2> enemies, out Vector2 boss, out Vector2 exit)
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
            wall = ScriptableObject.CreateInstance<Tile>();
            wall.sprite = SpriteFactory.Square;
            wall.color = era.wallColor;
            wall.colliderType = Tile.ColliderType.Grid;

            int offset = 0;
            Vector2 start = default;
            boss = default;
            exit = default;
            foreach (TextAsset room in rooms)
            {
                string[] rows = room.text.Replace("\r", "").TrimEnd('\n').Split('\n');
                int width = rows[0].Length;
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
                            case '#': map.SetTile(cell, wall); break;
                            case 'P': start = position; break;
                            case 'E': enemies.Add(position); break;
                            case 'B': boss = position; break;
                            case 'X': exit = position; break;
                            case '.': break;
                            default: throw new FormatException($"Unknown marker in room {room.name}.");
                        }
                    }
                }
                offset += width;
            }
            terrain.AddComponent<TilemapCollider2D>().ProcessTilemapChanges();
            return start;
        }

        internal LevelExit CreateExit(Transform player, Vector2 position)
        {
            var door = new GameObject("Exit");
            door.transform.SetParent(transform, false);
            door.transform.position = position;
            door.transform.localScale = new Vector3(0.75f, 1.5f, 1f);
            door.AddComponent<BoxCollider2D>().isTrigger = true;
            door.AddComponent<SpriteRenderer>().sprite = SpriteFactory.Square;
            var exit = door.AddComponent<LevelExit>();
            exit.Init(player);
            return exit;
        }

        private void OnDestroy() => Destroy(wall);
    }
}
