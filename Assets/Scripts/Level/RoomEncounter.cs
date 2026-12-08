using System.Collections.Generic;
using PrehistoricRoguelike.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PrehistoricRoguelike.Level
{
    internal sealed class RoomEncounter
    {
        private readonly Tilemap terrain;
        private readonly BoundsInt gate;
        private readonly TilemapCollider2D terrainCollider;

        internal RoomEncounter(Tilemap terrain, TilemapCollider2D terrainCollider, BoundsInt gate, int enemyOffset)
        {
            this.terrain = terrain;
            this.terrainCollider = terrainCollider;
            this.gate = gate;
            EnemyOffset = enemyOffset;
        }

        internal List<Vector2> SpawnPoints { get; } = new List<Vector2>();
        internal int EnemyOffset { get; }
        internal int Remaining { get; private set; }

        internal void Track(Health enemy)
        {
            Remaining++;
            enemy.Died += () =>
            {
                Remaining--;
                if (Remaining != 0)
                    return;

                terrain.SetTilesBlock(gate, new TileBase[gate.size.y]);
                terrainCollider.ProcessTilemapChanges();
                GameAudio.Play("Gate", 0.72f);
            };
        }
    }
}
