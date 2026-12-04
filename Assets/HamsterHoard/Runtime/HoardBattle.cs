using System;
using System.Collections.Generic;

namespace HamsterHoard
{
    public sealed class Guest
    {
        public int Order, Lane;
        public Neighbor Kind;
        public float Y, Health, MaxHealth, Slow, SlowUntil, HitPulse;
        public bool Called, Queued, Leaked;
        public bool Alive => Health > 0 && !Leaked;
    }

    public sealed class Shot
    {
        public Snack Kind;
        public Guest Target;
        public DeviceStats Stats;
        public Cell Source;
        public float X, Y, LaunchDistance, Traveled;
    }

    public sealed class HoardBattle
    {
        public const float StartY = -.62f, GoalY = 7.08f;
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
        public Action<Guest, int> Stolen;
        public Action<Cell> WallBroken;
        public Action<Snack, float, float> Impact;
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
                    Y = StartY, Health = stats.Health, MaxHealth = stats.Health });
                pending.RemoveAt(i);
            }

            movement.Clear();
            movement.AddRange(guests);
            movement.Sort(FrontFirst);
            Guest[] queued = laneFront;
            Array.Clear(queued, 0, queued.Length);
            foreach (Guest guest in movement)
            {
                Move(guest, queued[guest.Lane], delta);
                if (guest.Queued) queued[guest.Lane] = guest;
                if (Interrupted?.Invoke() == true) return;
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
            int comparison = b.Y.CompareTo(a.Y);
            return comparison != 0 ? comparison : a.Order.CompareTo(b.Order);
        }

        void Move(Guest guest, Guest queued, float delta)
        {
            EnemyStats stats = level.Neighbors[(int)guest.Kind];
            guest.HitPulse = Math.Max(0, guest.HitPulse - delta);
            if (Time >= guest.SlowUntil) guest.Slow = 0;
            float next = guest.Y + stats.Speed * Math.Max(.35f, 1 - guest.Slow) * delta;
            guest.Queued = false;

            if (queued != null && next > queued.Y - .53f)
            {
                next = Math.Max(guest.Y, queued.Y - .53f);
                guest.Queued = true;
            }
            else
            {
                for (int row = 0; row < HoardBoard.Rows; row++)
                {
                    var cell = new Cell(row, guest.Lane);
                    float stop = row - .49f;
                    if (durability[cell.Index] <= 0 || guest.Y > stop || next < stop) continue;
                    next = stop;
                    guest.Queued = true;
                    durability[cell.Index] -= stats.Bite * delta;
                    if (durability[cell.Index] <= 0)
                    {
                        board[cell] = default;
                        WallBroken?.Invoke(cell);
                    }
                    break;
                }
            }

            guest.Y = next;
            if (guest.Kind == Neighbor.Raccoon && !guest.Called && next >= 3.25f)
            {
                guest.Called = true;
                if (guest.Lane > 0) pending.Add(new Arrival(Time + .35f, guest.Lane - 1, Neighbor.Mouse, 1, 0));
                if (guest.Lane + 1 < HoardBoard.Cols) pending.Add(new Arrival(Time + .6f, guest.Lane + 1, Neighbor.Mouse, 1, 0));
            }
            if (next < GoalY) return;
            guest.Leaked = true;
            Stolen?.Invoke(guest, stats.Theft);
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
                Fired?.Invoke(cell, target ?? side);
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
            shots.Add(new Shot { Kind = kind, Stats = stats, Source = cell, X = cell.Col, Y = cell.Row, Target = target,
                LaunchDistance = (float)Math.Sqrt(dx * dx + dy * dy) });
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
                shot.X += dx * limit / distance;
                shot.Y += dy * limit / distance;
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
            Impact?.Invoke(shot.Kind, target.Lane, target.Y);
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
