using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace RimWorldColumns
{
    [StaticConstructorOnStartup]
    public static class HarmonyPatches
    {
        public static RWCSettingsDef settingsDef;
        public static readonly List<ThingDef> extraColumns = new List<ThingDef>();

        static HarmonyPatches()
        {
            Log.Message("[Utility Columns] - Patching...");
            //Load..
            settingsDef = UCDefOf.ColumnSettings;
            extraColumns.AddRange(settingsDef.columnsForRoomRequirement);

            var harmony = new Harmony("nephlite.orbitaltradecolumn");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            VEPatch();
            //LongEventHandler.QueueLongEvent(new Action(VEPatch), "LibraryStartup", false, null);
        }

        private static void VEPatch()
        {
            // Patch VE - RoyaltyPatches
            if (ModLister.GetActiveModWithIdentifier("OskarPotocki.VanillaExpanded.RoyaltyPatches") != null)
            {
                foreach (var d in DefDatabase<RoyalTitleDef>.AllDefs)
                {
                    if(d == null) continue;
                    if (d.bedroomRequirements != null)
                    {
                        foreach (var c in d.bedroomRequirements)
                        {
                            if (c is RoomRequirement_ThingAnyOf rr)
                                AddColumns(rr);
                        }
                    }
                    if (d.throneRoomRequirements != null)
                    {
                        foreach (var c in d.throneRoomRequirements)
                        {
                            if (c is RoomRequirement_ThingAnyOf rr)
                                AddColumns(rr);
                        }

                    }
                }
            }
        }

        private static void AddColumns(RoomRequirement_ThingAnyOf rr)
        {
            if (rr.things.Contains(UCDefOf.Column))
            {
                rr.things.AddRange(extraColumns.Where(column => !rr.things.Contains(column)).ToList());
            }
        }
    }

    [HarmonyPatch(typeof(RoomRequirement_ThingCount), "Count")]
    static class Patch_RoomRequirement_ThingCount_Count
    {
        static void Postfix(RoomRequirement_ThingCount __instance, ref int __result, Room r)
        {
            if (__instance.thingDef != UCDefOf.Column) return;

            __result += HarmonyPatches.extraColumns.Sum(r.ThingCount);
        }
    }
}
