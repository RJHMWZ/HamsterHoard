using UnityEngine;

namespace HamsterHoard
{
    [System.Serializable]
    public sealed class SnackArt
    {
        public Sprite Snack;
        public Sprite[] Devices;
        public Sprite Projectile;
        public Sprite Impact;
    }

    [CreateAssetMenu(menuName = "Hamster Hoard/Visuals")]
    public sealed class HoardVisuals : ScriptableObject
    {
        public SnackArt Seed, Cookie, Jelly, Walnut, Star;
        public Sprite Hamster, HamsterHug, Jar, JarFill, Backdrop, Panel, Outline, Spark;
        public Sprite FieldMat, EntryArrow, LaneTrace, ContactShadow;
        public Sprite Castle, Flag;
        public Sprite[] Chests;
        public Sprite BuildFoot, Muzzle, JellyRing;
        public Sprite Mouse, Squirrel, Turtle, Raccoon;
        public Sprite[] MouseRunUp;

        public SnackArt Family(Snack kind)
        {
            switch (kind)
            {
                case Snack.Seed: return Seed;
                case Snack.Cookie: return Cookie;
                case Snack.Jelly: return Jelly;
                case Snack.Walnut: return Walnut;
                default: return Star;
            }
        }

        public Sprite Tile(Tile tile)
        {
            if (tile.Kind == Snack.Empty) return null;
            SnackArt art = Family(tile.Kind);
            if (art == null) return Spark;
            if (tile.Level == 0) return art.Snack ? art.Snack : Spark;
            if (art.Devices != null && tile.Level <= art.Devices.Length && art.Devices[tile.Level - 1])
                return art.Devices[tile.Level - 1];
            return art.Snack ? art.Snack : Spark;
        }

        public Sprite Enemy(Neighbor neighbor, int runFrame = -1)
        {
            switch (neighbor)
            {
                case Neighbor.Mouse:
                    if (runFrame >= 0 && MouseRunUp != null && MouseRunUp.Length > 0)
                    {
                        Sprite frame = MouseRunUp[runFrame % MouseRunUp.Length];
                        if (frame) return frame;
                    }
                    return Mouse;
                case Neighbor.Squirrel: return Squirrel;
                case Neighbor.Turtle: return Turtle;
                default: return Raccoon;
            }
        }
    }
}
