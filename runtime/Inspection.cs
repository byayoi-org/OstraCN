using System;
using System.Text.RegularExpressions;

namespace OstraCN
{
    // GUITooltip selects distinct formats for inspected objects, unfinished
    // installations, work orders and crew. Avoid looking up arbitrary prose.
    internal static class Inspection
    {
        const string Install = "Install job requires ";
        const string Parts = "Parts in lot: ";
        const string Shift = ", <b>Active Shift:</b> ";
        const string Captain = ", <b>Captain</b>";
        const string Crew = ", <b>Crew</b>";
        const string Current = "<b>Current:</b>";
        const string Log = "<b>Log:</b>";
        const string Num = @"[+-]?[0-9]{1,30}";
        const string Grouped = @"[+-]?[0-9]{1,30}(?:[.,' \u00a0\u202f][0-9]{3}){0,6}";
        static readonly Regex Mass = new Regex(@"\A"+Num+@"[.,][0-9]{2}kg\z");
        static readonly Regex Percent = new Regex(@"\A"+Num+@"[.,][0-9]{2}%\z");
        static readonly Regex Fuel = new Regex(@"\A"+Grouped+@"[.,][0-9]{3}kg\z");
        static readonly Regex Pressure = new Regex(@"\A(?:0% \(0kPa\)|"+Grouped+@"[.,][0-9]{2}kPa|"+
            Num+@"(?:[.,][0-9])?% \("+Grouped+@"[.,][0-9]{2}kPa\))\z");
        static readonly Regex Progress = new Regex(@"\A(Install|Uninstall) Progress: ("+
            Num+@"(?:[.,][0-9]{1,20})?(?:E[+-][0-9]{1,3})?%)\z");
        static readonly Regex Ago = new Regex(@", ("+Grouped+@")s ago\z");
        static readonly string[] Stats = {
            "Mass: ", "Mass of stack: ", "Condition: ", "Charge: ", "Pressure: ",
            "Deuterium (Liquid): ", "He-3 (Liquid): "
        };
        static readonly string[] StatNames = {
            "质量：", "整堆质量：", "完好度：", "电量：", "气压：", "液态重水（D2O）：", "液态氦-3："
        };
        static readonly Regex[] Values = { Mass, Mass, Percent, Percent, Pressure, Fuel, Fuel };
        static readonly string[] Actions = { "Install", "Uninstall", "Repair", "Dismantle", "Haul", "Scrap", "Restore", "Maintain" };
        static readonly string[] Jobs = { "安装", "拆卸", "维修", "拆解", "搬运", "拆成废料", "翻新", "保养" };

        static string Item(string name)
        {
            string gate=GateNames.Label(name);
            if(gate!=name)return gate;
            string zh;
            return Table.Items.Contains(name) && Table.Labels.TryGetValue(name,out zh) ? zh : DetailText.Planned(name) ?? name;
        }

        static bool ObjectInfo(string[] rows)
        {
            int first=rows.Length-1;
            while (first>0 && rows[first-1]!="") first--;
            if (first<2 || !rows[first].StartsWith(Stats[0],StringComparison.Ordinal)) return false;
            int k=0;
            for (int i=first;i<rows.Length;i++)
            {
                while (k<Stats.Length && !rows[i].StartsWith(Stats[k],StringComparison.Ordinal)) k++;
                if (k==Stats.Length) return false;
                string value=rows[i].Substring(Stats[k].Length);
                if (!Values[k].IsMatch(value)) return false;
                rows[i]=StatNames[k++]+value;
            }
            rows[0]=Item(rows[0]);
            return true;
        }

        static bool Installation(string[] rows)
        {
            if (rows.Length<3 || rows.Length>7 || rows.Length%2==0 || rows[1]!="" ||
                !rows[2].StartsWith(Parts,StringComparison.Ordinal)) return false;
            string item=rows[0].Substring(Install.Length), supplied=rows[2].Substring(Parts.Length);
            if (item.Length==0 || supplied.Length==0) return false;
            rows[0]="安装所需："+Item(item);
            rows[2]="已备零件："+(supplied=="None" ? "无" : Item(supplied));
            bool uninstall=false;
            for (int i=4;i<rows.Length;i+=2)
            {
                Match m=Progress.Match(rows[i]);
                if (rows[i-1]!="" || !m.Success || uninstall) return false;
                uninstall=m.Groups[1].Value=="Uninstall";
                if (i>4 && !uninstall) return false;
                rows[i]=(uninstall?"拆卸进度：":"安装进度：")+m.Groups[2].Value;
            }
            return true;
        }

        static bool Order(string[] rows,int start,int end)
        {
            if (end-start<3 || rows[start]=="" || rows[start+1]!="") return false;
            bool changed=false, rules=false;
            string status=rows[start+2];
            bool task=status=="Unclaimed" || status=="Claimed (batch)" ||
                status.StartsWith("Last attempt by ",StringComparison.Ordinal) ||
                status.StartsWith("Claimed by ",StringComparison.Ordinal) || status.Contains(LogMessages.HaulFailure);
            for (int i=start+2;i<end;i++)
            {
                string s=rows[i];
                if(task){
                    rows[i]=i==start+2?TaskStatus.Instance.PreprocessText(s):LogMessages.Display(s);
                    changed|=s!=rows[i];
                }
                else if (s=="Tools required:" || s=="Input items required:")
                {
                    if (i+1>=end || !rows[i+1].StartsWith("{",StringComparison.Ordinal)) continue;
                    rows[i]=s=="Tools required:" ? "所需工具：" : "所需材料：";
                    changed=rules=true;
                }
                else if (s.StartsWith(Parts,StringComparison.Ordinal) && s.Length>Parts.Length)
                {
                    string names=s.Substring(Parts.Length);
                    rows[i]="已备零件："+(Labels.ItemList(names) ?? names);
                    changed=true;
                    rules=false;
                }
                else if (rules && s.StartsWith("{",StringComparison.Ordinal)) rows[i]=Choices.Rule(s);
                else rules=false;
            }
            if (!changed) return false;
            rows[start]=OrderTitle(rows[start]);
            return true;
        }

