using System;
using BepInEx.Logging;
using HarmonyLib;

namespace OstraCN
{
    // These are not ordinary pronoun tokens. Only inspect the exact span just
    // appended by the game's formatter, never replace words in a ship/name.
    internal static class StoryTokens
    {
        internal static void Install(ManualLogSource log)
        {
            var hooks=new Harmony("local.ostracn.preview.storytokens");
            try {
                foreach(string name in new[]{"GetHomeworld","ShipName","Custom","ShipFriendly"})
                    hooks.Patch(AccessTools.DeclaredMethod(typeof(GrammarUtils),name,new[]{typeof(TokenData)}),
                        prefix:new HarmonyMethod(typeof(StoryTokens),"Start"),
                        postfix:new HarmonyMethod(typeof(StoryTokens),name));
            } catch(Exception ex) {
                hooks.UnpatchSelf();
                log.LogWarning("Story grammar unavailable: "+ex);
            }
        }

        static void Start(TokenData __0,out int __state)
        {
            if (Language.English) { __state=-1; return; }
            __state=((__0.alias=="us" && Table.StoryTokens.Contains(GrammarUtils.targetString)) ||
                ((__0.alias=="them" || __0.alias=="us") && Table.ShipTokens.Contains(GrammarUtils.targetString)))
                ? GrammarUtils.interactionOutput.Length : -1;
        }

        internal static string Home(string value)
        {
            string zh;
            if(Table.Bodies.TryGetValue(value,out zh))return zh;
            switch(value) {
                case "Tharsis": return "塔尔西斯";
                case "Hangzhou": return "杭州宫";
                case "Suzhou": return "苏州宫";
                case "K-Leg": return "阿齐基韦空间站（K-Leg）";
                case "?": case "": return "一个没什么名气的地方";
                default: return value;
            }
        }

        static void GetHomeworld(int __state)
        {
            if(__state<0)return;
            var sb=GrammarUtils.interactionOutput;
            if(sb.Length<__state)return;
            string raw=sb.ToString(__state,sb.Length-__state);
            string label=Home(raw);
            if(label==raw)return;
            sb.Length=__state;
            sb.Append(label);
        }

        static void ShipFriendly(TokenData __0,int __state)
        {
            if(__state<0)return;
            var sb=GrammarUtils.interactionOutput;
            GrammarUtils.SentenceEntity entity;
            if(sb.Length<=__state || !GrammarUtils.entityMap.TryGetValue(__0.alias,out entity) ||
                entity==null || !entity.CondOwner)return;
            var ship=entity.CondOwner.ship;
            if(ship==null)return;
            string name=sb.ToString(__state,sb.Length-__state);
            // This also keeps the rich links built by GUIJobs intact.
            if(ship.publicName!=name)return;
            string label=Atlas.MapName(ship.strRegID,name);
            if(name==label)return;
            sb.Length=__state;
            sb.Append(label);
        }

        static void ShipName(int __state)
        {
            if(__state<0)return;
            const string missing="... you do have a ship, right?";
            var sb=GrammarUtils.interactionOutput;
            if(sb.Length-__state!=missing.Length || sb.ToString(__state,missing.Length)!=missing)return;
            // Keep an identically named player ship. Only the stock no-ship
            // branch is a joke, and the surrounding two lines differ.
            GrammarUtils.SentenceEntity entity;
            if(!GrammarUtils.entityMap.TryGetValue("us",out entity) || entity==null ||
                !entity.CondOwner || entity.CondOwner.GetShipsOwned().Count!=0)return;
            sb.Length=__state;
            sb.Append(GrammarUtils.targetString.Contains("你刚从")?"那艘船":"……船名我忘了");
        }

        static void Custom(TokenData __0,int __state)
        {
            // Characters without any gender condition otherwise get an empty
            // clause. Use the third variant already in the localized script.
            if(__state>=0 && GrammarUtils.interactionOutput.Length==__state &&
                __0.args!=null && __0.args.Count==4 && __0.args[0]=="characterGenderCond")
                GrammarUtils.interactionOutput.Append(__0.args[3]);
        }
    }
}
