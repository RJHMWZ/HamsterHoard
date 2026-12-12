using System;
using System.Collections.Generic;

namespace HamsterHoard
{
    [Serializable]
    public sealed class Guest
    {
        public int Order, Lane;
        public Neighbor Kind;
        public float Y, SpawnedAt, Health, Slow, HitPulse;
        public bool Called, Queued, Biting, Leaked;
        [UnityEngine.SerializeField] internal int VaultRow;
        [UnityEngine.SerializeField] internal float VaultTime = -1, VaultDuration;
        internal float PreviousY;
        public bool Alive => Health > 0 && !Leaked;
    }

    public sealed class Shot
    {
        public Snack Kind;
        public DeviceStats Stats;
        public Cell Source;
        public float Distance, Traveled;
        public int Side;
        public float X => Source.Col + Side * Traveled;
        public float Y => Source.Row + (Side == 0 ? Traveled : 0);
        public float Progress => Traveled / Distance;
    }

    public sealed class HoardBattle
    {
        // Y is measured in board rows. Row zero is the top row.
        public const float StartY = HoardBoard.Rows - 1 + 2.2f, GoalY = -.75f;
        internal const float VaultCharge = .18f, VaultLanding = .09f;
        const float VaultApproach = .60f, GuestSpacing = .53f;
        const float SummonY = HoardBoard.Rows - 1 - 3.25f;
        readonly HoardBoard board;
        readonly HoardLevel level;
        readonly EnemyStats[] enemies;
        readonly PerkSet perks;
        readonly List<Arrival> pending = new List<Arrival>();
        readonly List<Guest> guests = new List<Guest>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Guest> movement = new List<Guest>();
        readonly float[] cooldown = new float[HoardBoard.Count];
        readonly float[] durability = new float[HoardBoard.Count];
        readonly float[] slowField = new float[HoardBoard.Count];
        int spawned;
        public float Time { get; private set; }
        public int Pending => pending.Count;
        internal IReadOnlyList<Arrival> PendingArrivals => pending;
        internal float HealthFraction(Guest guest) => guest.Health / enemies[(int)guest.Kind].Health;
        public IReadOnlyList<Guest> Guests => guests;
        public IReadOnlyList<Shot> Shots => shots;
        public bool Complete => Pending == 0 && guests.Count == 0;
        public Action<Guest> ReachedCastle;
        public Action EnemyDefeated;
        public Action<Cell> WallBroken;
        public Action<Shot, Guest> Impact;
        public Action<Shot> Fired;
        public Func<bool> Interrupted;
        public float Durability(Cell cell) => durability[cell.Index];

        [Serializable]
        internal struct SavedShot
        {
            public Snack Kind;
            public DeviceStats Stats;
            public int Source, Side;
            public float Distance, Traveled;

            internal SavedShot(Shot shot)
            {
                Kind = shot.Kind; Stats = shot.Stats; Source = shot.Source.Index; Side = shot.Side;
                Distance = shot.Distance; Traveled = shot.Traveled;
            }

            internal Shot Restore() => new Shot { Kind = Kind, Stats = Stats, Source = Cell.FromIndex(Source),
                Side = Side, Distance = Distance, Traveled = Traveled };
            internal bool Valid => (uint)Source < HoardBoard.Count && (Kind == Snack.Seed || Kind == Snack.Cookie) &&
                Side >= -1 && Side <= 1 && Distance > 0 && Traveled >= 0 && Traveled <= Distance;
        }

        [Serializable]
        internal sealed class SaveState
        {
            public float Time;
            public int Spawned;
            public Arrival[] Pending;
            public Guest[] Guests;
            public SavedShot[] Shots;
            public float[] Cooldown, Durability;

            internal bool Valid => Time >= 0 && Spawned >= 0 && Pending != null && Guests != null && Shots != null &&
                Cooldown?.Length == HoardBoard.Count && Durability?.Length == HoardBoard.Count &&
                !Array.Exists(Pending, entry => (uint)entry.Lane >= HoardBoard.Cols || (uint)entry.Kind > (uint)Neighbor.Raccoon) &&
                !Array.Exists(Guests, guest => guest == null || (uint)guest.Lane >= HoardBoard.Cols ||
                    (uint)guest.Kind > (uint)Neighbor.Raccoon) && !Array.Exists(Shots, shot => !shot.Valid);
        }

        internal SaveState Capture() => new SaveState
        {
            Time = Time, Spawned = spawned, Pending = pending.ToArray(), Guests = guests.ToArray(),
            Shots = shots.ConvertAll(shot => new SavedShot(shot)).ToArray(), Cooldown = cooldown, Durability = durability
        };

        internal void Restore(SaveState save)
        {
            Time = save.Time;
            spawned = save.Spawned;
            pending.Clear();
            pending.AddRange(save.Pending);
            guests.AddRange(save.Guests);
            foreach (SavedShot shot in save.Shots) shots.Add(shot.Restore());
            Array.Copy(save.Cooldown, cooldown, cooldown.Length);
            Array.Copy(save.Durability, durability, durability.Length);
        }