        static string OrderTitle(string text)
        {
            int space=text.IndexOf(' ');
            if(space<=0)return text;
            string action=text.Substring(0,space);
            int index=Array.IndexOf(Actions,action);
            if (index<0) index=Array.IndexOf(Jobs,action);
            return index>=0?Jobs[index]+" "+Item(text.Substring(space+1)):text;
        }

        static string CrewTitle(string line)
        {
            string suffix="";
            int shift=line.LastIndexOf(Shift,StringComparison.Ordinal);
            if (shift>0 && shift+Shift.Length<line.Length)
            {
                string value=line.Substring(shift+Shift.Length);
                if (value=="Free") value="自由活动";
                else if (value=="Sleep") value="睡眠";
                else if (value=="Work") value="工作";
                suffix="，<b>当前班次：</b>"+value;
                line=line.Substring(0,shift);
            }
            if (line.EndsWith(Captain,StringComparison.Ordinal))
                line=line.Substring(0,line.Length-Captain.Length)+"，<b>船长</b>";
            else if (line.EndsWith(Crew,StringComparison.Ordinal))
                line=line.Substring(0,line.Length-Crew.Length)+"，<b>船员</b>";
            return line+suffix;
        }

        static bool CrewInfo(string[] rows)
        {
            int current=Array.IndexOf(rows,Current);
            if ((current!=2 && current!=3) || rows[current-1]!="" ||
                (current==3 && !rows[1].StartsWith("<b><color=#cc3521>(",StringComparison.Ordinal))) return false;
            int log=Array.IndexOf(rows,Log,current+1);
            if (log<current+3 || log+1>=rows.Length || rows[log-1]!="") return false;
            rows[0]=CrewTitle(rows[0]);
            rows[current]="<b>当前行动：</b>";
            rows[log]="<b>日志：</b>";
            if (rows[current+1]=="none" && log==current+3) rows[current+1]="无";
            if (rows[log+1]=="none" && (log+2==rows.Length || rows[log+2]=="")) rows[log+1]="无";
            bool history=false, failed=false;
            for (int i=log+2;i<rows.Length;i++)
            {
                if (rows[i-1]=="" && rows[i]=="<b>Planned:</b>") rows[i]="<b>计划行动：</b>";
                else if (rows[i-1]=="" && rows[i]=="<b>Last Failed Work Attempts:</b>")
                {
                    rows[i]="<b>最近失败的工作尝试：</b>";
                    history=failed=true;
                }
                else if (rows[i-1]=="" && rows[i]=="<b>Last Active Pledge:</b>")
                {
                    rows[i]="<b>上次执行的承诺：</b>";
                    history=true;
                    failed=false;
                }
                else if (history){
                    var ago=Ago.Match(rows[i]);
                    if(!ago.Success)continue;
                    string entry=rows[i].Substring(0,ago.Index);
                    // A model name may itself contain ": ". Prefer the actual
                    // work failure prefix over the first colon in the name.
                    int split=entry.IndexOf(": 无法照办。",StringComparison.Ordinal);
                    if(split<0)split=entry.IndexOf(": ",StringComparison.Ordinal);
                    if(failed && split>0){
                        string title=OrderTitle(entry.Substring(0,split));
                        string reason=LogMessages.Display(entry.Substring(split+2));
                        entry=title+"："+reason.TrimEnd(' ','\t','。');
                    }
                    rows[i]=entry+"，"+ago.Groups[1].Value+" 秒前";
                }
            }
            return true;
        }

        internal static string Display(string text)
        {
            if (String.IsNullOrEmpty(text) || text.Length>8192 || text.IndexOf('\n')<0) return null;
            bool crew=text.Contains("\n"+Current);
            bool installation=text.StartsWith(Install,StringComparison.Ordinal);
            bool mass=text.Contains("\nMass: ");
            bool task=text.Contains("\nLast attempt by ") || text.Contains("\nClaimed by ") ||
                text.Contains("\nUnclaimed") || text.Contains("\nClaimed (batch)") || text.Contains(LogMessages.HaulFailure);
            if (!crew && !installation && !mass && !task && !text.Contains("\nTools required:") &&
                !text.Contains("\nInput items required:") && !text.Contains("\n"+Parts)) return null;
            // The game inserts LF around headings, while an embedded log or
            // description can contain CRLF. Keep each separator where it was.
            string[] rows=text.Split('\n');
            bool[] crlf=null;
            if (text.IndexOf('\r')>=0)
            {
                crlf=new bool[rows.Length-1];
                for (int i=0;i<crlf.Length;i++)
                {
                    if (!rows[i].EndsWith("\r",StringComparison.Ordinal)) continue;
                    crlf[i]=true;
                    rows[i]=rows[i].Substring(0,rows[i].Length-1);
                }
            }
            bool changed=false;
            if (crew) changed=CrewInfo(rows);
            else if (installation) changed=Installation(rows);
            else if (mass) changed=ObjectInfo(rows);
            else
            {
                int start=0;
                for (int i=0;i<=rows.Length;i++)
                {
                    if (i<rows.Length && rows[i]!="--------") continue;
                    changed|=Order(rows,start,i);
                    start=i+1;
                }
            }
            if (!changed) return null;
            if (crlf!=null)
                for (int i=0;i<crlf.Length;i++)
                    if (crlf[i]) rows[i]+="\r";
            return String.Join("\n",rows);
        }
    }
}
