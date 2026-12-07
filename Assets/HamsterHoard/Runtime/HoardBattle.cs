using System;
using System.Collections.Generic;

namespace HamsterHoard
{
    public sealed class Guest
    {
        public int Order, Lane;
        public Neighbor Kind;
        public float Y, SpawnedAt, Health, Slow, SlowUntil, HitPulse;
        public bool Called, Queued, Biting, Leaked;
        internal int VaultRow;
        internal float VaultTime = -1, VaultDuration;
        public bool Alive => Health > 0 && !Leaked;
    }

    public sealed class Shot
    {
        public const float MuzzleOffset = .20f;
        public Snack Kind;
        public Guest Target;
        public DeviceStats Stats;
        public Cell Source;
        public float X, Y, Traveled, DirectionX, DirectionY;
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
        readonly PerkSet perks;
        readonly List<Arrival> pending = new List<Arrival>();
        readonly List<Guest> guests = new List<Guest>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Guest> movement = new List<Guest>();
        readonly float[] cooldown = new float[HoardBoard.Count];
        readonly float[] durability = new float[HoardBoard.Count];
        int spawned;
        public float Time { get; private set; }
        public int Pending => pending.Count;
        public IReadOnlyList<Guest> Guests => guests;
        public IReadOnlyList<Shot> Shots => shots;
        public bool Complete => Pending == 0 && guests.Count == 0;
        public Action<Guest> ReachedCastle;
        public Action<Cell> WallBroken;
        public Action<Snack, Guest> Impact;
        public Action<Cell, Guest> Fired;
        public Func<bool> Interrupted;
        public float Durability(Cell cell) => durability[cell.Index];

        public HoardBattle(HoardBoard board, HoardLevel level, PerkSet perks, Wave wave)
        {
            this.board = board;
            this.level = level;
            this.perks = perks;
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
                EnemyStats stats = level.Neighbors[(int)arrival.Kind];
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
            EnemyStats stats = level.Neighbors[(int)guest.Kind];
            guest.HitPulse = Math.Max(0, guest.HitPulse - delta);
            if (Time >= guest.SlowUntil) guest.Slow = 0;
            guest.Queued = false;
            guest.Biting = false;

            float speed = stats.Speed * Math.Max(.35f, 1 - guest.Slow);
            guest.Y = guest.VaultTime >= 0 ? AdvanceVault(guest, delta) : Walk(guest, leader, speed, stats.Bite, delta);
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
                if (tile.Level == 0) continue;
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
                if (tile.Level == 0 || tile.Kind == Snack.Walnut) continue;
                cooldown[i] -= delta;
                if (cooldown[i] > 0) continue;
                DeviceStats stats = level.Stats(tile, perks);
                Guest target = Target(cell.Col, cell.Row, stats.Range);
                Guest side = null;
                if (tile.Kind == Snack.Seed && tile.Level == 3)
                {
                    side = Target(cell.Col - 1, cell.Row, stats.Range);
                    Guest right = Target(cell.Col + 1, cell.Row, stats.Range);
                    if (right != null && (side == null || FrontFirst(right, side) < 0)) side = right;
                }
                if (target == null && side == null) continue;
                cooldown[i] = stats.Interval;
                if (target != null) Launch(tile.Kind, stats, cell, target);
                if (side != null)
                {
                    stats.Damage *= .45f;
                    Launch(tile.Kind, stats, cell, side);
                }
            }
        }

        Guest Target(int lane, float row, float range)
        {
            Guest best = null;
            foreach (Guest guest in guests)
            {
                if (!guest.Alive || guest.Lane != lane || Math.Abs(guest.Y - row) > range) continue;
                if (best == null || FrontFirst(guest, best) < 0) best = guest;
            }
            return best;
        }

        void Launch(Snack kind, DeviceStats stats, Cell cell, Guest target)
        {
            float dx = target.Lane - cell.Col, dy = target.Y - cell.Row;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            float directionX = distance > 0 ? dx / distance : 0;
            float directionY = distance > 0 ? dy / distance : 1;
            float offset = Math.Min(Shot.MuzzleOffset, distance);
            shots.Add(new Shot { Kind = kind, Stats = stats, Target = target, Source = cell,
                X = cell.Col + directionX * offset, Y = cell.Row + directionY * offset,
                DirectionX = directionX, DirectionY = directionY, Traveled = offset });
            Fired?.Invoke(cell, target);
        }

        bool MoveShot(Shot shot, float delta)
        {
            Guest target = shot.Target;
            if (!target.Alive) return true;
            float dx = target.Lane - shot.X, dy = target.Y - shot.Y;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            float limit = shot.Stats.ShotSpeed * delta;
            if (distance > limit)
            {
                shot.DirectionX = dx / distance;
                shot.DirectionY = dy / distance;
                shot.X += shot.DirectionX * limit;
                shot.Y += shot.DirectionY * limit;
                shot.Traveled += limit;
                return false;
            }

            Hit(target, shot.Stats);
            if (shot.Stats.Splash > 0)
            {
                foreach (Guest guest in guests)
                {
                    if (guest == target || !guest.Alive) continue;
                    float x = guest.Lane - target.Lane, y = guest.Y - target.Y;
                    if (x * x + y * y <= shot.Stats.Splash * shot.Stats.Splash) Hit(guest, shot.Stats);
                }
            }
            Impact?.Invoke(shot.Kind, target);
            return true;
        }

        void Hit(Guest guest, DeviceStats stats)
        {
            guest.Health -= stats.Damage;
            guest.HitPulse = .19f;
            if (stats.Slow <= 0) return;
            guest.Slow = Math.Max(guest.Slow, stats.Slow);
            guest.SlowUntil = Math.Max(guest.SlowUntil, Time + stats.Duration);
        }
    }
}
