using System;
using System.Text.RegularExpressions;

namespace OstraCN
{
    // Stock identifiers are case-sensitive. Resolve the entire caption or a
    // field parsed by the game-specific views, never words inside arbitrary text.
    internal static class DisplayIds
    {
        // These seven IDs refer to models and manufacturers. Their approved
        // display names (e.g. NASA, PDA) intentionally have no Han characters.
        static bool NamedStatus(string id,out string zh)
        {
            if(Table.StatusIds.TryGetValue(id,out zh))return true;
            switch(id) {
                case "IsDataPDACracker": case "IsDataRobotCracker": case "IsJumperJack":
                case "IsNASA": case "IsPDA": case "IsPharmaCon": case "IsUbiq":
                    return Table.ConditionDisplayById.TryGetValue(id,out zh);
                default:return false;
            }
        }

        // Ordinary English words have an ID-specific meaning only in a
        // known condition field. They are not general-purpose captions.
        internal static bool StatusField(string id,out string zh)
        {
            if(id=="Dyspnea" || id=="Greeted" || id=="Death")
                return Table.ConditionDisplayById.TryGetValue(id,out zh);
            return NamedStatus(id,out zh);
        }

        internal static bool Caption(string id,out string zh)
        {
            zh=null;
            if(String.IsNullOrEmpty(id) || id.Length>160 || id[0]>127) return false;
            return NamedStatus(id,out zh) || Table.TaskIds.TryGetValue(id,out zh)
                || Table.StoryIds.TryGetValue(id,out zh);
        }

        internal static bool Skill(string id,out string zh)
        {
            return Table.CareerSkills.TryGetValue(id,out zh) || Table.StatusIds.TryGetValue(id,out zh);
        }

        internal static bool Condition(string id,out string zh)
        {
            return Table.StatusIds.TryGetValue(id,out zh) || Table.ConditionDisplayById.TryGetValue(id,out zh);
        }

        internal static bool Goal(string id,out string zh)
        {
            return Table.Objectives.TryGetValue(id,out zh) || Table.TaskIds.TryGetValue(id,out zh)
                || Table.StoryIds.TryGetValue(id,out zh);
        }

        static readonly Regex Counted=new Regex(@"\A([A-Za-z][A-Za-z0-9_]{2,159})([ \t\r\n]*\([x×][0-9., ]{1,18}\))\z");
        internal static string Job(string text)
        {
            string zh;
            if(Table.TaskIds.TryGetValue(text,out zh))return zh;
            if(!text.EndsWith(")",StringComparison.Ordinal))return null;
            var m=Counted.Match(text);
            return m.Success && Table.TaskIds.TryGetValue(m.Groups[1].Value,out zh) ? zh+m.Groups[2].Value : null;
        }
    }
}
