using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx.Logging;
using HarmonyLib;
using Ostranauts.Core.Tutorials;

namespace OstraCN
{
    // 1.1.0.13 checks the localized strTitle against a hard-coded English
    // literal AFTER checking the nav station ID. Adapt that one read only.
    // No interaction, listener, objective, or save data is written here.
    internal static class RestoreTutorial
    {
        internal static void Install(ManualLogSource logger)
        {
            try {
                new Harmony("local.ostracn.restore").Patch(
                    AccessTools.DeclaredMethod(typeof(RestoreNavStation),"OnQuickActionButton"),
                    transpiler:new HarmonyMethod(typeof(RestoreTutorial),"ReadAction"));
            } catch(Exception e) { logger.LogError("Restore tutorial compatibility unavailable: "+e); }
            try {
                new Harmony("local.ostracn.jobs").Patch(
                    AccessTools.DeclaredMethod(typeof(Ostranauts.Components.ProgressBar),"Activate"),
                    transpiler:new HarmonyMethod(typeof(RestoreTutorial),"ReadJob"));
            } catch(Exception e) { logger.LogWarning("Restore progress label unavailable: "+e); }
        }

        // Restore and Repair share the same lower-case job type. Only the
        // floating progress label should distinguish their two templates.
        static string JobCaption(JsonInstallable job)
        {
            return !Language.English && job.strJobType=="repair" && job.strInteractionTemplate=="ACTUndamageTEMP" ? "翻新" : job.strJobType;
        }
        static IEnumerable<CodeInstruction> ReadJob(IEnumerable<CodeInstruction> instructions)
        {
            int found=0;
            var getter=AccessTools.PropertyGetter(typeof(JsonInstallable),"strJobType");
            foreach(var code in instructions){
                if(code.Calls(getter)){
                    code.opcode=OpCodes.Call;
                    code.operand=AccessTools.DeclaredMethod(typeof(RestoreTutorial),"JobCaption");
                    found++;
                }
                yield return code;
            }
            if(found!=1)throw new InvalidOperationException("Unexpected progress text format");
        }

        static string OriginalTitle(Interaction action)
        {
            // Installables.Create names the quick actions ACT + the installable
            // name. ACTUndamageTEMP itself is only the shared recipe.
            if((action.strName=="ACTStationNavUndamage" || action.strName=="ACTStationNavOffUndamage") &&
                action.strTitle=="翻新")return "Restore";
            // On a pre-fix save the station may already be fully restored.
            // Its Restore command then disappears (TIsUndamageableNotContained
            // requires StatDamage). Accept Use on that same station only.
            if(action.strName=="GUINavStation" && action.objThem && !action.objThem.HasCond("StatDamage") &&
                action.objThem.GetCondAmount("StatDamage")==0.0)return "Restore";
            return action.strTitle;
        }

        static IEnumerable<CodeInstruction> ReadAction(IEnumerable<CodeInstruction> instructions)
        {
            var body=new List<CodeInstruction>(instructions);
            var field=AccessTools.Field(typeof(Interaction),"strTitle");
            int found=0;
            for(int i=0;i+2<body.Count;i++){
                var code=body[i];
                if(code.opcode!=OpCodes.Ldfld || !field.Equals(code.operand) ||
                    body[i+1].opcode!=OpCodes.Ldstr || (string)body[i+1].operand!="Restore" ||
                    !body[i+2].Calls(AccessTools.Method(typeof(string),"op_Equality",new[]{typeof(string),typeof(string)})))continue;
                code.opcode=OpCodes.Call;
                code.operand=AccessTools.DeclaredMethod(typeof(RestoreTutorial),"OriginalTitle");
                found++;
            }
            if(found!=1)throw new InvalidOperationException("Expected exactly one Restore action comparison.");
            return body;
        }
    }
}
