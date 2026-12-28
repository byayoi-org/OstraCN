using System;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;

namespace OstraCN
{
    // GUISocialCombat2 builds previews from the translated title, social
    // stats, item requirements and ledger. Keep the original TMP string.
    internal sealed class Choices : ITextPreprocessor
    {
        internal static readonly Choices Instance = new Choices();
        internal static readonly Choices Tooltips = new Choices();
        const string Us = "Us: ";
        const string Them = "Them: ";
        const string Dim = "<alpha=#80>";
        const string Reset = "<alpha=#FF>";
        const string Funds = "Funds: $";
        const string Receive = "Receive: <color=green>$";
        const string Cost = "Cost: <color=red> -$";
        const string End = "</color>";
        static readonly string[] Actions = { "Consumes one ", "Uses one ", "Requires ", "Not always available.", "Keeps control." };
        static readonly string[] Headers = { "<b>We need:</b>", "<b>We can't be:</b>", "<b>Effects:</b>",
            "<b>Tools required:</b>", "<b>Items given:</b>", "<b>Items consumed:</b>" };
        static readonly string[] Headings = { "<b>所需条件：</b>", "<b>排除条件：</b>", "<b>效果：</b>",
            "<b>所需工具：</b>", "<b>交出物品：</b>", "<b>消耗物品：</b>" };
        static readonly Regex Amount = new Regex(@"\A[0-9](?:[0-9,.' \u00a0\u202f]{0,30}[0-9])?\z");
        static readonly Regex Arrows = new Regex(@"\A(?<stat>[^<>\r\n]{1,60})(?:<sprite=""FontSprites"" index=[23] color=""#[0-9a-fA-F]{8}"">){1,3}\z");
        static readonly Regex ItemRule = new Regex(@"\A\{(?<rule>[^{}\r\n<>]+)\}(?: x[0-9]+(?:[.,][0-9]+)?)?\z");
        static readonly Regex Colored = new Regex(@"(?<=<color=#[a-fA-F0-9]{6}>)[^<>\r\n]+(?=</color>)");

        static string Condition(string name)
        {
            string zh;
            if (Table.Conditions.Contains(name) && Table.Labels.TryGetValue(name,out zh)) return zh;
            // GetReqUsedSuffix draws from the social filters, including
            // simple conditions and skills outside the general label table.
            if (Contacts.TryStatus(name,out zh)) return zh;
            return QualityName(name) ?? name;
        }

        // CondTrigger.RulesInfo displays hidden tags in the list of tools,
        // trades and items consumed. They are not general-purpose UI labels.
        internal static string QualityName(string key)
        {
            switch(key)
            {
                case "Defy": case "Reminisce": case "Share Another Story":
                case "Banter: Breakout": case "Throw a Pass": case "Pretend to Catch":
                case "Invite for Drink": case "Dark Joke": case "Reassure":
                case "Fish for Compliment": case "Insult": case "Encourage":
                case "PDA Cartridge":
                    return Table.Labels[key];
                case "PDA":return "PDA";
                case "HoursLeft":return "仍在有效期内";
                case "Warriors suck. Go Shooters!":return "勇士队真烂，射手队加油！";
                case "Shooters suck. Go Warriors!":return "射手队真烂，勇士队加油！";
                case "Pretend to Fumble.":return "假装失手掉球";
                case "Inspire Purpose":return "激发使命感";
                case "IsSocialVenusStory":return "金星轶事";
                case "Name Drop Your Criminal Contact":return "搬出认识的黑道人物";
                case "Name Drop Your Law Enforcement Contact":return "搬出认识的执法人员";
                case "Name Drop Your Corporate Management Contact":return "搬出认识的公司高管";
                case "Related to the meat plot":return "与永续蛋白计划有关";
                case "Slotted":return "已装备";
                case "Point Defense Cannon":return "点防御炮";
                case "Stabilizer":return "主动稳定器";
                case "Rotor":return "重型升力旋翼";
                case "3x3":return "3×3";
                case "PLOT_Ceres_Brain_Case":return "脑匣";
                case "Death Case File":return "死因调查案卷";
                case "Clue from Victim":return "死者身上的线索";
                default:return null;
            }
        }

        // Only a new "Is " clause terminates the previous one. A social
        // item can be a complete sentence or contain an abbreviation.
        internal static string[] SplitClauses(string rule)
        {
            return Regex.Split(rule.Substring(0,rule.Length-1),@"\. (?=Is )");
        }

