using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace OstraCN
{
    // Scoped to the relevant controls: "Full", "Balance" and names in a
    // generated career summary must not change in unrelated screens.
    internal sealed class StartPanels : ITextPreprocessor
    {
        internal static readonly StartPanels Career=new StartPanels();
        internal static readonly StartPanels Skill=new StartPanels();
        internal static readonly StartPanels SkillBody=new StartPanels();
        internal static readonly StartPanels Sidebar=new StartPanels();
        internal static readonly StartPanels SkillChanges=new StartPanels();
        internal static readonly StartPanels Arrows=new StartPanels();
        internal static readonly StartPanels Traits=new StartPanels();
        internal static readonly StartPanels Flicker=new StartPanels();
        internal static readonly StartPanels Controls=new StartPanels();
        internal static readonly StartPanels Instruments=new StartPanels();
        static readonly Regex DistanceTime=new Regex(@"\ARNG:([ \t]*[-+0-9.,:a-zA-Z°/ ]{1,24}\r?\n)ETA:([ \t]*[-+0-9.,:a-zA-Z°/ ]{1,24})\z");
        static readonly Regex BearingSpeed=new Regex(@"\ABRG:([ \t]*[-+0-9.,:a-zA-Z°/ ]{1,24}\r?\n)VCRS:([ \t]*[-+0-9.,:a-zA-Z°/ ]{1,24})\z");
        static readonly Regex Points=new Regex(@"\APOINTS LEFT ([+-]?[0-9]{1,6})\z");
        static readonly Regex TotalCost=new Regex(@"\A<b>Total Cost: </b>([+−-]?[0-9]{1,6}(?:\.[0-9]{1,3})? ?(?:年|个月|月|周|天)[ \t]*(?:\r?\n)?)\z");
        static readonly Regex SkillRow=new Regex(@"(?m)^(<b>[+−-] )([^<>\r\n]+)(</b>[ \t]*\r?)$");
        static readonly string[] Separator={", "};
        const string Header="<b>技能与特质：</b> ";

        // The credits mix embedded LF with StringBuilder.AppendLine (CRLF).
        internal static string Credits(string text)
        {
            if (text==Table.CreditsEn)return Table.CreditsZh;
            if (text.Replace("\r\n","\n")!=Table.CreditsEn)return text;
            string[] original=text.Split('\n'), localized=Table.CreditsZh.Split('\n');
            for(int i=0;i<original.Length;i++)
                if(original[i].EndsWith("\r",StringComparison.Ordinal))localized[i]+="\r";
            return String.Join("\n",localized);
        }

        internal static StartPanels Select(Component text)
        {
            var tr=text.transform;
            if (!tr.parent) return null;
            string name=tr.name,parent=tr.parent.name;
            var game=Play.Select(text,name,parent);
            if(game!=null)return game;
            if(tr.parent.parent && (
                (tr.parent.parent.name=="pnlHUD" &&
                    ((parent=="pnlBattTime" && name=="lbl") ||
                    ((name=="lblInt" || name=="lblExt") && (parent=="pnlO2" || parent=="pnlTemp" || parent=="pnlPress")))) ||
                (tr.parent.parent.name=="goDockSys" &&
                    ((name=="txtRNGETA" && parent=="pnlRNGETA") || (name=="txtBRGVCRS" && parent=="pnlBRGVCRS")))))
            {
                var label=text as TMP_Text;
                if(label && !label.enableAutoSizing){
                    label.fontSizeMax=label.fontSize;
                    label.fontSizeMin=Math.Min(6f,label.fontSizeMax);
                    label.enableAutoSizing=true;
                }
                return Instruments;
            }
            if(name=="Label" && parent=="chkBlueMulti(Clone)" && text.GetComponentInParent<GUIChargenCareer>(true))return Skill;
            if(name=="txtBody" && text.GetComponentInParent<GUITooltip2>(true))return SkillBody;
            if (name=="txt" && parent=="RotatedChild" && tr.parent.parent && tr.parent.parent.parent &&
                tr.parent.parent.parent.name=="pnlInteractionNav") return Arrows;
            if (name=="lblLeftTMP(Clone)" && text.GetComponentInParent<GUIChargenCareer>(true))
            {
                if(parent=="pnlSidebarContent")return Sidebar;
                if(parent=="pnlColumnLists(Clone)" && tr.parent.parent && tr.parent.parent.name=="pnlSidebarContent")
                    return SkillChanges;
            }
            if (((name=="lblLeft(Clone)" && parent=="pnlMainContent") || (name=="txt" && parent=="pnlCareerContact(Clone)")) &&
                text.GetComponentInParent<GUIChargenCareer>(true)) return Career;
            if ((name=="lblPointsGreen" || name=="lblPointsRed" || name=="lblBalance" || name=="lblTitle" ||
                 text is TMP_Text && ((TMP_Text)text).text=="BALANCE") && text.GetComponentInParent<GUIChargenTraits>(true))
                return Traits;
            if (name=="Label" && parent=="ddFlickerAmount" && text.GetComponentInParent<GUIOptions>(true))
                return Flicker;
            if(name=="Item Label" && text.GetComponentInParent<GUIOptions>(true))
                for(var p=tr.parent;p!=null;p=p.parent)
                    if(p.name=="ddFlickerAmount" || p.name=="rowFlickerAmount")return Flicker;
            if ((name=="txtCurrentDevice" || parent=="btnReset" || parent=="ToggleLock") &&
                text.GetComponentInParent<GUIOptions>(true)) return Controls;
            return null;
        }

        // Interaction.ApplyEffects appends English fragments even after the
        // relationship, job and colony have been localized by the native mod.
        static string NewContact(string line)
        {
            bool english=line.StartsWith("New ",StringComparison.Ordinal);
            if(!english && !line.StartsWith("新结识：",StringComparison.Ordinal))return line;
            string suffix=line.EndsWith(".\r",StringComparison.Ordinal)?"\r":"";
            int end=line.Length-1-suffix.Length;
            if(end<=4 || line[end]!='.')return line;
            int name=line.IndexOf(": ",4,StringComparison.Ordinal);
            string origin=english?" from ":"，来自";
            int from=line.LastIndexOf(origin,StringComparison.Ordinal);
            if(name<=4 || from<=name+2 || from+origin.Length>=end)return line;
            string role=line.Substring(4,name-4);
            if(!Regex.IsMatch(role,@"\A[\u4e00-\u9fff/、（）·]{1,72}\z"))return line;
            string person=line.Substring(name+2,from-name-2);
            int job=person.LastIndexOf(", ",StringComparison.Ordinal);
            if(job>0 && job+2<person.Length && Regex.IsMatch(person.Substring(job+2),@"\A[\u4e00-\u9fff·（）]{1,40}\z"))
                person=person.Substring(0,job)+"，"+person.Substring(job+2);
            string colony=line.Substring(from+origin.Length,end-from-origin.Length);
            return "新增联系人（"+role+"）："+person+"，来自"+colony+"。"+suffix;
        }

        static string TranslateSkillRow(Match row)
        {
            string name=row.Groups[2].Value,zh;
            if(!Table.CareerSkills.TryGetValue(name,out zh) &&
                (!Table.Conditions.Contains(name) || !Table.Labels.TryGetValue(name,out zh)))return row.Value;
            return row.Groups[1].Value+zh+row.Groups[3].Value;
        }

        static string Summary(string text)
        {
            if (text.IndexOf(Header,StringComparison.Ordinal)<0 && !text.Contains("New ") && !text.Contains("新结识："))return text;
            var lines=text.Split('\n');
            for(int i=0;i<lines.Length;i++)
            {
                string s=lines[i];
                if(!s.StartsWith(Header,StringComparison.Ordinal))
                {
                    lines[i]=NewContact(s);
                    continue;
                }
                string tail=s.EndsWith("\r",StringComparison.Ordinal)?"\r":"";
                string list=s.Substring(Header.Length,s.Length-Header.Length-tail.Length);
                if(!list.EndsWith(".",StringComparison.Ordinal))continue;
                var parts=list.Substring(0,list.Length-1).Split(Separator,StringSplitOptions.None);
                for(int j=0;j<parts.Length;j++)
                {
                    string zh;
                    if(Table.CareerSkills.TryGetValue(parts[j],out zh) ||
                        (Table.Conditions.Contains(parts[j]) && Table.Labels.TryGetValue(parts[j],out zh)))
                        parts[j]=zh;
                }
                lines[i]=Header+String.Join("、",parts)+tail;
            }
            return String.Join("\n",lines);
        }

        public string PreprocessText(string text)
        {
            if (Language.English)
            {
                // GUI_NAV_SWITCH and the destination come from separate sources.
                const string prefixZh = "切换到 ";
                if (this == Arrows && text != null && text.StartsWith(prefixZh, StringComparison.Ordinal))
                    return "Switch To " + EnglishText.Show(text.Substring(prefixZh.Length));
                return EnglishText.Show(text);
            }
            if(String.IsNullOrEmpty(text)||text.Length>8192)return text;
            if(this==Play.Goal)return Play.Objective(text);
            if(this==Play.Nearby)return Play.ItemList(text);
            if(this==Play.Duty)return Play.Duties(text);
            if(this==Play.Job)return Play.JobTitle(text);
            if(this==Play.AllActions)return text=="ALL" ? "全部" : text;
            if(this==Play.Pages)return Play.Page(text);
            if(this==Play.TopBar){
                if(text=="VIZOR")return "叠加视图";
                if(text=="仁保 仪表板")return "仁宝仪表板";
                return Labels.Instance.PreprocessText(text);
            }
            if(this==Play.Company){
                const string suffix="'s Company";
                if(text.EndsWith(suffix,StringComparison.Ordinal) && text.Length>suffix.Length)
                    return text.Substring(0,text.Length-suffix.Length)+"的公司";
                return text;
            }
            if(this==Play.Article){
                string title;
                return Table.GuideSections.TryGetValue(text,out title)?title:Labels.Instance.PreprocessText(text);
            }
            if(this==Instruments){
                if(text=="INT")return "内";
                if(text=="EXT")return "外";
                if(text=="BATT")return "电量";
                if(text.StartsWith("RNG:",StringComparison.Ordinal))return DistanceTime.Replace(text,"距离：$1预计抵达：$2");
                if(text.StartsWith("BRG:",StringComparison.Ordinal))return BearingSpeed.Replace(text,"方位：$1横速：$2");
                return text;
            }
            if(this==SkillBody)return SkillTips.Display(text,true) ?? Labels.Instance.PreprocessText(text);
            if(this==Skill){
                string label;
                if(Table.CareerSkills.TryGetValue(text,out label))return label;
                return Labels.Instance.PreprocessText(text);
            }
            if(this==SkillChanges)return SkillRow.Replace(text,TranslateSkillRow);
            if(this==Sidebar || this==Career){
                if(this==Sidebar){
                    if(text=="Summary")return "选择概览";
                    if(text.StartsWith("<b>Total Cost: </b>",StringComparison.Ordinal))
                        return TotalCost.Replace(text,"<b>总耗时：</b>$1");
                }
                if(text=="Skills:" || text=="Hobbies:" || text=="Traits:")return Labels.Instance.PreprocessText(text);
                return Summary(text);
            }
            if(this==Arrows)
            {
                string prefix=text.StartsWith("切换到 ",StringComparison.Ordinal)?"切换到 ":"Switch To ";
                if(!text.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return text;
                string destination=text.Substring(prefix.Length),zh;
                if(Table.Panels.TryGetValue(destination,out zh))return "切换到"+zh;
                return Table.Items.Contains(destination) && Table.Labels.TryGetValue(destination,out zh)
                    ? "切换到"+zh : text;
            }
            if(this==Flicker)
            {
                if(text=="Full")return "正常";
                if(text=="Soft")return "柔和";
                if(text=="Off")return "关闭";
            }
            if(this==Controls)
            {
                if(text=="Keyboard")return "键盘";
                if(text=="Mouse")return "鼠标";
                if(text=="Gamepad")return "手柄";
                if(text=="Reset")return "重置";
                if(text=="Lock Glyphs")return "锁定按键图标";
            }
            if(this==Traits)
            {
                if(text=="BALANCE")return "平衡值";
                var m=Points.Match(text);
                if(m.Success)return "剩余点数 "+m.Groups[1].Value;
            }
            return Labels.Instance.PreprocessText(text);
        }
    }
}
