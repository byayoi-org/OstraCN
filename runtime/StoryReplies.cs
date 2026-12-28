using System;
using System.Collections.Generic;
using BepInEx.Logging;
using HarmonyLib;

namespace OstraCN
{
    // Normalise only disposable Interaction instances, after vanilla and mod
    // definitions are present. JsonInteraction and its shared array stay intact.
    internal static class StoryReplies
    {
        const string Hub = "ChoongPlateau4";
        const string Terminal = "PLOT_Ceres_Clandestine_Interventions_Terminal_Hack_Ring_Station";
        const string Evidence = "PLOT_Merga_Present_Evidence_Superfan";
        const string Blood = "PLOT_Meat_SignsDiscussed06";

        internal static void Install(ManualLogSource log)
        {
            var hooks = new Harmony("local.ostracn.preview.storyreplies");
            try {
                hooks.Patch(AccessTools.DeclaredMethod(typeof(Interaction), "SetData",
                    new[] {typeof(JsonInteraction), typeof(JsonInteractionSave)}),
                    postfix: new HarmonyMethod(typeof(StoryReplies), "AfterLoad"));
            } catch (Exception ex) {
                hooks.UnpatchSelf();
                log.LogWarning("Story reply checks unavailable: " + ex);
            }
        }

        static void AfterLoad(Interaction __instance)
        {
            var replies = __instance.aInverse;
            if (replies == null || !DataHandler.bLoaded || DataHandler.dictInteractions == null) return;
            // Fast path for the very frequent unrelated interactions.
            if (replies.Length != 1 && replies.Length != 2 && replies.Length != 7) return;
            __instance.aInverse = Resolve(__instance, replies, DataHandler.dictInteractions);
        }

        internal static string[] Resolve(Interaction action, string[] replies, IDictionary<string, JsonInteraction> definitions)
        {
            switch (action.strName)
            {
                case Blood:
                    if (replies.Length == 1 && replies[0] == Blood + "Cont,[us],them]" &&
                        definitions.ContainsKey(Blood + "Cont"))
                        return new[] { Blood + "Cont,[us],[them]" };
                    break;
                case "ChoongAccuseReligion":
                    if (replies.Length == 2 && replies[0] == Hub + "_Exit" && replies[1] == Hub &&
                        definitions.ContainsKey(Hub) && !definitions.ContainsKey(Hub + "_Exit"))
                        return new[] { Hub };
                    break;
                case Terminal:
                    // This is a device operation. The completion flag belongs
                    // to the operation itself. Never enable a social fallback.
                    if (replies.Length == 1 && replies[0] == Terminal + "_Reply,[us],[them]" &&
                        action.strActionGroup == "Use" && !action.bSocial && action.bIgnoreFeelings &&
                        !definitions.ContainsKey(Terminal + "_Reply"))
                        return new string[0];
                    break;
                case Evidence:
                    if (replies.Length != 7) break;
                    for (int i = 0; i < 7; i++)
                        if (replies[i] != Evidence + "_Clue" + i ||
                            (i < 4 && !definitions.ContainsKey(replies[i]))) return replies;
                    // Preserve even a partial set of additional clues supplied
                    // by another mod. Never duplicate clue 3 or alter its gate.
                    var result = new List<string>(7);
                    foreach (string id in replies)
                        if (definitions.ContainsKey(id)) result.Add(id);
                    if (result.Count != replies.Length) return result.ToArray();
                    break;
            }
            return replies;
        }
    }
}