        static string Score(string line)
        {
            bool dim=line.StartsWith(Dim+Them,StringComparison.Ordinal) && line.EndsWith(Reset,StringComparison.Ordinal);
            bool us=line.StartsWith(Us,StringComparison.Ordinal);
            if (!dim && !us && !line.StartsWith(Them,StringComparison.Ordinal)) return line;
            int first=dim ? Dim.Length+Them.Length : (us ? Us.Length : Them.Length);
            string[] parts=line.Substring(first,line.Length-first-(dim?Reset.Length:0))
                .Split(new[]{", "},StringSplitOptions.None);
            for (int i=0;i<parts.Length;i++)
            {
                Match m=Arrows.Match(parts[i]);
                if (!m.Success) return line;
                string stat=m.Groups["stat"].Value;
                parts[i]=Condition(stat)+parts[i].Substring(stat.Length);
            }
            return (dim?Dim:"")+(us?"我方：":"对方：")+String.Join("、",parts)+(dim?Reset:"");
        }

        // "Elec. Eng. Textbook. Uses one P.A. Terminal." contains several
        // internal periods. Only extend the boundary for an exact stock item.
        static int OptionEnd(string line,int start,bool item)
        {
            int first=-1;
            for(int end=line.IndexOf('.',start);end>=0;end=line.IndexOf('.',end+1))
            {
                if(end+1<line.Length && line[end+1]!=' ')continue;
                // Training: Elec. Engineering 0% and similar skills.
                if(!item && end>start && line[end-1]!=')')continue;
                if(first<0)first=end;
                if(!item || end-start>128)break;
                string translated;
                if(Labels.TryItem(line.Substring(start,end-start),out translated))return end;
            }
            return first;
        }

        // Validate the entire sequence in game order before emitting any fragment.
        static string Options(string line)
        {
            int start=0;
            StringBuilder result=null;
            for (int i=0;i<Actions.Length && start<line.Length;i++)
            {
                string prefix=Actions[i];
                if (String.CompareOrdinal(line,start,prefix,0,prefix.Length)!=0) continue;
                start+=prefix.Length;
                if (result==null) result=new StringBuilder();
                if (i>=3) result.Append(i==3 ? "并非总能使用。" : "保持主动权。");
                else
                {
                    int end=OptionEnd(line,start,i!=2);
                    if (end<=start) return line;
                    string value=line.Substring(start,end-start), zh;
                    if (value.IndexOf('<')>=0 || value.IndexOf('>')>=0) return line;
                    if (i==2)
                    {
                        if (value.Length<3 || value[0]!='(' || value[value.Length-1]!=')') return line;
                        result.Append("需要：").Append(Condition(value.Substring(1,value.Length-2))).Append("。");
                    }
                    else
                    {
                        if (Labels.TryItem(value,out zh)) value=zh;
                        result.Append(i==0?"消耗：":"使用：").Append(value).Append(" ×1。");
                    }
                    start=end+1;
                }
                if (start<line.Length)
                {
                    if (line[start]!=' ') return line;
                    start++;
                    if (start==line.Length) result.Append(" ");
                }
            }
            return result!=null && start==line.Length ? result.ToString() : line;
        }

        static string PreviewLine(string line)
        {
            if (line.StartsWith(Funds,StringComparison.Ordinal))
            {
                string n=line.Substring(Funds.Length);
                if (Amount.IsMatch(n.StartsWith("-",StringComparison.Ordinal)?n.Substring(1):n)) return "资金：$"+n;
                return line;
            }
            if (line.EndsWith(End,StringComparison.Ordinal))
            {
                bool cost=line.StartsWith(Cost,StringComparison.Ordinal);
                if (!cost && !line.StartsWith(Receive,StringComparison.Ordinal)) return line;
                string prefix=cost?Cost:Receive;
                if (!Amount.IsMatch(line.Substring(prefix.Length,line.Length-prefix.Length-End.Length))) return line;
                return (cost?"花费：":"收入：")+line.Substring(prefix.IndexOf('<'));
            }
            if (line.EndsWith(")",StringComparison.Ordinal))
            {
                int p=line.IndexOf(" (",StringComparison.Ordinal);
                if (p>0) {
                    string option, id=line.Substring(0,p);
                    if(!Table.StoryIds.TryGetValue(id,out option))option=id;
                    return option+" ("+Condition(line.Substring(p+2,line.Length-p-3))+")";
                }
            }
            return Options(Score(line));
        }

        static string ConditionList(string list)
        {
            string[] names=list.Split(new[]{", "},StringSplitOptions.None);
            for (int i=0;i<names.Length;i++) names[i]=Condition(names[i]);
            return String.Join("、",names);
        }

