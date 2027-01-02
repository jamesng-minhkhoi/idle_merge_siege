using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using IMS.Domain;

namespace IMS.Solver
{
    internal enum ActionKind
    {
        Buy = 0,
        MoveOrMerge = 1
    }

    internal struct DraftAction
    {
        public ActionKind Kind;
        public int OfferIndex;
        public CellRef From;
        public CellRef To;

        public static DraftAction Buy(int offerIndex)
        {
            return new DraftAction
            {
                Kind = ActionKind.Buy,
                OfferIndex = offerIndex
            };
        }

        public static DraftAction MoveOrMerge(CellRef from, CellRef to)
        {
            return new DraftAction
            {
                Kind = ActionKind.MoveOrMerge,
                From = from,
                To = to
            };
        }

        public string Format()
        {
            if (Kind == ActionKind.Buy)
            {
                return "B" + OfferIndex.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            return "M:" + From.ToString() + ">" + To.ToString();
        }
    }

    internal sealed class SolutionRecord
    {
        public string Signature;
        public string RoleSet;
        public List<DraftAction> Actions;
        public int Stars;
        public bool Won;
        public bool FieldWon;
        public int FieldTicks;
        public int SiegeBeats;
        public int Percent;
        public int LivingPlayers;
        public int ClearedEnemies;
        public int SiegeProgress;
    }

    internal sealed class PackRowResult
    {
        public string NodeId;
        public int Level;
        public NodeCategory Category;
        public string PacksLabel;
        public double NoviceWin;
        public double NormalWin;
        public int BestStars;
        public int DistinctSolutions;
        public int DistinctRoleSets;
        public double MedianFieldTicks;
        public double TimeoutRateNormal;
        public double MedianSiegeBeats;
        public string ExampleActions;
        public List<string> SolutionSignatures;
        public long BattlesRun;
    }

    internal sealed class NodeSolveResult
    {
        public string NodeId;
        public int Level;
        public NodeCategory Category;
        public List<PackRowResult> Rows;
        public int NodeBestStars;
        public int NodeDistinctSolutions;
        public double NodeBestNormalWin;
    }

    internal sealed class SolverOptions
    {
        public int FromLevel = 1;
        public int ToLevel = int.MaxValue;
        public int Budget = 4000;
        public string OutPath;
        public string Profile = "legacy";
        public string[] Nodes;
    }

    internal static class SolverUtil
    {
        public const int MaxDistinctSolutions = 10;

        public static uint DeriveSeed(string contentVersion, string nodeId, IReadOnlyList<Faction> packs, string tag)
        {
            string packKey = FormatPacks(packs);
            string raw = string.Concat(contentVersion ?? "v1", "|", nodeId, "|", packKey, "|", tag);
            byte[] bytes = Encoding.UTF8.GetBytes(raw);
            byte[] hash;
            using (SHA256 sha = SHA256.Create())
            {
                hash = sha.ComputeHash(bytes);
            }
            uint seed = (uint)hash[0]
                | ((uint)hash[1] << 8)
                | ((uint)hash[2] << 16)
                | ((uint)hash[3] << 24);
            return seed == 0u ? 1u : seed;
        }

        public static string FormatPacks(IReadOnlyList<Faction> packs)
        {
            var names = new string[packs.Count];
            for (int i = 0; i < packs.Count; i++)
            {
                names[i] = packs[i].ToString();
            }
            Array.Sort(names, StringComparer.Ordinal);
            return string.Join("+", names);
        }

        public static string FormatActions(IReadOnlyList<DraftAction> actions)
        {
            if (actions == null || actions.Count == 0)
            {
                return string.Empty;
            }
            var parts = new string[actions.Count];
            for (int i = 0; i < actions.Count; i++)
            {
                parts[i] = actions[i].Format();
            }
            return string.Join(";", parts);
        }

