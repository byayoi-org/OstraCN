using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;

namespace OstraCN
{
    // These strings are assembled by GUISocialStatus and GUISocialsRow.
    // Match only those field layouts. Names and free-form notes stay opaque.
    internal sealed class Contacts : ITextPreprocessor
    {
        internal static readonly Contacts Instance = new Contacts();
        const string TheirView = "They See Us As:";
        const string OurView = "We See Them As:";
        const string Unknown = "None Revealed Yet";
        const string NotShown = "暂未透露";
        static readonly string[] Headers = {
            "<b>Relationship Status:</b> ", "<b>Career:</b> ", "<b>Location:</b> ", "<b>Notes:</b> "
        };
        static readonly string[] Chinese = { "<b>关系状态：</b> ", "<b>职业：</b> ", "<b>位置：</b> ", "<b>备注：</b> " };
        static readonly Regex ColorLine = new Regex(@"\A(<color=#[0-9a-fA-F]{6}>)([^<>\r\n]+)</color>\z");
        static readonly Regex Age = new Regex(@"\AAge: ([0-9]{1,6})\z");
        static readonly Regex ShipLink = new Regex(
            @"\A<link=""regid:([^""<>\r\n]{1,64})""><u>([^<>\r\n]+)</u></link>\z");
        static readonly Dictionary<string,string> Relations = RelationNames();

        static Dictionary<string,string> RelationNames()
        {
            // ContactTerms includes professions and places. Only the 17 REL
            // conditions can be the last field of Add/RemoveRelationship.
            var labels=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(string en in new[]{"Acquaintance","Biological Child","Biological Father","Biological Mother",
                "Biological Sibling","Captain","Contact","Crew","Enemy","Friend","Crush","Ex-Crush",
                "Nemesis","Loopmate","Ex-Loopmate","Stranger","Investigation Victim"})
            {
                string zh=Table.ContactTerms[en];
                labels[en]=zh;
                labels[zh]=zh;
            }
            return labels;
        }

        internal static string RelationshipChange(string text)
        {
            return RelationshipChange(text,null);
        }

        // Work with the log reader's visible character offsets. Both names,
        // any enclosing links and the stored relationship remain untouched.
        internal static string RelationshipChange(string text,Action<int,int,string> replace)
        {
            const string add=" now considers ", remove=" no longer considers ", article=" a(n) ";
            if(String.IsNullOrEmpty(text) || text.Length>512 || !text.EndsWith("!",StringComparison.Ordinal))return null;
            int added=text.IndexOf(add,StringComparison.Ordinal), removed=text.IndexOf(remove,StringComparison.Ordinal);
            if((added<0)==(removed<0))return null;
            bool lost=removed>=0;
            string verb=lost?remove:add;
            int at=lost?removed:added, target=at+verb.Length;
            int mark=text.IndexOf(article,StringComparison.Ordinal), role=mark+article.Length, end=text.Length-1;
            if(at<=0 || mark<=target || role>=end || text.LastIndexOf(verb,StringComparison.Ordinal)!=at ||
               text.IndexOfAny(new[]{'<','>','\r','\n'})>=0 || Char.IsWhiteSpace(text[0]) ||
               Char.IsWhiteSpace(text[at-1]) || Char.IsWhiteSpace(text[target]) || Char.IsWhiteSpace(text[mark-1]))return null;
            string title;
            if(!Relations.TryGetValue(text.Substring(role,end-role),out title))return null;
            string action=lost?"不再把":"现在把", ending=lost?"了。":"了！";
            if(replace!=null)
            {
                replace(at,target,action);
                replace(mark,role,"当作");
                replace(role,end,title);
                replace(end,end+1,ending);
            }
            return text.Substring(0,at)+action+text.Substring(target,mark-target)+"当作"+title+ending;
        }

        internal static bool TryStatus(string name,out string zh)
        {
            // A hidden entry in the native social filter has no general label.
            if(name=="AntiHypo-V Course Complete"){zh="抗低血容量治疗完成";return true;}
            return DisplayIds.StatusField(name,out zh) || Table.ContactStatus.TryGetValue(name,out zh);
        }

