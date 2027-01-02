using System.Collections.Generic;
using System.IO;
using IMS.App;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    public sealed class ThreeStarTests
    {
        [Test]
        public void EveryCampaignFort_HasALegalThreeStarReplay()
        {
            var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName, "Tools/Solver/reserve-solutions.txt")))
                root = root.Parent;
            Assert.NotNull(root, "Cannot locate reserve solutions");

            var book = new SolutionBook(File.ReadAllText(Path.Combine(root.FullName, "Assets/Resources/Content/solutions.txt"))
                + "\n" + File.ReadAllText(Path.Combine(root.FullName, "Tools/Solver/reserve-solutions.txt")));
            var catalog = TestContentHelper.LoadCatalog();
            var missing = new List<string>();
            foreach (NodeDef node in catalog.Nodes)
                if (!HasThreeStars(catalog, node, book)) missing.Add(node.Id);
            CollectionAssert.IsEmpty(missing, "No legal three-star replay for " + string.Join(", ", missing));
        }

        private static bool HasThreeStars(ContentCatalog catalog, NodeDef node, SolutionBook book)
        {
            var unlocked = UnlockRules.GetUnlockedPacks(node.Level);
            for (int mask = 1; mask < (1 << unlocked.Count); mask++)
            {
                var packs = new List<Faction>();
                for (int i = 0; i < unlocked.Count; i++)
                    if ((mask & (1 << i)) != 0) packs.Add(unlocked[i]);
                if (packs.Count > node.PackLimit) continue;
                var moves = book.Find(node.Id, packs);
                if (moves == null) continue;

                var draft = new DraftSession(catalog, node, packs, UnlockRules.GetUnlockedUnits(node.Level));
                foreach (var move in moves)
                {
                    var result = move.IsBuy ? draft.Buy(move.OfferIndex) : draft.MoveOrMerge(move.From, move.To);
                    Assert.IsTrue(result.Success, node.Id + " " + result.Message);
                }
                if (BattleRunner.RunFromDraft(catalog, draft, CombatProfile.QaV1).Stars == 3) return true;
            }
            return false;
        }
    }
}
