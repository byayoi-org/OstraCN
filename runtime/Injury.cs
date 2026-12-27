using System;
using System.Collections.Generic;

namespace OstraCN
{
    // GUITooltip.TooltipTextFormatWound writes one body site, a blank line
    // and an ordered subset of these conditions. Other tooltip formats share
    // the same TMP label, so reject the whole string on an unexpected row.
    internal static class Injury
    {
        const string Vital=" Vital Wound";
        static readonly HashSet<string> Sites=new HashSet<string>(StringComparer.Ordinal) {
            "Left Arm","Right Arm","Lower Left Arm","Lower Right Arm","Upper Left Arm","Upper Right Arm",
            "Lower Abdomen","Upper Abdomen","Lower Chest","Upper Chest","Head","Left Leg","Right Leg",
            "Lower Left Leg","Lower Right Leg","Upper Left Leg","Upper Right Leg",
            "Robot Movement Unit","Robot Torso","Robot Head"
        };
        static readonly HashSet<string> VitalSites=new HashSet<string>(StringComparer.Ordinal) {
            "Lower Chest","Upper Chest","Head","Robot Torso","Robot Head"
        };
        enum Stage { None, Blunt, Cut, Bleeding, Infection, Pain, Splint, Gravity }
        static readonly Dictionary<string,KeyValuePair<Stage,string>> Rows=
            new Dictionary<string,KeyValuePair<Stage,string>>(StringComparer.Ordinal);

        static Injury()
        {
            Add(Stage.Blunt,"Broken","骨折");
            AddLabel(Stage.Blunt,"Bruise: Minor");
            AddLabel(Stage.Blunt,"Bruise: Severe");
            foreach (string degree in new[]{"Minor","Moderate","Severe"})
            {
                AddLabel(Stage.Cut,"Cut: "+degree);
                AddLabel(Stage.Infection,"Infection: "+degree);
                AddLabel(Stage.Pain,"Pain: "+degree);
                string bleed="Bleeding: "+degree;
                AddLabel(Stage.Bleeding,bleed);
                string stopped=Table.Labels[bleed]+"（已止血）";
                Add(Stage.Bleeding,bleed+" Staunched",stopped);
                Add(Stage.Bleeding,bleed+" 已止血",stopped);
            }
            // Native strings may already be Chinese even if the condition labels are English.
            Add(Stage.Pain,"Pain: Negligible","疼痛：几乎没有");
            Add(Stage.Splint,"Fractured bone. (Slower to heal without a splint.)","骨折。没有夹板固定，愈合较慢。");
            Add(Stage.Splint,"Fractured bone. (Splint is aiding healing.)","骨折。夹板固定有助于愈合。");
            Add(Stage.Gravity,"Reduced healing due to microgravity.","微重力使伤口愈合变慢。");
        }

        static void AddLabel(Stage stage,string en) { Add(stage,en,Table.Labels[en]); }
        static void Add(Stage stage,string en,string zh)
        {
            var row=new KeyValuePair<Stage,string>(stage,zh);
            Rows.Add(en,row);
            Rows[zh]=row;
        }

        internal static string Display(string text)
        {
            if (String.IsNullOrEmpty(text) || text.Length>512 || text[0]=='<') return null;
            int boundary=text.IndexOf('\n');
            if (boundary<0 && !text.EndsWith(Vital,StringComparison.Ordinal)) return null;
            if (boundary>40) return null;
            string newline=boundary>0 && text[boundary-1]=='\r' ? "\r\n" : "\n";
            string[] lines=text.Split(new[]{newline},StringSplitOptions.None);
            if (lines.Length!=1 && (lines.Length<3 || lines[1]!="")) return null;
            string site=lines[0];
            bool vital=site.EndsWith(Vital,StringComparison.Ordinal);
            if (vital) site=site.Substring(0,site.Length-Vital.Length);
            if (!Sites.Contains(site) || (vital && !VitalSites.Contains(site))) return null;
            bool robot=site.StartsWith("Robot ",StringComparison.Ordinal);
            bool limb=site=="Left Arm" || site=="Right Arm" || site=="Left Leg" || site=="Right Leg";
            lines[0]=Table.Labels[site]+(vital ? "（要害）" : "");
            Stage previous=Stage.None;
            for (int i=2;i<lines.Length;i++)
            {
                if (i==lines.Length-1 && lines[i]=="") break;
                KeyValuePair<Stage,string> row;
                if (!Rows.TryGetValue(lines[i],out row) || row.Key<=previous) return null;
                if (!limb && (row.Value=="骨折" || row.Key==Stage.Splint)) return null;
                if (limb && (row.Key==Stage.Cut || row.Key==Stage.Bleeding || row.Key==Stage.Infection)) return null;
                if (robot && row.Key!=Stage.Blunt && row.Key!=Stage.Cut) return null;
                lines[i]=robot ? row.Value.Replace("瘀伤：","撞损：").Replace("割伤：","切割损伤：") : row.Value;
                previous=row.Key;
            }
            return String.Join(newline,lines);
        }
    }
}
