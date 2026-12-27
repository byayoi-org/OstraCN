using System;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;

namespace OstraCN
{
    // The game's formatter chooses an entity, a name or a pronoun at each
    // placeholder. Keep that choice and its history, localize only its output.
    internal static class Dialogue
    {
        struct Part
        {
            internal int Offset, Person;
            internal string Category;
            internal string ShortName, LinkName;
            internal bool FirstName;
        }

        internal static void Install(ManualLogSource log)
        {
            var hooks=new Harmony("local.ostracn.preview.dialogue");
            try
            {
                foreach (string name in new[]{"AttemptProperName","AttemptSubstitution"})
                {
                    var method=AccessTools.DeclaredMethod(typeof(GrammarUtils),name,new[]{typeof(TokenData)});
                    hooks.Patch(method,prefix:new HarmonyMethod(typeof(Dialogue),"Begin"),
                        postfix:new HarmonyMethod(typeof(Dialogue),"Finish"));
                }
                hooks.Patch(AccessTools.DeclaredMethod(typeof(GrammarUtils),"GetInflectedString",
                    new[]{typeof(string),typeof(object)}),prefix:new HarmonyMethod(typeof(EnglishText),"BeforeFormat"),
                    postfix:new HarmonyMethod(typeof(Delivery),"AfterFormat"));
            }
            catch (Exception ex)
            {
                hooks.UnpatchSelf();
                log.LogWarning("Dialogue grammar unavailable: "+ex);
            }
        }

        static void Begin(TokenData __0,out Part __state)
        {
            __state=default(Part);
            if (Language.English) return;
            string target=GrammarUtils.targetString;
            if (String.IsNullOrEmpty(target) || (!Table.Sentences.Contains(target) &&
                !Delivery.IsFeed(target,GrammarUtils.currentIA)) ||
                String.IsNullOrEmpty(__0.alias) || __0.start<0 || __0.end<__0.start || __0.end>=target.Length)
                return;
            string category=String.IsNullOrEmpty(__0.category) ? "name" : __0.category;
            if (category!="name" && !Table.FormsZh.ContainsKey(category)) return;
            GrammarUtils.SentenceEntity entity;
            if (!GrammarUtils.entityMap.TryGetValue(__0.alias,out entity) || entity==null) return;
            int person=(int)entity.InflectionIndex;
            if (person<0 || person>5) return;
            __state.Offset=GrammarUtils.interactionOutput.Length;
            __state.Person=person;
            __state.FirstName=!entity.named && person!=1;
            __state.Category=category;
            if((person==5 && category=="name") || (__state.FirstName && category!="name"))
            {
                var owner=entity.CondOwner;
                if(owner==null)return;
                __state.ShortName=owner.ShortName;
                if(person==5 && owner.pspec==null)__state.LinkName=owner.strNameFriendly;
            }
        }

        static void Finish(Part __state)
        {
            if (__state.Category==null) return;
            StringBuilder output=GrammarUtils.interactionOutput;
            int count=output.Length-__state.Offset;
            if (count<=0) return;
            string value=output.ToString(__state.Offset,count);
            string zh=Localize(__state.Category,__state.Person,__state.FirstName,value);
            if(__state.ShortName!=null || __state.LinkName!=null)
                zh=DisplayName(zh,__state.Category,__state.Person,__state.ShortName,__state.LinkName);
            if (zh==value) return;
            output.Length=__state.Offset;
            output.Append(zh);
        }

        static readonly Regex LinkedItem=new Regex(
            @"\A(?<gold><color=#FFCC00>)?<link=""coid:[^""<>\r\n]{1,128}""><u>(?<name>[^<>\r\n]+)</u></link>(?(gold)</color>)\z");

        // Only exact shipped port names for non-human tokens. A renamed port,
        // a personal name and a link with a different caption must survive.
        static bool ItemName(string key,out string zh)
        {
            zh=GateNames.Label(key);
            return zh!=key || (Table.Items.Contains(key) && Table.Labels.TryGetValue(key,out zh));
        }

        // AttemptSubstitution can insert an explicit name before switching to
        // pronouns. Restore its original spelling, including a possessive suffix.
        // AttemptProperName can emit a highlighted object link instead of a name.
        internal static string DisplayName(string value,string category,int person,string shortName,string linkName)
        {
            string zh;
            if(person==5 && category=="name" && !String.IsNullOrEmpty(linkName) &&
                value.StartsWith("<",StringComparison.Ordinal) && ItemName(linkName,out zh))
            {
                Match link=LinkedItem.Match(value);
                Group name=link.Groups["name"];
                if(link.Success && name.Value==linkName)
                    return value.Substring(0,name.Index)+zh+value.Substring(name.Index+name.Length);
                return value;
            }
            if(String.IsNullOrEmpty(shortName))return value;
            string suffix=category=="pos"?"的":"";
            if(!String.Equals(value,shortName+suffix,StringComparison.OrdinalIgnoreCase))return value;
            if(person==5 && ItemName(shortName,out zh))
                return zh+suffix;
            return shortName+suffix;
        }

        internal static string Localize(string category,int person,bool firstName,string value)
        {
            if (String.IsNullOrEmpty(value) || person<0 || person>5) return value;
            if (category=="name")
            {
                if (person==1) category="subj";
                else if (person==5 && value.StartsWith("the ",StringComparison.OrdinalIgnoreCase))
                {
                    // This article is emitted by the nonhuman branch of AttemptProperName.
                    // Only translate a complete known item; preserve links and custom text.
                    string name=value.Substring(4), zh;
                    return ItemName(name,out zh) ? zh : name;
                }
                else return value;
            }
            // A first occurrence can be a proper name, even if it spells "He".
            if (firstName)
            {
                if (category!="pos") return value;
                if (value.EndsWith("'s",StringComparison.Ordinal)) return value.Substring(0,value.Length-2)+"的";
                if (value.EndsWith("'",StringComparison.Ordinal)) return value.Substring(0,value.Length-1)+"的";
                return value;
            }
            string[] forms;
            return Table.FormsEn.TryGetValue(category,out forms) &&
                String.Equals(forms[person],value,StringComparison.OrdinalIgnoreCase)
                ? Table.FormsZh[category][person] : value;
        }
    }
}
