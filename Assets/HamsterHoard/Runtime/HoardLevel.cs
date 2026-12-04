using System;
using UnityEngine;

namespace HamsterHoard
{
    public enum Neighbor { Mouse, Squirrel, Turtle, Raccoon }
    public enum Perk { MoreSwaps, SeedDamage, CookieRadius, JellyDuration, WalnutHealth, Restore }

    [Serializable] public struct Arrival
    {
        [Min(0)] public float Time;
        [Range(0, HoardBoard.Cols - 1)] public int Lane;
        public Neighbor Kind;
        [Min(1)] public int Count;
        [Min(0)] public float Interval;
        public Arrival(float time, int lane, Neighbor kind, int count, float interval)
        { Time = time; Lane = lane; Kind = kind; Count = count; Interval = interval; }
    }

    [Serializable] public sealed class Wave
    {
        public string Name;
        public Arrival[] Arrivals;
        public Wave(string name, params Arrival[] arrivals) { Name = name; Arrivals = arrivals; }
    }

    [Serializable] public struct EnemyStats
    {
        [Min(1)] public float Health;
        [Min(.01f)] public float Speed;
        [Min(1)] public int Theft;
        [Min(.01f)] public float Bite;
        public EnemyStats(float health, float speed, int theft, float bite)
        { Health = health; Speed = speed; Theft = theft; Bite = bite; }
    }

    [Serializable] public struct DeviceStats
    {
        [Min(0)] public float Damage, Interval, Range, Splash, Slow, Duration, Durability, ShotSpeed;
        public DeviceStats(float damage, float interval, float range, float shotSpeed,
            float splash = 0, float slow = 0, float duration = 0, float durability = 0)
        {
            Damage = damage; Interval = interval; Range = range; ShotSpeed = shotSpeed;
            Splash = splash; Slow = slow; Duration = duration; Durability = durability;
        }
    }

    [Serializable] public sealed class DeviceFamily
    {
        public DeviceStats[] Levels;
        public DeviceFamily(params DeviceStats[] levels) { Levels = levels; }
    }

    [Serializable] public struct OpeningDevice
    {
        [Range(0, HoardBoard.Rows - 1)] public int Row;
        [Range(0, HoardBoard.Cols - 1)] public int Column;
        public Snack Kind;
        [Range(1, 3)] public int Level;
    }

    [CreateAssetMenu(menuName = "Hamster Hoard/Level")]
    public sealed class HoardLevel : ScriptableObject
    {
        public const int DefaultSeed = 1479;
        public int Seed = DefaultSeed;
        [Min(1)] public int JarCapacity = 12;
        [Min(1)] public int BaseSwaps = 4;
        public OpeningDevice[] OpeningDevices = Array.Empty<OpeningDevice>();
        public Wave[] Waves;
        public EnemyStats[] Neighbors;
        public DeviceFamily[] Devices;

        public HoardBoard OpeningBoard(int seed)
        {
            var board = new HoardBoard(seed);
            board.FillOpening();
            foreach (var device in OpeningDevices)
                board[new Cell(device.Row, device.Column)] = new Tile(device.Kind, device.Level);
            return board;
        }

        public DeviceStats Stats(Tile tile, PerkSet perks)
        {
            DeviceStats stats = Devices[(int)tile.Kind - 1].Levels[tile.Level - 1];
            if (tile.Kind == Snack.Seed && perks.Has(Perk.SeedDamage)) stats.Damage *= 1.25f;
            if (tile.Kind == Snack.Cookie && perks.Has(Perk.CookieRadius)) stats.Splash += .5f;
            if (tile.Kind == Snack.Jelly && perks.Has(Perk.JellyDuration)) stats.Duration *= 1.5f;
            if (tile.Kind == Snack.Walnut && perks.Has(Perk.WalnutHealth)) stats.Durability *= 1.5f;
            return stats;
        }
    }

    public sealed class PerkSet
    {
        readonly bool[] selected = new bool[6];
        public bool Has(Perk perk) => selected[(int)perk];
        public bool Add(Perk perk)
        {
            if (Has(perk)) return false;
            selected[(int)perk] = true;
            return true;
        }
        public Perk[] Deal(System.Random random, bool jarFull)
        {
            var available = new System.Collections.Generic.List<Perk>();
            for (int i = 0; i < selected.Length; i++)
            {
                var perk = (Perk)i;
                if (!Has(perk) && !(jarFull && perk == Perk.Restore)) available.Add(perk);
            }
            var hand = new Perk[3];
            for (int i = 0; i < hand.Length; i++)
            {
                int index = random.Next(available.Count);
                hand[i] = available[index];
                available.RemoveAt(index);
            }
            return hand;
        }
    }
}
