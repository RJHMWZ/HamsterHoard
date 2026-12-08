using System;

namespace HamsterHoard
{
    static class HoardEndless
    {
        internal static Wave Create(int index, int seed)
        {
            const int patternCount = 6;
            int cycle = index / patternCount;
            int extra = Math.Min(3, cycle / 2);
            int center = cycle % 3 + 2;
            int edge = cycle == 0 ? 1 : 0;
            bool mirror = (cycle & 1) != (seed & 1);

            Arrival Group(float time, int lane, Neighbor kind, int count = 1, float interval = 0) =>
                new Arrival(time, mirror ? HoardBoard.Cols - 1 - lane : lane, kind, count, interval);

            Wave wave;
            switch (index % patternCount)
            {
                case 0:
                    // A short wave after the boss, with enough separation to turn cookie launchers between groups.
                    wave = new Wave(
                        Group(.4f, center, Neighbor.Mouse, 4 + extra, .83f),
                        Group(3.5f, center + 3, Neighbor.Mouse, 3 + extra, .9f),
                        Group(6f, center + 2, Neighbor.Squirrel, 2, 1.05f));
                    break;
                case 1:
                    wave = new Wave(
                        Group(.45f, center + 1, Neighbor.Squirrel, 3 + extra, .95f),
                        Group(3.2f, center - 1, Neighbor.Squirrel, 2 + extra, .95f),
                        Group(6.3f, center + 2, Neighbor.Squirrel, 2, 1.05f));
                    break;
                case 2:
                    // Start the slow turtles early so the faster group catches up behind them.
                    wave = new Wave(
                        Group(.35f, center, Neighbor.Turtle, 2 + extra / 2, 2.25f),
                        Group(2.5f, center, Neighbor.Mouse, 4 + extra, .7f),
                        Group(4.2f, center + 1, Neighbor.Turtle),
                        Group(6.1f, center + 1, Neighbor.Squirrel, 3 + extra, .95f));
                    break;
                case 3:
                    wave = new Wave(
                        Group(.35f, center, Neighbor.Mouse, 6 + extra, .58f),
                        Group(1.2f, center + 1, Neighbor.Mouse, 5 + extra, .66f),
                        Group(5.8f, center + 2, Neighbor.Mouse, 4 + extra, .82f));
                    break;
                case 4:
                    wave = new Wave(
                        Group(.4f, edge, Neighbor.Turtle, 1 + extra / 2, 2.2f),
                        Group(2.3f, HoardBoard.Cols - 1 - edge, Neighbor.Squirrel, 3 + extra, 1.15f),
                        Group(4.3f, center + 1, Neighbor.Mouse, 3 + extra, .86f));
                    break;
                default:
                    wave = new Wave(
                        Group(.55f, center + 1, Neighbor.Raccoon, cycle >= 2 ? 2 : 1, 6.5f),
                        Group(1.1f, center, Neighbor.Mouse, 4 + extra, .87f),
                        Group(2.9f, center + 2, Neighbor.Squirrel, 3 + extra, 1.05f),
                        Group(7.1f, center + 1, Neighbor.Turtle));
                    break;
            }

            // Increase pressure across cycles while keeping moves and counters readable at high waves.
            wave.Pressure = index / (index + 24f);
            return wave;
        }
    }
}
