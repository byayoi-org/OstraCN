using System;
using System.Text.RegularExpressions;

namespace OstraCN
{
    internal static class SkillTips
    {
        // The heading can be in a separate TMP label (GUITooltip2) or the
        // first line of GUITooltip. Do not rewrite prose or player names.
        static readonly Regex Label=new Regex(
            @"\A([ \t]*(?:(?:<b>|<color=[^<>\r\n]{1,32}>)[ \t]*){0,2})([^<>\r\n]{1,96}?)((?:[ \t]*(?:</b>|</color>)){0,2}[ \t]*)\z");
        static readonly Regex Cost=new Regex(
            @"(?m)^(<b>耗时：</b>|耗时：)[ \t]*([−-]?)([0-9]{1,3}) ?年(?=[ \t]*\r?$)");
        static readonly Regex Opposite=new Regex(
            @"(?m)^(<b>互斥特质：</b>[ \t]*)([^<>\r\n]{1,96}?)([ \t]*)(?=\r?$)");

        static string Details(string text)
        {
            text=Cost.Replace(text,m=>m.Groups[2].Length==0 ? m.Value :
                m.Groups[1].Value.Replace("耗时","可退还")+" "+m.Groups[3].Value+" 年");
            return Opposite.Replace(text,m=>{
                string translated;
                return Table.CareerSkills.TryGetValue(m.Groups[2].Value,out translated)
                    ? m.Groups[1].Value+translated+m.Groups[3].Value : m.Value;
            });
        }

        static string Caption(string line,out string name)
        {
            name=null;
            var match=Label.Match(line);
            if(!match.Success)return line;
            string raw=match.Groups[2].Value,zh;
            if(!Table.CareerSkills.TryGetValue(raw,out zh)) {
                if(Table.CareerSkills.ContainsValue(raw))name=raw;
                return line;
            }
            name=zh;
            return match.Groups[1].Value+zh+match.Groups[3].Value;
        }

        internal static string Display(string text,bool separateTitle)
        {
            int first=text.IndexOf('\n');
            if(first<=0 || first>192)return null;
            int second=text.IndexOf('\n',first+1);
            if(second<0)return null;
            string line=text.Substring(0,first).TrimEnd('\r'),name;
            string heading=Caption(line,out name);
            bool formatted=separateTitle && line.StartsWith("<b>",StringComparison.Ordinal) && line.EndsWith("</b>",StringComparison.Ordinal);
            if(name==null && !formatted)return null;
            string next=text.Substring(first+1,second-first-1).TrimEnd('\r'),other;
            Caption(next,out other);
            bool cost=Cost.IsMatch(text);
            if(name!=null && other==name)
                return heading+text.Substring(line.Length,first+1-line.Length)+Details(text.Substring(second+1));
            // The title above this body already names the skill. Only suppress
            // the extra line for career entries with a description and cost.
            if(separateTitle && cost && next.Length!=0 && other==null)
                return Details(text.Substring(first+1));
            return heading!=line && cost ? heading+Details(text.Substring(line.Length)) : null;
        }
    }
}
