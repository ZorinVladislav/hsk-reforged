using Verse;

namespace BlocksMenu
{
    internal static class CraftMenuLabels
    {
        internal static string Get(string id)
        {
            switch (id)
            {
                case "Production": return "BM_Production".Translate().ToString();
                case "Workwear": return "BM_Workwear".Translate().ToString();
                case "Clothing": return "BM_Clothing".Translate().ToString();
                case "Armor": return "BM_Armor".Translate().ToString();
                case "Weapons": return "BM_Weapons".Translate().ToString();
                case "All Professions": return "BM_AllProfessions".Translate().ToString();
                case "All": return "BM_All".Translate().ToString();
                case "Head": return "BM_Head".Translate().ToString();
                case "Body": return "BM_Body".Translate().ToString();
                case "Pants": return "BM_Pants".Translate().ToString();
                case "Outerwear": return "BM_Outerwear".Translate().ToString();
                case "Gloves": return "BM_Gloves".Translate().ToString();
                case "Footwear": return "BM_Footwear".Translate().ToString();
                case "Vests & Backpacks": return "BM_VestsBackpacks".Translate().ToString();
                case "Mining": return "BM_Mining".Translate().ToString();
                case "Construction & Repair": return "BM_ConstructionRepair".Translate().ToString();
                case "Manufacturing & Crafting": return "BM_ManufacturingCrafting".Translate().ToString();
                case "Agriculture": return "BM_Agriculture".Translate().ToString();
                case "Cooking & Butchery": return "BM_CookingButchery".Translate().ToString();
                case "Medicine & Surgery": return "BM_MedicineSurgery".Translate().ToString();
                case "Research & Science": return "BM_ResearchScience".Translate().ToString();
                default: return id;
            }
        }
    }
}