        public HoardBattle(HoardBoard board, HoardLevel level, PerkSet perks, Wave wave)
        {
            this.board = board;
            this.level = level;
            this.perks = perks;
            enemies = level.Neighbors;
            if (wave.Pressure > 0)
            {
                enemies = (EnemyStats[])enemies.Clone();
                for (int i = 0; i < enemies.Length; i++)
                {
                    enemies[i].Health *= 1 + 1.1f * wave.Pressure;
                    enemies[i].Speed *= 1 + .14f * wave.Pressure;
                    enemies[i].Bite *= 1 + .55f * wave.Pressure;
                }
            }
            level.FillSlowField(board, perks, slowField);
            foreach (Arrival arrival in wave.Arrivals)
            {
                for (int i = 0; i < arrival.Count; i++)
                    pending.Add(new Arrival(arrival.Time + i * arrival.Interval, arrival.Lane, arrival.Kind, 1, 0));
            }
            for (int i = 0; i < HoardBoard.Count; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Tile tile = board[cell];
                if (tile.Kind == Snack.Walnut && tile.Level > 0)
                    durability[i] = level.Stats(tile, perks).Durability;
            }
        }

        public void Tick(float delta)
        {
            Time += delta;
            for (int i = 0; i < pending.Count;)
            {
                Arrival arrival = pending[i];
                if (arrival.Time > Time) { i++; continue; }
                EnemyStats stats = enemies[(int)arrival.Kind];
                guests.Add(new Guest { Order = spawned++, Lane = arrival.Lane, Kind = arrival.Kind,
                    Y = StartY, SpawnedAt = Time, Health = stats.Health });
                pending.RemoveAt(i);
            }

            movement.Clear();
            movement.AddRange(guests);
            movement.Sort(FrontFirst);
            Array.Clear(laneFront, 0, laneFront.Length);
            foreach (Guest guest in movement)
            {
                Move(guest, laneFront[guest.Lane], delta);
                if (guest.Alive) laneFront[guest.Lane] = guest;
                if (Interrupted?.Invoke() != true) continue;
                guests.RemoveAll(enemy => !enemy.Alive);
                return;
            }
            FireDevices(delta);
            for (int i = 0; i < shots.Count;)
            {
                if (MoveShot(shots[i], delta)) shots.RemoveAt(i);
                else i++;
            }
            guests.RemoveAll(guest => !guest.Alive);
        }

        readonly Guest[] laneFront = new Guest[HoardBoard.Cols];
        static int FrontFirst(Guest a, Guest b)
        {
            int comparison = a.Y.CompareTo(b.Y);
            return comparison != 0 ? comparison : a.Order.CompareTo(b.Order);
        }

        void Move(Guest guest, Guest leader, float delta)
        {
            guest.PreviousY = guest.Y;
            EnemyStats stats = enemies[(int)guest.Kind];
            guest.HitPulse = Math.Max(0, guest.HitPulse - delta);
            guest.Queued = false;
            guest.Biting = false;

            float speed = stats.Speed * (1 - TerrainSlow(guest, stats.SlowResistance));
            guest.Y = guest.VaultTime >= 0 ? AdvanceVault(guest, delta) : Walk(guest, leader, speed, stats.Bite, delta);
            guest.Slow = TerrainSlow(guest, stats.SlowResistance);
            if (guest.Kind == Neighbor.Raccoon && !guest.Called && guest.Y <= SummonY)
            {
                guest.Called = true;
                if (guest.Lane > 0) pending.Add(new Arrival(Time + .35f, guest.Lane - 1, Neighbor.Mouse, 1, 0));
                if (guest.Lane + 1 < HoardBoard.Cols) pending.Add(new Arrival(Time + .6f, guest.Lane + 1, Neighbor.Mouse, 1, 0));
            }
            if (guest.Y > GoalY) return;
            guest.Leaked = true;
            ReachedCastle?.Invoke(guest);
        }

        float TerrainSlow(Guest guest, float resistance)
        {
            if (guest.VaultTime > VaultCharge && guest.VaultTime < VaultCharge + guest.VaultDuration) return 0;
            var cell = new Cell((int)Math.Floor(guest.Y + .5f), guest.Lane);
            return cell.Valid ? slowField[cell.Index] * (1 - resistance) : 0;
        }

