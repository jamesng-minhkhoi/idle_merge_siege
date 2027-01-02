using System;
using System.Collections.Generic;
using IMS.Domain;

namespace IMS.App
{
    public enum GameState
    {
        Map = 0,
        Scout = 1,
        Draft = 2,
        Field = 3,
        Siege = 4,
        Result = 5
    }

    public sealed class SquadInitDto
    {
        public int Id { get; set; }
        public string UnitId { get; set; }
        public int Tier { get; set; }
        public int Slot { get; set; }
    }

    public sealed class ProgressDto
    {
        public Dictionary<string, int> BestStars { get; set; }
        public Dictionary<string, int> BestPercent { get; set; }
        public List<string> Receipts { get; set; }
        public int Coins { get; set; }
        public List<string> OwnedCosmetics { get; set; }
        public List<string> ActiveCosmetics { get; set; }
        public List<string> SeenUnlocks { get; set; }
        public long LastClaimUtc { get; set; }
        public long LastKnownUtc { get; set; }

        public static ProgressDto FromDomain(ProgressState state)
        {
            return new ProgressDto
            {
                BestStars = new Dictionary<string, int>(state.BestStars, StringComparer.Ordinal),
                BestPercent = new Dictionary<string, int>(state.BestPercent, StringComparer.Ordinal),
                Receipts = new List<string>(state.Receipts),
                Coins = state.Coins,
                OwnedCosmetics = new List<string>(state.OwnedCosmetics),
                ActiveCosmetics = new List<string>(state.ActiveCosmetics),
                SeenUnlocks = new List<string>(state.SeenUnlocks),
                LastClaimUtc = state.LastClaimUtc,
                LastKnownUtc = state.LastKnownUtc
            };
        }

        public ProgressState ToDomain()
        {
            var state = new ProgressState(Coins);
            if (BestStars != null)
            {
                foreach (KeyValuePair<string, int> kv in BestStars)
                {
                    state.BestStars[kv.Key] = kv.Value;
                }
            }
            if (BestPercent != null)
            {
                foreach (KeyValuePair<string, int> kv in BestPercent)
                {
                    state.BestPercent[kv.Key] = kv.Value;
                }
            }
            if (Receipts != null)
            {
                for (int i = 0; i < Receipts.Count; i++)
                {
                    if (!string.IsNullOrEmpty(Receipts[i]))
                    {
                        state.Receipts.Add(Receipts[i]);
                    }
                }
            }
            if (OwnedCosmetics != null)
            {
                for (int i = 0; i < OwnedCosmetics.Count; i++)
                {
                    if (!string.IsNullOrEmpty(OwnedCosmetics[i]))
                    {
                        state.OwnedCosmetics.Add(OwnedCosmetics[i]);
                    }
                }
            }
            if (ActiveCosmetics != null)
            {
                for (int i = 0; i < ActiveCosmetics.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ActiveCosmetics[i]))
                    {
                        state.ActiveCosmetics.Add(ActiveCosmetics[i]);
                    }
                }
            }
            if (SeenUnlocks == null)
            {
                state.SeenUnlocksInitialized = false;
            }
            else
            {
                state.SeenUnlocksInitialized = true;
                for (int i = 0; i < SeenUnlocks.Count; i++)
                {
                    if (!string.IsNullOrEmpty(SeenUnlocks[i]))
                    {
                        state.SeenUnlocks.Add(SeenUnlocks[i]);
                    }
                }
            }
            state.LastClaimUtc = LastClaimUtc;
            state.LastKnownUtc = LastKnownUtc;
            return state;
        }
    }

    public sealed class SaveData
    {
        public const int CurrentSchemaVersion = 1;

        /// <summary>Rules of the saved battle. Saves written before QA V1 lack the field and read as 0.</summary>
        public const int LegacyCombatRules = 0, QaV1CombatRules = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public int CombatRules { get; set; }
        public string ContentVersion { get; set; }
        public GameState State { get; set; }
        public string CurrentNodeId { get; set; }
        public List<string> SelectedPacks { get; set; }
        public List<string> UnlockedSnapshot { get; set; }
        public DraftSnapshot Draft { get; set; }
        public List<SquadInitDto> DeployedSquads { get; set; }
        public int CurrentFieldTick { get; set; }
        public int CurrentSiegeBeat { get; set; }
        public int LastCoinsPaid { get; set; }
        public ProgressDto Progress { get; set; }
        public Dictionary<string, bool> TutorialState { get; set; }
    }
}