        public string PreprocessText(string text)
        {
            if (Language.English) return text;
            if (String.IsNullOrEmpty(text) || text.Length > 32768) return text;
            if (text.StartsWith("<b>",StringComparison.Ordinal)) return Contact(text);
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            string[] rows = text.Split(new[]{newline},StringSplitOptions.None);
            if (text.StartsWith("<color=#",StringComparison.Ordinal))
            {
                for (int i=0;i<rows.Length;i++)
                {
                    Match line = ColorLine.Match(rows[i]);
                    string label;
                    if (line.Success && TryStatus(line.Groups[2].Value,out label))
                        rows[i] = line.Groups[1].Value + label + "</color>";
                }
            }
            else if (!About(rows)) return text;
            return String.Join(newline,rows);
        }

        static string Term(string source)
        {
            string zh;
            return Table.ContactTerms.TryGetValue(source,out zh) ? zh : source;
        }

        static bool About(string[] rows)
        {
            int i=0;
            if (rows[0]==TheirView || rows[0]==OurView)
            {
                rows[0]=rows[0]==TheirView ? "对方眼中的我：" : "我眼中的对方：";
                i=1;
                while (i<rows.Length && rows[i].Length!=0)
                {
                    rows[i]=rows[i]=="None" ? "无" : Term(rows[i]);
                    i++;
                }
                if (i<2 || i==rows.Length) return false;
            }
            while (i<rows.Length && rows[i].Length==0) i++;
            if (i<rows.Length && rows[i].StartsWith("Age: ",StringComparison.Ordinal))
            {
                Match age = Age.Match(rows[i]);
                if (!age.Success || i+2>=rows.Length ||
                    !rows[i+1].StartsWith("Career: ",StringComparison.Ordinal) ||
                    !rows[i+2].StartsWith("Homeworld: ",StringComparison.Ordinal)) return false;
                rows[i] = "年龄："+age.Groups[1].Value;
                rows[i+1] = "职业："+Term(rows[i+1].Substring("Career: ".Length));
                string home=rows[i+2].Substring("Homeworld: ".Length);
                // A missing homeworld uses Append("?") without AppendLine.
                if (home=="?"+Unknown) home="?"+NotShown;
                rows[i+2]="出身地："+Term(home);
                i+=3;
                if (i<rows.Length && rows[i].StartsWith("Strata: ",StringComparison.Ordinal))
                {
                    rows[i]="法律身份："+Term(rows[i].Substring("Strata: ".Length));
                    i++;
                }
                else if (home!="?" && home!="?"+NotShown) return false;
            }
            if (i<rows.Length && (rows[i]==Unknown || rows[i]==NotShown)) rows[i++]=NotShown;
            for (;i<rows.Length;i++) if (rows[i].Length!=0) return false;
            return true;
        }

        static string Location(string value)
        {
            if (value=="ERROR: MISSING SHIP") return "错误：找不到飞船";
            if (value=="Missing") return "失踪";
            if (value=="Deceased") return "已故";
            Match link=ShipLink.Match(value);
            if (!link.Success) return value;
            Group name=link.Groups[2];
            string display=Atlas.MapName(link.Groups[1].Value,name.Value);
            return value.Substring(0,name.Index)+display+value.Substring(name.Index+name.Length);
        }

        static string Contact(string text)
        {
            // Separate just the four stock lines. The remaining event history can
            // contain any line endings, contact names, links or translated text.
            int first=text.IndexOf('\n');
            if (first<0) return text;
            string newline=first>0 && text[first-1]=='\r' ? "\r\n" : "\n";
            string[] rows=text.Split(new[]{newline},5,StringSplitOptions.None);
            if (rows.Length<4) return text;
            for (int i=0;i<4;i++)
            {
                if (rows[i].StartsWith(Headers[i],StringComparison.Ordinal)) rows[i]=rows[i].Substring(Headers[i].Length);
                else if (rows[i].StartsWith(Chinese[i],StringComparison.Ordinal)) rows[i]=rows[i].Substring(Chinese[i].Length);
                else return text;
            }
            string[] roles=rows[0].Split(new[]{", "},StringSplitOptions.None);
            bool known=true;
            for (int i=0;i<roles.Length;i++)
            {
                roles[i]=Term(roles[i]);
                if (!Table.ContactTerms.ContainsValue(roles[i])) known=false;
            }
            rows[0]=String.Join(known ? "、" : ", ",roles);
            rows[1]=rows[1]=="n/a" ? "不适用" : Term(rows[1]);
            if ((rows[2]=="Missing" || rows[2]=="Deceased") && rows[3]==rows[2]) rows[3]=Location(rows[2]);
            rows[2]=Location(rows[2]);
            for (int i=0;i<4;i++) rows[i]=Chinese[i]+rows[i];
            return String.Join(newline,rows);
        }
    }
}
