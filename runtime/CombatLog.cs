using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;

namespace OstraCN
{
    internal static class CombatLog
    {
        static readonly Regex Arrow=new Regex(@"\A<sprite=""FontSprites"" index=[23] color=""#[0-9a-fA-F]{8}"">");
        static readonly string[] Verbs=BuildVerbs();
        const string Notice=" notices something is wrong with ";
        const string With=" with a ";
        const string Barely="barely affected";

        static string[] BuildVerbs()
        {
            var result=new List<string>{" "+Barely+" "," damaged "};
            foreach(string key in Table.Impacts.Keys) result.Add(" "+key+" ");
            return result.ToArray();
        }

        // Only replace reads used to compose the UI. The stored messages and
        // the original equality comparison used to count repeats stay intact.
        internal static void Install(ManualLogSource log)
        {
            var patch=new Harmony("local.ostracn.preview.log");
            try
            {
                foreach(var pair in new[]{
                    new KeyValuePair<Type,string>(typeof(CondOwner),"GetMessageLog"),
                    new KeyValuePair<Type,string>(typeof(GUISocialCombat2),"UpdateCO"),
                    new KeyValuePair<Type,string>(typeof(GUITooltip),"SetTooltipCrew"),
                    new KeyValuePair<Type,string>(typeof(CrewSim),"MouseHandler")})
                    patch.Patch(AccessTools.DeclaredMethod(pair.Key,pair.Value),
                        transpiler:new HarmonyMethod(typeof(CombatLog),"ReadForDisplay"));
            }
            catch(Exception ex)
            {
                log.LogWarning("Message display translation unavailable: "+ex);
                try { patch.UnpatchSelf(); } catch(Exception undo) { log.LogWarning(undo); }
            }
        }

        static IEnumerable<CodeInstruction> ReadForDisplay(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo getter=AccessTools.PropertyGetter(typeof(JsonLogMessage),"strMessage");
            MethodInfo display=AccessTools.DeclaredMethod(typeof(CombatLog),"Read");
            int count=0;
            foreach(var code in instructions)
            {
                if (code.opcode==OpCodes.Callvirt && getter.Equals(code.operand))
                {
                    code.opcode=OpCodes.Call;
                    code.operand=display;
                    count++;
                }
                yield return code;
            }
            if (count!=1) throw new InvalidOperationException("Unexpected log message reads: "+count);
        }

        static string Read(JsonLogMessage row)
        {
            return Language.English ? EnglishText.Show(row.strMessage) : Display(row.strMessage,row.strColor);
        }

        internal static string LogLines(string text)
        {
            return LogMessages.Display(Delivery.DisplayHistory(text));
        }

        internal static string Display(string text,string color)
        {
            if(text!=null && text.StartsWith("收到款项，付款方：",StringComparison.Ordinal) && text.Length<96){
                var income=Regex.Match(text,@"\A收到款项，付款方：[ ]*Career Event: ([0-9.,]+) USD\z");
                if(income.Success)return "生涯收入："+income.Groups[1].Value+" 美元";
            }
            if(!String.IsNullOrEmpty(text) && !String.IsNullOrEmpty(color) &&
                Table.EndColors.Contains(color) && Table.StatusIds.ContainsKey(text))return Ended(text);
            string visible=LogLines(text);
            if(visible!=text) return visible;
            if (String.IsNullOrEmpty(text) || String.IsNullOrEmpty(color) || text.Length>4096) return text;
            if (Table.EndColors.Contains(color)) return Ended(text);
            if (color=="Neutral" && text=="Welcome, Captain.") return "欢迎你，船长。";
            if (text.Length>512 || text.IndexOf('\n')>=0 || text.IndexOf('\r')>=0) return text;
            if (color=="Badish")
            {
                int at=text.IndexOf(Notice,StringComparison.Ordinal);
                if(at>0 && at+Notice.Length<text.Length && at==text.LastIndexOf(Notice,StringComparison.Ordinal))
                    return text.Substring(0,at)+"察觉到"+text.Substring(at+Notice.Length)+"有些不对劲。";
            }
            if (color!="Bad" || !text.EndsWith(".",StringComparison.Ordinal) ||
                text.IndexOf("'s ",StringComparison.Ordinal)<0) return text;
            return Damage(text.Substring(0,text.Length-1)) ?? text;
        }

        static string Ended(string text)
        {
            // A sprite is prepended by GUIStatus.GetStatusText. Don't move it
            // into the name, and don't infer a status from English or mod text.
            int prefix=Arrow.Match(text).Length;
            string original=text.Substring(prefix);
            if (original.StartsWith("状态已结束",StringComparison.Ordinal) ||
                original.Contains("的状态已结束：")) return text;
            string title;
            if (Table.StatusIds.TryGetValue(original,out title) || Table.ExpiredFixed.TryGetValue(original,out title))
                return text.Substring(0,prefix)+"状态已结束："+title+"。";
            // For [us] + a fixed sentence, match the longest suffix first.
            // If two states share the sentence, the generator omits its name.
            if (original.Length<=512)
            {
                for(int split=1;split<original.Length && split<=96;split++)
                {
                    if (!Table.Expired.TryGetValue(original.Substring(split),out title)) continue;
                    return text.Substring(0,prefix+split)+"的状态已结束："+title+"。";
                }
            }
            // An ambiguous description or an extra pronoun is still a removal,
            // as indicated by the stock "...Remove" color, not a new condition.
            if (original.Contains("no longer")) return text;
            foreach (char ch in original)
                if (ch>='\u4e00' && ch<='\u9fff') return text.Substring(0,prefix)+"状态已结束：「"+original+"」";
            return text;
        }

        static string Damage(string body)
        {
            int siteAt=body.LastIndexOf("'s ",StringComparison.Ordinal);
            if (siteAt<=0) return null;
            string weapon="";
            int with=body.LastIndexOf(With,StringComparison.Ordinal);
            if (with>siteAt)
            {
                string name;
                if (!Table.Attacks.TryGetValue(body.Substring(with+With.Length),out name)) return null;
                weapon="（"+name+"）";
                body=body.Substring(0,with);
            }
            string site=body.Substring(siteAt+3), verb=null;
            int was=site.IndexOf(" was ",StringComparison.Ordinal);
            if (was>0)
            {
                verb=site.Substring(was+5);
                site=site.Substring(0,was);
            }
            string part;
            if (site=="armor") part="护甲";
            else if(!Table.HitSites.TryGetValue(site,out part)) return null;
            string target=body.Substring(0,siteAt), actor=null;
            if (verb==null)
            {
                // Don't split names on an ambiguous verb or on an apostrophe.
                int split=-1;
                foreach (string word in Verbs)
                {
                    int i=target.IndexOf(word,StringComparison.Ordinal);
                    if (i<0) continue;
                    if (split>=0 || i==0 || i+word.Length>=target.Length ||
                        i!=target.LastIndexOf(word,StringComparison.Ordinal)) return null;
                    split=i;
                    verb=word.Trim();
                }
                if (split<0) return null;
                actor=target.Substring(0,split);
                target=target.Substring(split+verb.Length+2);
            }
            string location=target+"的"+part;
            if (verb==Barely)
            {
                if (site!="armor") return null;
                return (actor==null ? location+"几乎没有受损" : actor+"的攻击几乎没有损伤"+location)+weapon+"。";
            }
            if (site=="armor") return null;
            string hit;
            if (verb=="damaged") hit="损伤";
            else if(!Table.Impacts.TryGetValue(verb,out hit)) return null;
            return (actor==null ? location+"被"+hit : actor+hit+"了"+location)+weapon+"。";
        }
    }
}