        public static string ComputeSignature(DraftSession session)
        {
            List<DraftSquad> deployed = session.GetDeployedBoardSquads();
            var items = new List<string>(deployed.Count);
            for (int i = 0; i < deployed.Count; i++)
            {
                DraftSquad s = deployed[i];
                items.Add(s.UnitId + ":T" + s.Tier.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            items.Sort(StringComparer.Ordinal);
            return string.Join(",", items.ToArray());
        }

        public static string ComputeRoleSet(ContentCatalog catalog, DraftSession session)
        {
            List<DraftSquad> deployed = session.GetDeployedBoardSquads();
            var roleSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < deployed.Count; i++)
            {
                UnitDef unit = catalog.GetUnit(deployed[i].UnitId);
                if (unit != null)
                {
                    roleSet.Add(unit.Role.ToString());
                }
            }
            var sorted = new List<string>(roleSet);
            sorted.Sort(StringComparer.Ordinal);
            return string.Join(",", sorted.ToArray());
        }

        public static double ComputeMedian(List<int> values)
        {
            if (values == null || values.Count == 0)
            {
                return 0.0;
            }
            var copy = new List<int>(values);
            copy.Sort();
            int mid = copy.Count / 2;
            if (copy.Count % 2 == 1)
            {
                return copy[mid];
            }
            return (copy[mid - 1] + copy[mid]) * 0.5;
        }

        public static double ComputeMedian(List<double> values)
        {
            if (values == null || values.Count == 0)
            {
                return 0.0;
            }
            var copy = new List<double>(values);
            copy.Sort();
            int mid = copy.Count / 2;
            if (copy.Count % 2 == 1)
            {
                return copy[mid];
            }
            return (copy[mid - 1] + copy[mid]) * 0.5;
        }

        public static bool IsBetterResult(BattleResult candidate, SolutionRecord current)
        {
            if (current == null)
            {
                return true;
            }
            if (candidate.Stars != current.Stars) return candidate.Stars > current.Stars;
            if (candidate.Won != current.Won) return candidate.Won;
            if (candidate.FieldWon != current.FieldWon) return candidate.FieldWon;
            if (candidate.Percent != current.Percent) return candidate.Percent > current.Percent;
            if (candidate.LivingPlayers != current.LivingPlayers) return candidate.LivingPlayers > current.LivingPlayers;
            if (candidate.ClearedEnemies != current.ClearedEnemies) return candidate.ClearedEnemies > current.ClearedEnemies;
            if (candidate.SiegeProgress != current.SiegeProgress) return candidate.SiegeProgress > current.SiegeProgress;
            if (candidate.FieldTicks != current.FieldTicks) return candidate.FieldTicks < current.FieldTicks;
            if (candidate.SiegeBeats != current.SiegeBeats) return candidate.SiegeBeats < current.SiegeBeats;
            return false;
        }

        public static bool IsBetterResult(BattleResult candidate, BattleResult current)
        {
            if (current == null)
            {
                return true;
            }
            if (candidate.Stars != current.Stars) return candidate.Stars > current.Stars;
            if (candidate.Won != current.Won) return candidate.Won;
            if (candidate.FieldWon != current.FieldWon) return candidate.FieldWon;
            if (candidate.Percent != current.Percent) return candidate.Percent > current.Percent;
            if (candidate.LivingPlayers != current.LivingPlayers) return candidate.LivingPlayers > current.LivingPlayers;
            if (candidate.ClearedEnemies != current.ClearedEnemies) return candidate.ClearedEnemies > current.ClearedEnemies;
            if (candidate.SiegeProgress != current.SiegeProgress) return candidate.SiegeProgress > current.SiegeProgress;
            if (candidate.FieldTicks != current.FieldTicks) return candidate.FieldTicks < current.FieldTicks;
            if (candidate.SiegeBeats != current.SiegeBeats) return candidate.SiegeBeats < current.SiegeBeats;
            return false;
        }

        public static SolutionRecord MakeRecord(ContentCatalog catalog, DraftSession session, List<DraftAction> actions, BattleResult result)
        {
            return new SolutionRecord
            {
                Signature = ComputeSignature(session),
                RoleSet = ComputeRoleSet(catalog, session),
                Actions = new List<DraftAction>(actions),
                Stars = result.Stars,
                Won = result.Won,
                FieldWon = result.FieldWon,
                FieldTicks = result.FieldTicks,
                SiegeBeats = result.SiegeBeats,
                Percent = result.Percent,
                LivingPlayers = result.LivingPlayers,
                ClearedEnemies = result.ClearedEnemies,
                SiegeProgress = result.SiegeProgress
            };
        }

        public static void ReplayAndVerify(
            ContentCatalog catalog,
            NodeDef node,
            IReadOnlyList<Faction> packs,
            IReadOnlyList<string> unlockedUnits,
            SolutionRecord expected)
        {
            string packLabel = FormatPacks(packs);
            var session = new DraftSession(catalog, node, packs, unlockedUnits);
            for (int i = 0; i < expected.Actions.Count; i++)
            {
                DraftAction a = expected.Actions[i];
                DraftResult dr = a.Kind == ActionKind.Buy
                    ? session.Buy(a.OfferIndex)
                    : session.MoveOrMerge(a.From, a.To);
                if (!dr.Success)
                {
                    throw new InvalidOperationException(
                        "Replay action failed on " + node.Id + " [" + packLabel + "] at step " + i
                        + " (" + a.Format() + "): " + dr.Code + " - " + dr.Message);
                }
            }

            if (!session.CanStartBattle)
            {
                throw new InvalidOperationException(
                    "Replay cannot start battle on " + node.Id + " [" + packLabel + "]: no deployed board squads.");
            }

            BattleResult actual = BattleRunner.RunFromDraft(catalog, session, NodeSolver.Profile);
            string actualSig = ComputeSignature(session);

            if (actual.Stars != expected.Stars
                || actual.Won != expected.Won
                || actual.FieldWon != expected.FieldWon
                || actual.FieldTicks != expected.FieldTicks
                || actual.SiegeBeats != expected.SiegeBeats
                || actual.Percent != expected.Percent
                || actual.LivingPlayers != expected.LivingPlayers
                || actual.ClearedEnemies != expected.ClearedEnemies
                || actual.SiegeProgress != expected.SiegeProgress
                || !string.Equals(actualSig, expected.Signature, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Replay mismatch on " + node.Id + " [" + packLabel + "]. "
                    + "Expected stars=" + expected.Stars + " won=" + expected.Won + " ticks=" + expected.FieldTicks
                    + " beats=" + expected.SiegeBeats + " pct=" + expected.Percent + " sig=[" + expected.Signature + "]; "
                    + "Actual stars=" + actual.Stars + " won=" + actual.Won + " ticks=" + actual.FieldTicks
                    + " beats=" + actual.SiegeBeats + " pct=" + actual.Percent + " sig=[" + actualSig + "].");
            }
        }
    }
}
