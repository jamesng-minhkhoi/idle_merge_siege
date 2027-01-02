using System;
using System.Collections.Generic;
using System.IO;
using IMS.App;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    public sealed class SolutionBookTests
    {
        private static string ReadSolutions()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 9 && dir != null; i++)
            {
                foreach (string sub in new[] { "Content", "Assets/Resources/Content", "game/Assets/Resources/Content" })
                {
                    string p = Path.Combine(dir, sub, "solutions.txt");
                    if (File.Exists(p)) return File.ReadAllText(p);
                }
                DirectoryInfo up = Directory.GetParent(dir);
                dir = up == null ? null : up.FullName;
            }
            throw new FileNotFoundException("solutions.txt");
        }

        private static IEnumerable<List<Faction>> LegalPacks(NodeDef node, SolutionBook book)
        {
            var all = new[] { Faction.Ember, Faction.Grove, Faction.Frost };
            for (int mask = 1; mask < 8; mask++)
            {
                var packs = new List<Faction>();
                for (int i = 0; i < 3; i++) if ((mask & (1 << i)) != 0) packs.Add(all[i]);
                if (packs.Count <= node.PackLimit && book.Find(node.Id, packs) != null) yield return packs;
            }
        }

        [Test]
        public void EveryPublicFort_HasARecordedSolution_ThatWinsTwoStars()
        {
            var book = new SolutionBook(ReadSolutions());
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            int played = 0;
            for (int level = 1; level <= 200; level++)
            {
                NodeDef node = catalog.GetNode("L" + level.ToString("000"));
                int before = played;
                foreach (List<Faction> packs in LegalPacks(node, book))
                {
                    var draft = new DraftSession(catalog, node, packs, UnlockRules.GetUnlockedUnits(node.Level));
                    foreach (SolutionMove m in book.Find(node.Id, packs))
                    {
                        DraftResult r = m.IsBuy ? draft.Buy(m.OfferIndex) : draft.MoveOrMerge(m.From, m.To);
                        Assert.IsTrue(r.Success, node.Id + " " + string.Join("+", packs) + ": " + r.Message);
                    }
                    BattleResult result = BattleRunner.RunFromDraft(catalog, draft, CombatProfile.QaV1);
                    Assert.IsTrue(result.Won && result.Stars >= 2, node.Id + " " + string.Join("+", packs) + " stars " + result.Stars);
                    played++;
                }
                Assert.Greater(played, before, node.Id + " has no solution");
            }
            Assert.AreEqual(book.Count, played, "Every recorded line must belong to a legal pack choice");
        }
    }
}
