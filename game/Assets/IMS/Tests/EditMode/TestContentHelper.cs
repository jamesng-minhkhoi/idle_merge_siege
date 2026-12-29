using System;
using System.IO;
using IMS.App;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    internal static class TestContentHelper
    {
        private static ContentCatalog _cached;

        public static ContentCatalog LoadCatalog(string contentVersion = "v1")
        {
            if (string.Equals(contentVersion, "v1", StringComparison.Ordinal) && _cached != null)
            {
                return _cached;
            }

            string dir = FindContentDirectory();
            string campaign = File.ReadAllText(Path.Combine(dir, "campaign.json"));
            string units = File.ReadAllText(Path.Combine(dir, "units.json"));
            string forts = File.ReadAllText(Path.Combine(dir, "forts.json"));
            string economy = File.ReadAllText(Path.Combine(dir, "economy.json"));
            string fixedOffers = File.ReadAllText(Path.Combine(dir, "fixed_offers.json"));

            ContentCatalog catalog = ContentLoader.LoadFromJsonStrings(
                campaign, units, forts, economy, fixedOffers, contentVersion);

            if (string.Equals(contentVersion, "v1", StringComparison.Ordinal))
            {
                _cached = catalog;
            }
            return catalog;
        }

        private static string FindContentDirectory()
        {
            string baseDir = TestContext.CurrentContext.TestDirectory;
            string outContent = Path.Combine(baseDir, "Content");
            if (File.Exists(Path.Combine(outContent, "campaign.json")) &&
                File.Exists(Path.Combine(outContent, "fixed_offers.json")))
            {
                return outContent;
            }

            string dir = baseDir;
            for (int i = 0; i < 8; i++)
            {
                string handoff = Path.Combine(dir, "Idle_Merge_Siege_Handoff", "content");
                string streaming = Path.Combine(dir, "game", "Assets", "Resources", "Content");
                if (File.Exists(Path.Combine(handoff, "campaign.json")))
                {
                    if (File.Exists(Path.Combine(handoff, "fixed_offers.json")))
                    {
                        return handoff;
                    }
                    string merged = Path.Combine(Path.GetTempPath(), "ims_test_content");
                    Directory.CreateDirectory(merged);
                    File.Copy(Path.Combine(handoff, "campaign.json"), Path.Combine(merged, "campaign.json"), true);
                    File.Copy(Path.Combine(handoff, "units.json"), Path.Combine(merged, "units.json"), true);
                    File.Copy(Path.Combine(handoff, "forts.json"), Path.Combine(merged, "forts.json"), true);
                    File.Copy(Path.Combine(handoff, "economy.json"), Path.Combine(merged, "economy.json"), true);
                    File.Copy(Path.Combine(streaming, "fixed_offers.json"), Path.Combine(merged, "fixed_offers.json"), true);
                    return merged;
                }
                DirectoryInfo parent = Directory.GetParent(dir);
                if (parent == null)
                {
                    break;
                }
                dir = parent.FullName;
            }

            throw new FileNotFoundException("Could not locate Content directory from " + baseDir);
        }
    }
}