        // GUITooltip.GetItemQualityList wraps CondTrigger.RulesInfo in braces,
        // followed by an optional quantity. Custom failure messages stay intact.
        internal static string Rule(string line)
        {
            Match match=ItemRule.Match(line);
            if (!match.Success) return line;
            string rule=match.Groups["rule"].Value;
            if (!rule.StartsWith("Is ",StringComparison.Ordinal) || !rule.EndsWith(".",StringComparison.Ordinal)) return line;
            string[] clauses=SplitClauses(rule);
            for (int i=0;i<clauses.Length;i++)
            {
                if (!clauses[i].StartsWith("Is ",StringComparison.Ordinal)) return line;
                bool not=clauses[i].StartsWith("Is NOT ",StringComparison.Ordinal);
                string value=clauses[i].Substring(not?7:3);
                if (value.Length==0 || value.Contains("MISSING: ")) return line;
                int and=value.LastIndexOf(", and ",StringComparison.Ordinal);
                int or=value.LastIndexOf(", or ",StringComparison.Ordinal);
                string body=and>=0 ? ConditionList(value.Substring(0,and))+"和"+Condition(value.Substring(and+6)) :
                    or>=0 ? ConditionList(value.Substring(0,or))+"或"+Condition(value.Substring(or+5)) : ConditionList(value);
                if(body.Contains(". "))return line; // Unrecognized free-form text.
                clauses[i]=(not?"排除：":"需要：")+body;
            }
            return "{"+String.Join("。",clauses)+line.Substring(1+rule.Length);
        }

        public string PreprocessText(string text)
        {
            if (Language.English) return EnglishText.Show(text);
            if (String.IsNullOrEmpty(text) || text.Length>8192) return text;
            bool tooltip=this==Tooltips;
            if (tooltip)
            {
                string display=SkillTips.Display(text,false) ?? Injury.Display(text) ?? Inspection.Display(text);
                if (display!=null) return display;
            }
            if (tooltip && (!text.StartsWith("<b>",StringComparison.Ordinal) || text.IndexOf('\n')<0))
                return Labels.Instance.PreprocessText(text);
            string[] rows=text.Split('\n');
            int section=-1;
            bool changed=false, stakes=false, scored=false;
            for (int i=0;i<rows.Length;i++)
            {
                bool cr=rows[i].EndsWith("\r",StringComparison.Ordinal);
                string raw=cr?rows[i].Substring(0,rows[i].Length-1):rows[i], s=raw;
                if (s.Length==0) { section=-1; stakes=false; continue; }
                if (!tooltip)
                {
                    string option;
                    s=Table.StoryIds.TryGetValue(raw,out option) ? option : PreviewLine(raw);
                    if (i>0 && s!=raw && (raw.StartsWith(Us,StringComparison.Ordinal)
                        || raw.StartsWith(Them,StringComparison.Ordinal) || raw.StartsWith(Dim+Them,StringComparison.Ordinal)))
                        scored=true;
                }
                else
                {
                    int header=Array.IndexOf(Headers,raw.TrimEnd(' '));
                    string title;
                    if(i==0 && raw.StartsWith("<b>",StringComparison.Ordinal) && raw.EndsWith("</b>",StringComparison.Ordinal) &&
                        raw.Length>7 && DisplayIds.Caption(raw.Substring(3,raw.Length-7),out title)) s="<b>"+title+"</b>";
                    else if (i>0 && header>=0)
                    {
                        section=header;
                        s=Headings[header]+raw.Substring(Headers[header].Length);
                    }
                    else if (section==0 || section==1) { s=ConditionList(raw); section=-1; }
                    else if (section==2) s=Options(Score(raw));
                    else if (section>=3) s=Rule(raw);
                    else if (stakes) s=Colored.Replace(raw,m=>Condition(m.Value));
                    stakes=raw=="若目标满足以下条件则成功：" || raw=="若目标满足以下条件则失败：";
                }
                if (s!=raw) { rows[i]=s+(cr?"\r":""); changed=true; }
            }
            // GenerateSkillChatter supplies a raw condition name on the first line.
            // Only a validated social score authorizes this header lookup.
            if (scored)
            {
                bool cr=rows[0].EndsWith("\r",StringComparison.Ordinal);
                string key=cr?rows[0].Substring(0,rows[0].Length-1):rows[0];
                if (key.Length!=0) rows[0]=Condition(key)+(cr?"\r":"");
            }
            return changed ? String.Join("\n",rows) : Labels.Instance.PreprocessText(text);
        }
    }
}
