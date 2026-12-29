using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using IMS.Domain;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace IMS.App
{
    public sealed class ContentValidationException : Exception
    {
        public IReadOnlyList<string> Errors { get; }

        public ContentValidationException(string message) : base(message)
        {
            Errors = new List<string> { message }.AsReadOnly();
        }

        public ContentValidationException(IList<string> errors)
            : base("Content validation failed: " + string.Join("; ", new List<string>(errors).ToArray()))
        {
            Errors = new List<string>(errors).AsReadOnly();
        }
    }

    public static class ContentLoader
    {
        public static ContentCatalog LoadFromJsonStrings(
            string campaignJson,
            string unitsJson,
            string fortsJson,
            string economyJson,
            string fixedOffersJson = null,
            string contentVersion = "v1")
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(unitsJson))
            {
                errors.Add("units.json is empty.");
            }
            if (string.IsNullOrWhiteSpace(fortsJson))
            {
                errors.Add("forts.json is empty.");
            }
            if (string.IsNullOrWhiteSpace(economyJson))
            {
                errors.Add("economy.json is empty.");
            }
            if (string.IsNullOrWhiteSpace(campaignJson))
            {
                errors.Add("campaign.json is empty.");
            }
            if (errors.Count > 0)
            {
                throw new ContentValidationException(errors);
            }

            // 1. Units, tiers, affinity.
            JObject unitsRoot = ParseJsonObject(unitsJson, "units.json");
            var units = new List<UnitDef>();
            var unitIds = new HashSet<string>(StringComparer.Ordinal);
            JArray unitsArray = unitsRoot["units"] as JArray;
            if (unitsArray == null || unitsArray.Count == 0)
            {
                errors.Add("units.json: missing or empty 'units' array.");
            }
            else
            {
                for (int i = 0; i < unitsArray.Count; i++)
                {
                    JObject u = unitsArray[i] as JObject;
                    if (u == null)
                    {
                        errors.Add("units.json: unit entry " + i + " is not an object.");
                        continue;
                    }
                    string id = ReadString(u, "id");
                    if (string.IsNullOrEmpty(id))
                    {
                        errors.Add("units.json: unit entry " + i + " missing id.");
                        continue;
                    }
                    if (!unitIds.Add(id))
                    {
                        errors.Add("units.json: duplicate unit id '" + id + "'.");
                    }

                    Faction faction;
                    if (!Enum.TryParse<Faction>(ReadString(u, "faction"), false, out faction))
                    {
                        errors.Add("units.json: invalid faction for unit '" + id + "'.");
                        continue;
                    }

                    UnitRole role;
                    if (!Enum.TryParse<UnitRole>(ReadString(u, "role"), false, out role))
                    {
                        errors.Add("units.json: invalid role for unit '" + id + "'.");
                        continue;
                    }

                    int hp = ReadInt(u, "hp");
                    int atk = ReadInt(u, "attack");
                    int range = ReadInt(u, "range");
                    if (hp <= 0) errors.Add("units.json: unit '" + id + "' hp must be > 0.");
                    if (atk < 0) errors.Add("units.json: unit '" + id + "' attack must be >= 0.");
                    if (range < 1) errors.Add("units.json: unit '" + id + "' range must be >= 1.");

                    units.Add(new UnitDef(
                        id,
                        faction,
                        ReadString(u, "name"),
                        role,
                        hp,
                        atk,
                        range,
                        ReadString(u, "ability"),
                        ReadString(u, "silhouette")));
                }
            }

            var tiers = new List<TierDef>();
            var tierSet = new HashSet<int>();
            JArray tiersArray = unitsRoot["tiers"] as JArray;
            if (tiersArray == null || tiersArray.Count == 0)
            {
                errors.Add("units.json: missing or empty 'tiers' array.");
            }
            else
            {
                for (int i = 0; i < tiersArray.Count; i++)
                {
                    JObject t = tiersArray[i] as JObject;
                    if (t == null)
                    {
                        errors.Add("units.json: tier entry " + i + " is not an object.");
                        continue;
                    }
                    int tierNum = ReadInt(t, "tier");
                    if (tierNum < 1 || !tierSet.Add(tierNum))
                    {
                        errors.Add("units.json: invalid or duplicate tier " + tierNum + ".");
                        continue;
                    }
                    int hpPm = ParsePermille(t["hp_multiplier"], "tiers[" + tierNum + "].hp_multiplier", errors);
                    int atkPm = ParsePermille(t["attack_multiplier"], "tiers[" + tierNum + "].attack_multiplier", errors);
                    tiers.Add(new TierDef(tierNum, hpPm, atkPm));
                }
            }

            AffinityDef affinity = null;
            JObject affObj = unitsRoot["affinity"] as JObject;
            if (affObj == null)
            {
                errors.Add("units.json: missing 'affinity' object.");
            }
            else
            {
                int adv = ParsePermille(affObj["advantage"], "affinity.advantage", errors);
                int dis = ParsePermille(affObj["disadvantage"], "affinity.disadvantage", errors);
                int neu = ParsePermille(affObj["neutral"], "affinity.neutral", errors);
                var beats = new Dictionary<Faction, Faction>();
                foreach (Faction f in Enum.GetValues(typeof(Faction)))
                {
                    JToken targetToken = affObj[f.ToString()];
                    Faction targetFaction;
                    if (targetToken != null && Enum.TryParse<Faction>(targetToken.ToString(), false, out targetFaction))
                    {
                        beats[f] = targetFaction;
                    }
                    else
                    {
                        errors.Add("units.json: missing or invalid affinity matchup for '" + f + "'.");
                    }
                }
                affinity = new AffinityDef(adv, dis, neu, beats);
            }

            int playerTierMaxAtLaunch = unitsRoot["playerTierMaxAtLaunch"] != null
                ? ReadInt(unitsRoot, "playerTierMaxAtLaunch")
                : 5;

            var tierUnlocks = new Dictionary<int, int>();
            JObject tierUnlocksObj = unitsRoot["tierUnlocks"] as JObject;
            if (tierUnlocksObj != null)
            {
                foreach (JProperty prop in tierUnlocksObj.Properties())
                {
                    int tNum;
                    if (int.TryParse(prop.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out tNum))
                    {
                        tierUnlocks[tNum] = prop.Value.Value<int>();
                    }
                }
            }

            // 2. Forts.
            JObject fortsRoot = ParseJsonObject(fortsJson, "forts.json");
            var forts = new List<FortDef>();
            var fortRulesSeen = new HashSet<FortRule>();
            JArray fortsArray = fortsRoot["rules"] as JArray;
            if (fortsArray == null || fortsArray.Count == 0)
            {
                errors.Add("forts.json: missing or empty 'rules' array.");
            }
            else
            {
                for (int i = 0; i < fortsArray.Count; i++)
                {
                    JObject f = fortsArray[i] as JObject;
                    if (f == null)
                    {
                        continue;
                    }
                    FortRule rule;
                    if (!Enum.TryParse<FortRule>(ReadString(f, "id"), false, out rule))
                    {
                        errors.Add("forts.json: invalid fort rule id '" + ReadString(f, "id") + "'.");
                        continue;
                    }
                    if (!fortRulesSeen.Add(rule))
                    {
                        errors.Add("forts.json: duplicate fort rule '" + rule + "'.");
                    }
                    forts.Add(new FortDef(rule, ReadString(f, "name"), ReadInt(f, "base_goal")));
                }
            }
            int phase2TickCap = fortsRoot["phase2_tick_cap"] != null ? ReadInt(fortsRoot, "phase2_tick_cap") : 12;

            // 3. Economy.
            JObject econRoot = ParseJsonObject(economyJson, "economy.json");
            JObject currencies = econRoot["currencies"] as JObject;
            JObject coinObj = currencies != null ? currencies["coin"] as JObject : null;
            JObject idleObj = currencies != null ? currencies["idle"] as JObject : null;
            if (coinObj == null || idleObj == null)
            {
                errors.Add("economy.json: missing currencies.coin or currencies.idle.");
            }

            var econUnlocks = new List<EconomyUnlockDef>();
            JArray unlocksArray = econRoot["unlocks"] as JArray;
            if (unlocksArray != null)
            {
                for (int i = 0; i < unlocksArray.Count; i++)
                {
                    JObject uo = unlocksArray[i] as JObject;
                    if (uo != null)
                    {
                        econUnlocks.Add(new EconomyUnlockDef(
                            ReadInt(uo, "level"),
                            ReadString(uo, "grant"),
                            ReadInt(uo, "coin_cost")));
                    }
                }
            }

            var econCosmetics = new List<CosmeticDef>();
            var cosmeticIds = new HashSet<string>(StringComparer.Ordinal);
            JArray cosmeticsArray = econRoot["cosmetics"] as JArray;
            if (cosmeticsArray != null)
            {
                for (int i = 0; i < cosmeticsArray.Count; i++)
                {
                    JObject co = cosmeticsArray[i] as JObject;
                    if (co == null)
                    {
                        errors.Add("economy.json: cosmetic entry " + i + " is not an object.");
                        continue;
                    }
                    string cid = ReadString(co, "id");
                    if (string.IsNullOrEmpty(cid))
                    {
                        errors.Add("economy.json: cosmetic entry " + i + " missing id.");
                        continue;
                    }
                    if (!cosmeticIds.Add(cid))
                    {
                        errors.Add("economy.json: duplicate cosmetic id '" + cid + "'.");
                        continue;
                    }
                    int cost = ReadInt(co, "coin");
                    if (cost < 0)
                    {
                        errors.Add("economy.json: cosmetic '" + cid + "' coin cost must be >= 0.");
                        continue;
                    }
                    econCosmetics.Add(new CosmeticDef(cid, cost));
                }
            }

            EconomyDef economy = (coinObj != null && idleObj != null)
                ? new EconomyDef(
                    ReadInt(coinObj, "first_clear_normal"),
                    ReadInt(coinObj, "elite"),
                    ReadInt(coinObj, "boss"),
                    ReadInt(coinObj, "third_star_bonus_once"),
                    ReadInt(coinObj, "replay"),
                    ReadInt(coinObj, "initial"),
                    ReadInt(idleObj, "starts_after_level"),
                    ReadInt(idleObj, "coins_per_hour_base"),
                    ReadInt(idleObj, "plus_per_cleared_chapter"),
                    ReadInt(idleObj, "max_rate"),
                    ReadInt(idleObj, "cap_hours"),
                    econUnlocks,
                    econCosmetics)
                : null;

            // 4. Campaign nodes.
            JObject campRoot = ParseJsonObject(campaignJson, "campaign.json");
            var nodes = new List<NodeDef>();
            var nodeIds = new HashSet<string>(StringComparer.Ordinal);
            var nodeSeeds = new HashSet<long>();
            JArray nodesArray = campRoot["nodes"] as JArray;
            if (nodesArray == null || nodesArray.Count == 0)
            {
                errors.Add("campaign.json: missing or empty 'nodes' array.");
            }
            else
            {
                for (int i = 0; i < nodesArray.Count; i++)
                {
                    JObject n = nodesArray[i] as JObject;
                    if (n == null)
                    {
                        errors.Add("campaign.json: node entry " + i + " is not an object.");
                        continue;
                    }

                    string id = ReadString(n, "id");
                    if (string.IsNullOrEmpty(id))
                    {
                        errors.Add("campaign.json: node entry " + i + " missing id.");
                        continue;
                    }
                    if (!nodeIds.Add(id))
                    {
                        errors.Add("campaign.json: duplicate node id '" + id + "'.");
                    }

                    int level = ReadInt(n, "level");
                    long seed = ReadLong(n, "seed");
                    int slots = ReadInt(n, "slots");
                    int budget = ReadInt(n, "budget");
                    int packLimit = ReadInt(n, "pack_limit");
                    int maxTier = ReadInt(n, "max_tier");
                    int fortGoal = ReadInt(n, "fort_goal");

                    if (level < 1) errors.Add("node " + id + ": level must be >= 1.");
                    if (!nodeSeeds.Add(seed)) errors.Add("node " + id + ": duplicate seed " + seed + ".");
                    if (slots < 1 || slots > BoardGeometry.BoardSlotCount) errors.Add("node " + id + ": slots out of range 1..8: " + slots + ".");
                    if (budget < 0) errors.Add("node " + id + ": budget must be >= 0.");
                    if (packLimit < 1) errors.Add("node " + id + ": pack_limit must be >= 1.");
                    if (!tierSet.Contains(maxTier)) errors.Add("node " + id + ": max_tier " + maxTier + " not defined in tiers.");
                    if (fortGoal < 0) errors.Add("node " + id + ": fort_goal must be >= 0.");

                    DraftMode draftMode;
                    string draftStr = ReadString(n, "draft");
                    if (string.Equals(draftStr, "fixed", StringComparison.OrdinalIgnoreCase))
                    {
                        draftMode = DraftMode.Fixed;
                    }
                    else if (string.Equals(draftStr, "seeded", StringComparison.OrdinalIgnoreCase))
                    {
                        draftMode = DraftMode.Seeded;
                    }
                    else
                    {
                        errors.Add("node " + id + ": invalid draft mode '" + draftStr + "'.");
                        draftMode = DraftMode.Seeded;
                    }

                    NodeCategory category;
                    if (!Enum.TryParse<NodeCategory>(ReadString(n, "category"), true, out category))
                    {
                        errors.Add("node " + id + ": invalid category '" + ReadString(n, "category") + "'.");
                        category = NodeCategory.NORMAL;
                    }

                    FortRule fort;
                    if (!Enum.TryParse<FortRule>(ReadString(n, "fort"), false, out fort))
                    {
                        errors.Add("node " + id + ": invalid fort '" + ReadString(n, "fort") + "'.");
                        fort = FortRule.GATE;
                    }
                    else if (!fortRulesSeen.Contains(fort))
                    {
                        errors.Add("node " + id + ": fort '" + fort + "' not defined in forts.json.");
                    }

                    var allowed = new List<string>();
                    JArray allowedArr = n["allowed"] as JArray;
                    if (allowedArr == null || allowedArr.Count == 0)
                    {
                        errors.Add("node " + id + ": missing or empty allowed list.");
                    }
                    else
                    {
                        for (int a = 0; a < allowedArr.Count; a++)
                        {
                            string entry = allowedArr[a].ToString();
                            bool isGroup = string.Equals(entry, "ALL_EMBER", StringComparison.Ordinal)
                                || string.Equals(entry, "ALL_GROVE", StringComparison.Ordinal)
                                || string.Equals(entry, "ALL_FROST", StringComparison.Ordinal);
                            if (!isGroup && !unitIds.Contains(entry))
                            {
                                errors.Add("node " + id + ": unknown allowed entry '" + entry + "'.");
                            }
                            allowed.Add(entry);
                        }
                    }

                    var enemies = new List<EnemySpawnDef>();
                    var enemySlotsUsed = new HashSet<int>();
                    JArray enemiesArr = n["enemies"] as JArray;
                    if (enemiesArr != null)
                    {
                        for (int e = 0; e < enemiesArr.Count; e++)
                        {
                            JObject eo = enemiesArr[e] as JObject;
                            if (eo == null)
                            {
                                continue;
                            }
                            int slot = ReadInt(eo, "slot");
                            string eUnit = ReadString(eo, "unit");
                            int eTier = ReadInt(eo, "tier");
                            if (!BoardGeometry.IsValidBoardSlot(slot))
                            {
                                errors.Add("node " + id + ": enemy slot out of range 0..7: " + slot + ".");
                            }
                            else if (!enemySlotsUsed.Add(slot))
                            {
                                errors.Add("node " + id + ": duplicate enemy slot " + slot + ".");
                            }
                            if (!unitIds.Contains(eUnit))
                            {
                                errors.Add("node " + id + ": unknown enemy unit '" + eUnit + "'.");
                            }
                            if (!tierSet.Contains(eTier))
                            {
                                errors.Add("node " + id + ": unknown enemy tier " + eTier + ".");
                            }
                            enemies.Add(new EnemySpawnDef(slot, eUnit, eTier));
                        }
                    }

                    nodes.Add(new NodeDef(
                        id,
                        level,
                        ReadInt(n, "chapter"),
                        ReadString(n, "chapter_name"),
                        ReadInt(n, "position"),
                        ReadString(n, "release_band"),
                        category,
                        ReadString(n, "label"),
                        ReadString(n, "challenge"),
                        seed,
                        slots,
                        budget,
                        draftMode,
                        allowed,
                        packLimit,
                        maxTier,
                        enemies,
                        fort,
                        fortGoal,
                        ReadInt(n, "reward_coin_first_clear"),
                        ReadString(n, "third_star"),
                        ReadString(n, "prerequisite"),
                        n["prereq_stars"] != null ? ReadInt(n, "prereq_stars") : 2,
                        ReadString(n, "first_level_setup")));
                }
            }

            // Validate prerequisite IDs.
            for (int i = 0; i < nodes.Count; i++)
            {
                string prereq = nodes[i].Prerequisite;
                if (!string.IsNullOrEmpty(prereq) && !nodeIds.Contains(prereq))
                {
                    errors.Add("node " + nodes[i].Id + ": prerequisite '" + prereq + "' not found.");
                }
            }

            // 5. Fixed offers (optional string; validated against units/nodes/pools/unlocks when provided).
            var fixedMap = new Dictionary<string, Dictionary<Faction, IReadOnlyList<IReadOnlyList<string>>>>(StringComparer.Ordinal);
            if (!string.IsNullOrWhiteSpace(fixedOffersJson))
            {
                JObject foRoot = ParseJsonObject(fixedOffersJson, "fixed_offers.json");
                JObject nodesOffers = foRoot["nodes"] as JObject ?? foRoot;
                foreach (JProperty nodeProp in nodesOffers.Properties())
                {
                    string nodeId = nodeProp.Name;
                    JObject packsObj = nodeProp.Value as JObject;
                    if (packsObj == null)
                    {
                        errors.Add("fixed_offers.json: node '" + nodeId + "' entry must be an object.");
                        continue;
                    }
                    var byPack = new Dictionary<Faction, IReadOnlyList<IReadOnlyList<string>>>();
                    foreach (JProperty packProp in packsObj.Properties())
                    {
                        Faction pack;
                        if (!Enum.TryParse<Faction>(packProp.Name, false, out pack))
                        {
                            errors.Add("fixed_offers.json: node '" + nodeId + "' invalid pack '" + packProp.Name + "'.");
                            continue;
                        }
                        JArray shopsArr = packProp.Value as JArray;
                        if (shopsArr == null)
                        {
                            errors.Add("fixed_offers.json: node '" + nodeId + "' pack '" + pack + "' must be an array of shops.");
                            continue;
                        }
                        var shops = new List<IReadOnlyList<string>>(shopsArr.Count);
                        for (int s = 0; s < shopsArr.Count; s++)
                        {
                            JArray offerArr = shopsArr[s] as JArray;
                            if (offerArr == null || offerArr.Count != 3)
                            {
                                errors.Add("fixed_offers.json: node '" + nodeId + "' pack '" + pack + "' shop " + s + " must have exactly 3 offers.");
                                continue;
                            }
                            var offers = new List<string>(3);
                            for (int o = 0; o < 3; o++)
                            {
                                string uid = offerArr[o].ToString();
                                if (!unitIds.Contains(uid))
                                {
                                    errors.Add("fixed_offers.json: node '" + nodeId + "' pack '" + pack + "' shop " + s + " unknown unit '" + uid + "'.");
                                }
                                offers.Add(uid);
                            }
                            shops.Add(offers.AsReadOnly());
                        }
                        byPack[pack] = shops.AsReadOnly();
                    }
                    fixedMap[nodeId] = byPack;
                }
            }

            if (errors.Count > 0)
            {
                throw new ContentValidationException(errors);
            }

            var catalog = new ContentCatalog(
                contentVersion,
                units,
                tiers,
                affinity,
                forts,
                phase2TickCap,
                nodes,
                economy,
                new FixedOfferSet(fixedMap),
                playerTierMaxAtLaunch,
                tierUnlocks);

            // Validate fixed offer pool isolation, unlock levels, and budget coverage when provided.
            if (!string.IsNullOrWhiteSpace(fixedOffersJson))
            {
                ValidateFixedOffers(catalog, errors);
                if (errors.Count > 0)
                {
                    throw new ContentValidationException(errors);
                }
            }

            return catalog;
        }

        private static void ValidateFixedOffers(ContentCatalog catalog, List<string> errors)
        {
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                NodeDef node = catalog.Nodes[i];
                if (node.Level < 3 || node.Level > 8)
                {
                    continue;
                }

                IEnumerable<Faction> packs;
                if (!catalog.FixedOffers.TryGetPacksForNode(node.Id, out packs))
                {
                    errors.Add("fixed_offers.json: missing fixed offers for node " + node.Id + ".");
                    continue;
                }

                List<string> unlocked = UnlockRules.GetUnlockedUnits(node.Level);
                var allowed = new HashSet<string>(catalog.ExpandAllowedUnitIds(node), StringComparer.Ordinal);
                var unlockedSet = new HashSet<string>(unlocked, StringComparer.Ordinal);

                foreach (Faction pack in packs)
                {
                    if (!UnlockRules.IsPackUnlocked(pack, node.Level))
                    {
                        errors.Add("fixed_offers.json: node " + node.Id + " pack " + pack + " is not unlocked at level " + node.Level + ".");
                    }

                    IReadOnlyList<IReadOnlyList<string>> shops;
                    if (!catalog.FixedOffers.TryGetShops(node.Id, pack, out shops))
                    {
                        continue;
                    }
                    if (shops.Count < node.Budget)
                    {
                        errors.Add("fixed_offers.json: node " + node.Id + " pack " + pack + " has " + shops.Count + " shops, needs >= budget " + node.Budget + ".");
                    }
                    for (int s = 0; s < shops.Count; s++)
                    {
                        for (int o = 0; o < shops[s].Count; o++)
                        {
                            string uid = shops[s][o];
                            UnitDef unit = catalog.GetUnit(uid);
                            if (unit == null)
                            {
                                continue;
                            }
                            if (unit.Faction != pack)
                            {
                                errors.Add("fixed_offers.json: node " + node.Id + " pack " + pack + " shop " + s + " contains wrong-faction unit " + uid + ".");
                            }
                            if (!unlockedSet.Contains(uid))
                            {
                                errors.Add("fixed_offers.json: node " + node.Id + " pack " + pack + " shop " + s + " contains locked unit " + uid + ".");
                            }
                            if (!allowed.Contains(uid))
                            {
                                errors.Add("fixed_offers.json: node " + node.Id + " pack " + pack + " shop " + s + " contains disallowed unit " + uid + ".");
                            }
                        }
                    }
                }
            }
        }

        private static JObject ParseJsonObject(string json, string sourceName)
        {
            using (var sr = new StringReader(json))
            using (var jr = new JsonTextReader(sr))
            {
                jr.FloatParseHandling = FloatParseHandling.Decimal;
                jr.DateParseHandling = DateParseHandling.None;
                JToken token = JToken.ReadFrom(jr);
                JObject obj = token as JObject;
                if (obj == null)
                {
                    throw new ContentValidationException(sourceName + ": root must be a JSON object.");
                }
                return obj;
            }
        }

        private static int ParsePermille(JToken token, string context, List<string> errors)
        {
            if (token == null || token.Type == JTokenType.Null)
            {
                errors.Add("Missing multiplier at " + context + ".");
                return 0;
            }
            decimal value;
            if (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
            {
                value = token.Value<decimal>();
            }
            else if (!decimal.TryParse(token.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out value))
            {
                errors.Add("Invalid multiplier at " + context + ": " + token);
                return 0;
            }
            decimal scaled = value * 1000m;
            if (scaled != decimal.Truncate(scaled) || scaled < 0m || scaled > int.MaxValue)
            {
                errors.Add("Multiplier cannot be represented as exact non-negative permille int at " + context + ": " + token);
                return 0;
            }
            return (int)scaled;
        }

        private static string ReadString(JObject obj, string key)
        {
            JToken t = obj[key];
            if (t == null || t.Type == JTokenType.Null)
            {
                return null;
            }
            return t.ToString();
        }

        private static int ReadInt(JObject obj, string key)
        {
            JToken t = obj[key];
            if (t == null || t.Type == JTokenType.Null)
            {
                return 0;
            }
            return t.Value<int>();
        }

        private static long ReadLong(JObject obj, string key)
        {
            JToken t = obj[key];
            if (t == null || t.Type == JTokenType.Null)
            {
                return 0L;
            }
            return t.Value<long>();
        }
    }
}
