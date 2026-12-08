using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PrehistoricRoguelike.Tests
{
    public sealed class RoomTraversalTests
    {
        [TestCase("FlintHall")]
        [TestCase("BonePass")]
        [TestCase("TwinLedges")]
        [TestCase("LowVault")]
        [TestCase("Terraces")]
        [TestCase("SplitGallery")]
        [TestCase("HunterCrossing")]
        [TestCase("CopperKilns")]
        [TestCase("CaravanVault")]
        [TestCase("AmberQuarry")]
        [TestCase("HearthPassage")]
        [TestCase("FoundryBridge")]
        [TestCase("IronRampart")]
        [TestCase("FurnaceHall")]
        [TestCase("ObsidianGallery")]
        [TestCase("CinderSteps")]
        [TestCase("ChainVault")]
        [TestCase("AshCauseway")]
        [TestCase("BasaltStairs")]
        [TestCase("MagmaCrossing")]
        [TestCase("SmokingVault")]
        [TestCase("ShardGardens")]
        [TestCase("ScorchedRamp")]
        [TestCase("CloudRampart")]
        [TestCase("CrystalAqueduct")]
        [TestCase("ThunderFissure")]
        [TestCase("TempestBalcony")]
        [TestCase("FrozenConduit")]
        [TestCase("LightningGallery")]
        public void EntryConnectsToEveryEnemyAndTheExit(string roomName)
        {
            TextAsset room = Resources.Load<TextAsset>("Rooms/" + roomName);
            Assert.That(room, Is.Not.Null);
            string[] rows = room.text.Replace("\r", "").TrimEnd('\n').Split('\n');
            System.Array.Reverse(rows);

            int width = rows[0].Length;
            var reachable = new HashSet<Vector2Int>();
            var pending = new Queue<Vector2Int>();
            var entrance = new Vector2Int(0, 1);
            Assert.That(CanStand(rows, entrance), Is.True, $"{roomName} entrance is blocked.");
            reachable.Add(entrance);
            pending.Enqueue(entrance);

            while (pending.Count > 0)
            {
                Vector2Int point = pending.Dequeue();
                for (int dx = -1; dx <= 1; dx += 2)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var next = new Vector2Int(point.x + dx, point.y + dy);
                        if (!CanStand(rows, next))
                            continue;

                        // A one-tile jump needs room to rise on the lower side.
                        Vector2Int lower = dy < 0 ? next : point;
                        if (dy != 0 && rows[lower.y + 2][lower.x] == '#')
                            continue;

                        if (reachable.Add(next))
                            pending.Enqueue(next);
                    }

                    for (int length = 2; length <= 3; length++)
                    {
                        var landing = new Vector2Int(point.x + dx * length, point.y);
                        if (CanStand(rows, landing) && HasJumpClearance(rows, point, landing, dx) &&
                            reachable.Add(landing))
                            pending.Enqueue(landing);
                    }
                }
            }

            Assert.That(reachable, Does.Contain(new Vector2Int(width - 1, 1)), $"{roomName} exit is unreachable.");
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (rows[y][x] == 'E')
                        Assert.That(reachable, Does.Contain(new Vector2Int(x, y)), $"{roomName} enemy at ({x}, {y}) is unreachable.");
                }
            }
        }

        private static bool HasJumpClearance(string[] rows, Vector2Int start, Vector2Int end, int direction)
        {
            if (start.y + 2 >= rows.Length)
                return false;
            for (int x = start.x; x != end.x + direction; x += direction)
                if (rows[start.y][x] == '#' || rows[start.y + 1][x] == '#' || rows[start.y + 2][x] == '#')
                    return false;
            return true;
        }

        private static bool CanStand(string[] rows, Vector2Int point)
        {
            if (point.x < 0 || point.x >= rows[0].Length || point.y <= 0 || point.y + 1 >= rows.Length)
                return false;

            char floorSpace = rows[point.y][point.x];
            return rows[point.y - 1][point.x] == '#' && floorSpace != '#' && floorSpace != '^' &&
                floorSpace != '!' && rows[point.y + 1][point.x] != '#';
        }
    }
}
