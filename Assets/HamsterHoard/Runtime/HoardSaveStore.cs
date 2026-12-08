using System;
using UnityEngine;

namespace HamsterHoard
{
    [Serializable]
    internal struct SavedTile
    {
        public Snack Kind;
        public int Level;
        public bool FacesLeft;

        internal SavedTile(Tile tile)
        { Kind = tile.Kind; Level = tile.Level; FacesLeft = tile.FacesLeft; }

        internal bool Valid => (uint)Kind <= (uint)Snack.SwapBox && (uint)Level <= Tile.MaxLevel &&
            (Kind != Snack.Empty || Level == 0);
    }

    [Serializable]
    internal sealed class HoardRunSave
    {
        internal const int CurrentVersion = 1;
        public int Version;
        public int WaveIndex, CastleHealth, Swaps, Guide, Seed, BoardDraws, CardDraws;
        public double PlaySeconds;
        public long LastPlayedUtc;
        public HoardPhase Phase;
        public SavedTile[] Tiles;
        public Perk[] Permanent, Hand;
        public int WaveBonus = -1;
        public HoardBattle.SaveState Battle;

        internal bool Valid
        {
            get
            {
                if (Version != CurrentVersion || WaveIndex < 0 || WaveIndex == int.MaxValue ||
                    (uint)CastleHealth > HoardGame.CastleMaxHealth || (CastleHealth == 0) != (Phase == HoardPhase.Lost) ||
                    Swaps < 0 || (uint)Guide > 3 || BoardDraws < 0 || CardDraws < 0 ||
                    double.IsNaN(PlaySeconds) || double.IsInfinity(PlaySeconds) || PlaySeconds < 0 ||
                    LastPlayedUtc <= 0 || LastPlayedUtc > DateTime.MaxValue.Ticks ||
                    Tiles == null || Tiles.Length != HoardBoard.Count || Array.Exists(Tiles, tile => !tile.Valid) ||
                    Permanent == null || Array.Exists(Permanent, perk => (uint)perk >= (uint)Perk.Restore) ||
                    WaveBonus != -1 && (WaveBonus < (int)Perk.ReserveSwaps || WaveBonus > (int)Perk.Reinforce))
                    return false;
                return Phase switch
                {
                    HoardPhase.Prepare => Swaps > 0,
                    HoardPhase.Battle => Battle != null && Battle.Valid,
                    HoardPhase.Perk => Hand != null && Hand.Length == 3 &&
                        !Array.Exists(Hand, perk => (uint)perk > (uint)Perk.Reinforce),
                    HoardPhase.Lost => true,
                    _ => false
                };
            }
        }
    }

    internal sealed class HoardSaveStore
    {
        public const int Slots = 3;
        readonly string prefix;
        internal HoardSaveStore(string prefix = "HamsterHoard.Run.") { this.prefix = prefix; }
        string Key(int slot) => prefix + slot;
        internal bool Exists(int slot) => ValidSlot(slot) && PlayerPrefs.HasKey(Key(slot));
        internal static bool ValidSlot(int slot) => (uint)slot < Slots;

        internal HoardRunSave Read(int slot)
        {
            if (!Exists(slot)) return null;
            try
            {
                HoardRunSave save = JsonUtility.FromJson<HoardRunSave>(PlayerPrefs.GetString(Key(slot)));
                return save != null && save.Valid ? save : null;
            }
            catch (ArgumentException) { return null; }
        }

        internal void Write(int slot, HoardRunSave save)
        {
            PlayerPrefs.SetString(Key(slot), JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }
    }
}