        float Walk(Guest guest, Guest leader, float speed, float bite, float delta)
        {
            float next = guest.Y - speed * delta;
            if (leader != null && next < leader.Y + GuestSpacing)
            {
                next = Math.Min(guest.Y, leader.Y + GuestSpacing);
                guest.Queued = leader.Queued || next == guest.Y;
            }
            for (int row = HoardBoard.Rows - 1; row >= 0; row--)
            {
                var cell = new Cell(row, guest.Lane);
                Tile tile = board[cell];
                if (tile.Stashes || tile.IsSlowDevice) continue;
                bool wall = tile.Kind == Snack.Walnut;
                if (wall && durability[cell.Index] <= 0) continue;
                float stop = row + (wall ? .49f : VaultApproach);
                if (guest.Y < stop || next > stop) continue;
                guest.Queued = true;
                if (wall)
                {
                    guest.Biting = true;
                    durability[cell.Index] -= bite * delta;
                    if (durability[cell.Index] <= 0)
                    {
                        board[cell] = default;
                        WallBroken?.Invoke(cell);
                    }
                }
                // Wait for room to land so a queued guest can finish its jump uninterrupted.
                else if (leader == null || leader.Y + GuestSpacing <= VaultEnd(row))
                {
                    guest.VaultRow = row;
                    guest.VaultTime = 0;
                    guest.VaultDuration = Math.Max(.32f, Math.Min(.57f, .42f / speed));
                }
                return stop;
            }
            return next;
        }

        static float VaultEnd(int row) => row - 1 + VaultApproach;

        static float AdvanceVault(Guest guest, float delta)
        {
            guest.VaultTime += delta;
            float flight = (guest.VaultTime - VaultCharge) / guest.VaultDuration;
            guest.Queued = flight <= 0 || flight >= 1;
            if (flight <= 0) return guest.Y;
            if (guest.VaultTime >= VaultCharge + guest.VaultDuration + VaultLanding) guest.VaultTime = -1;
            return VaultEnd(guest.VaultRow) + (1 - Math.Min(1, flight));
        }

        void FireDevices(float delta)
        {
            for (int i = 0; i < HoardBoard.Count; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Tile tile = board[cell];
                if (tile.Level == 0 || (tile.Kind != Snack.Seed && tile.Kind != Snack.Cookie)) continue;
                cooldown[i] -= delta;
                if (cooldown[i] > 0) continue;
                DeviceStats stats = level.Stats(tile, perks);
                if (stats.ShotSpeed <= 0 || stats.Range <= 0) continue;
                Guest target = Target(tile, cell, stats);
                if (target == null) continue;
                cooldown[i] = stats.Interval;
                int side = Math.Sign(target.Lane - cell.Col);
                var shot = new Shot
                {
                    Kind = tile.Kind, Stats = stats, Source = cell, Side = side,
                    Distance = side == 0 ? stats.Range : Math.Abs(target.Lane - cell.Col)
                };
                shots.Add(shot);
                Fired?.Invoke(shot);
            }
        }

        static bool InFireZone(Tile tile, Cell source, int lane, float y, DeviceStats stats)
        {
            float ahead = y - source.Row;
            if (ahead <= 0) return false;
            int sideways = lane - source.Col;
            return tile.Kind == Snack.Seed ? sideways == 0 && ahead <= stats.Range :
                sideways * tile.CookieSide > 0 && Math.Abs(sideways) <= stats.Range && ahead <= stats.AimDepth;
        }

        Guest Target(Tile tile, Cell source, DeviceStats stats)
        {
            Guest best = null;
            foreach (Guest guest in guests)
            {
                if (!guest.Alive || !InFireZone(tile, source, guest.Lane, guest.Y, stats)) continue;
                if (best == null || FrontFirst(guest, best) < 0) best = guest;
            }
            return best;
        }

        bool MoveShot(Shot shot, float delta)
        {
            float start = shot.Y;
            shot.Traveled = Math.Min(shot.Distance, shot.Traveled + shot.Stats.ShotSpeed * delta);
            if (shot.Kind == Snack.Seed)
            {
                Guest hit = null;
                foreach (Guest guest in guests)
                {
                    if (!guest.Alive || guest.Lane != shot.Source.Col || guest.Y <= shot.Source.Row ||
                        guest.Y > shot.Y || guest.PreviousY < start) continue;
                    if (hit == null || FrontFirst(guest, hit) < 0) hit = guest;
                }
                if (hit == null) return shot.Traveled >= shot.Distance;
                Hit(hit, shot.Stats.Damage);
                Impact?.Invoke(shot, hit);
                return true;
            }
            if (shot.Traveled < shot.Distance) return false;
            float radiusSquared = shot.Stats.Splash * shot.Stats.Splash;
            foreach (Guest guest in guests)
            {
                if (!guest.Alive || guest.Y <= shot.Source.Row ||
                    (guest.Lane - shot.Source.Col) * shot.Side <= 0) continue;
                float x = guest.Lane - shot.X, y = guest.Y - shot.Y;
                if (x * x + y * y <= radiusSquared) Hit(guest, shot.Stats.Damage);
            }
            Impact?.Invoke(shot, null);
            return true;
        }

        void Hit(Guest guest, float damage)
        {
            guest.Health -= damage;
            guest.HitPulse = .19f;
            if (guest.Health <= 0) EnemyDefeated?.Invoke();
        }
    }
}
