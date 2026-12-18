using UnityEngine;
using UnityEngine.Serialization;

namespace HamsterHoard
{
    [System.Serializable]
    public sealed class SnackArt
    {
        public Sprite Snack;
        public Sprite[] Devices;
    }

    [CreateAssetMenu(menuName = "Hamster Hoard/Visuals")]
    public sealed class HoardVisuals : ScriptableObject
    {
        public SnackArt Seed, Cookie, Jelly, Walnut;
        [FormerlySerializedAs("Hamster")] public Sprite HamsterIdle;
        [FormerlySerializedAs("HamsterHug")] public Sprite HamsterWorried;
        public Sprite HamsterCute, HamsterSleep, HamsterStrict, HamsterSurprised, HamsterHappy, HamsterBigHappy;
        public Sprite FieldMat, Castle, EntryTabClosed, EntryTabOpen, KeyArt;
        public Sprite Wordmark, Rail, Logbook, FieldGuide, Helm, Leave, Lock, Start;
        // In Perk enum order, then Neighbor enum order.
        public Sprite[] Perks, Scouts;
        public Sprite[] Chests;
        [FormerlySerializedAs("MouseRunUp")] public Sprite[] Invaders;
        public AudioClip[] MergeSounds;
        public AudioClip MusicLoop;

        public SnackArt Family(Snack kind)
        {
            switch (kind)
            {
                case Snack.Seed: return Seed;
                case Snack.Cookie: return Cookie;
                case Snack.Jelly: return Jelly;
                case Snack.Walnut: return Walnut;
                default: return null;
            }
        }

        public Sprite Tile(Tile tile)
        {
            if (tile.Kind == Snack.Empty) return null;
            if (tile.Kind == Snack.SwapBox) return Chests[tile.Level];
            SnackArt art = Family(tile.Kind);
            return tile.Level == 0 ? art.Snack : art.Devices[tile.Level - 1];
        }

        public Sprite Enemy(Neighbor kind) => Invaders[(int)kind];
    }
}
