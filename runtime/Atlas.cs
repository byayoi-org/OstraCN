using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine.UI;

namespace OstraCN
{
    // Only installed on specific output fields. A bare ship name, item or user
    // input must not become a planet or faction because its spelling matches.
    internal sealed class Atlas : ITextPreprocessor
    {
        internal static readonly Atlas Navigation = new Atlas();
        internal static readonly Atlas Station = new Atlas();
        internal static readonly Atlas Faction = new Atlas();
        internal static readonly Atlas Path = new Atlas();
        internal static readonly Atlas Range = new Atlas();
        static readonly Atlas Identity = new Atlas();
        readonly string registry;
        readonly TMP_Text[] lines;
        Atlas() {}
        Atlas(string id) { registry=id; }
        internal Atlas(TMP_Text[] fields) { lines=fields; }

        const string Orange = "<color=orange>";
        const string End = "</color>";
        const string Checking = "Checking flight path...";
        const string Arrived = "Distance to plotted destination: Arrival Time Surpassed";
        const string Destination = "Distance to plotted destination: ";
        const string Zoom = "ZOOM RANGE: ";
        const string Clear = "ALL CLEAR: Closest approach to ";
        const string Danger = " DANGER: ";
        const string Collision = ") will collide with ";
        const string Predicted = " DANGER: Collision predicted with ";
        const string Atmosphere = " DANGER: Atmospheric Entry with ";
        const string Tutorial = "(TUTORIAL DERELICT)";
        static readonly Regex Distance = new Regex(@"\A(?:-|[-+0-9., \u00a0\u202f]{1,32} (?:m|km|GM|au))\z");
        static readonly Regex Duration = new Regex(@"\A(?:<color=orange>\?\?\?</color>|[-+0-9., \u00a0\u202f]{1,32})s\z");

        static string Lookup(Dictionary<string,string> names, string source)
        {
            string zh;
            return names.TryGetValue(source, out zh) ? zh : source;
        }

        public string PreprocessText(string text)
        {
            if (Language.English) return text;
            if (String.IsNullOrEmpty(text) || text.Length > 1024 || this == Identity) return text;
            if (registry != null) return MapName(registry,text);
            if (this == Faction) return Lookup(Table.Factions,text);
            if (this == Station)
            {
                string zh;
                if (Table.Stations.TryGetValue(text,out zh)) return zh;
                int bar=text.IndexOf(" | ",StringComparison.Ordinal);
                if (Table.TransitStops.Contains(text) || (bar>0 &&
                    Array.IndexOf(Table.TransitWithId,text.Substring(0,bar))>=0))
                    return Labels.Instance.PreprocessText(text);
                return text;
            }
            if (this == Range) return Measure(text,Zoom);
            if (this == Path) return Flight(text);
            return Target(text);
        }

        string Target(string text)
        {
            if (text == "Point of Ref:" || text == "F: Unclaimed") return Table.Nav[text];
            if (text.StartsWith("I: ",StringComparison.Ordinal))
                return Table.Nav["I: "] + Lookup(Table.Bodies,text.Substring(3));
            if (text.StartsWith("F: ",StringComparison.Ordinal))
                return Table.Nav["F: "] + Lookup(Table.Factions,text.Substring(3));
            const string claim = "Claimed by: ";
            if (text.StartsWith(claim,StringComparison.Ordinal))
                return Table.Nav[claim] + Lookup(Table.Factions,text.Substring(claim.Length));
            // The orange ship rows contain an ID, public name, designation,
            // manufacturer/model, dimensions or faction. Never guess missing data.
            int offset = Orange.Length + 3;
            if (text.Length > offset + End.Length && text.StartsWith(Orange,StringComparison.Ordinal) &&
                text.EndsWith(End,StringComparison.Ordinal))
            {
                string prefix = text.Substring(0,offset), zh;
                if (!Table.Nav.TryGetValue(prefix,out zh)) return text;
                string value = text.Substring(offset,text.Length-offset-End.Length);
                switch (prefix[Orange.Length])
                {
                    case 'F': value = Lookup(Table.Factions,value); break;
                    case 'C': value = Lookup(Table.ShipClass,value); break;
                    case 'N':
                        if (lines != null && Table.Stations.ContainsKey(value))
                            value = MapName(TargetId(),value);
                        break;
                }
                return zh + value + End;
            }
            return Lookup(Table.Bodies,text);
        }

        string TargetId()
        {
            const string start = Orange+"I: ";
            foreach (TMP_Text field in lines)
            {
                string s = field ? field.text : null;
                if (!String.IsNullOrEmpty(s) && s.StartsWith(start,StringComparison.Ordinal) &&
                    s.EndsWith(End,StringComparison.Ordinal))
                    return s.Substring(start.Length,s.Length-start.Length-End.Length);
            }
            return null;
        }

        static string Measure(string line,string prefix)
        {
            if (!line.StartsWith(prefix,StringComparison.Ordinal)) return line;
            string value = line.Substring(prefix.Length);
            return Distance.IsMatch(value) ? Table.Nav[prefix]+value : line;
        }

        static string Flight(string text)
        {
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            string[] rows = text.Split(new[]{newline},StringSplitOptions.None);
            for (int i=0;i<rows.Length;i++)
            {
                string line=rows[i];
                if (line == Arrived) rows[i]=Table.Labels[Arrived];
                else if (line.StartsWith(Checking,StringComparison.Ordinal))
                {
                    string alert=Alert(line.Substring(Checking.Length));
                    if (alert!=null) rows[i]=Table.Labels[Checking]+alert;
                }
                else rows[i]=Measure(line,Destination);
            }
            return String.Join(newline,rows);
        }

        static string Alert(string line)
        {
            if (line.Length == 0) return "";
            if (line.StartsWith(Clear,StringComparison.Ordinal))
            {
                int at = line.LastIndexOf(" at ",StringComparison.Ordinal);
                if (at <= Clear.Length) return null;
                string distance = line.Substring(at+4);
                if (!Distance.IsMatch(distance)) return null;
                string closest = line.Substring(Clear.Length,at-Clear.Length);
                return Table.Nav[Clear].Replace("{dist}",distance).Replace("{body}",Lookup(Table.Bodies,closest));
            }
            if (!line.StartsWith(Danger,StringComparison.Ordinal)) return null;
            int when = line.LastIndexOf(" in ",StringComparison.Ordinal);
            if (when<0) return null;
            string time = line.Substring(when+4);
            if (!Duration.IsMatch(time)) return null;
            string key, ship="";
            int start;
            if (line.StartsWith(Atmosphere,StringComparison.Ordinal)) { key=Atmosphere; start=key.Length; }
            else if (line.StartsWith(Predicted,StringComparison.Ordinal)) { key=Predicted; start=key.Length; }
            else
            {
                int split=line.LastIndexOf(Collision,StringComparison.Ordinal);
                if (split <= Danger.Length || line.Substring(Danger.Length,split-Danger.Length).IndexOf(" (",StringComparison.Ordinal)<0)
                    return null;
                key=Collision;
                ship=Table.Nav[Danger]+line.Substring(Danger.Length,split-Danger.Length);
                start=split+Collision.Length;
            }
            if (when<=start) return null;
            string body = line.Substring(start,when-start);
            return ship+Table.Nav[key].Replace("{time}",time).Replace("{body}",Lookup(Table.Bodies,body));
        }

        internal static string MapName(string id,string source)
        {
            if (String.IsNullOrEmpty(id) || String.IsNullOrEmpty(source)) return source;
            if (id==Tutorial && source==Tutorial) return Table.Labels[Tutorial];
            bool dim = id.Length > 2 && id[0]=='(' && id[id.Length-1]==')';
            if (dim) id=id.Substring(1,id.Length-2);
            string original, zh;
            if (!Table.StationNames.TryGetValue(id,out original) || !Table.Stations.TryGetValue(original,out zh)) return source;
            if (dim) return source=="("+original+")" ? "("+zh+")" : source;
            return source==original ? zh : source;
        }

        internal static void Install(ManualLogSource log)
        {
            try
            {
                Type type = Type.GetType("Ostranauts.ShipGUIs.Utilities.ShipDraw, Assembly-CSharp",true);
                var setup = AccessTools.DeclaredMethod(type,"SetupLabel");
                new Harmony("local.ostracn.preview.map").Patch(setup,postfix:new HarmonyMethod(typeof(Atlas),"BindMap"));
            }
            catch (Exception ex) { log.LogWarning("Map labels unavailable: "+ex); }
        }

        // ShipDraw constructs two TMP objects at runtime, outside a typed panel.
        // Associate the display copy with the registry after both are assigned.
        static void BindMap(TextMeshProUGUI ___txtLabelID,TextMeshProUGUI ___txtLabelName)
        {
            if (!___txtLabelID || !___txtLabelName) return;
            string id=___txtLabelID.text;
            Bind(___txtLabelID,id==Tutorial ? new Atlas(id) : Identity);
            Bind(___txtLabelName,String.IsNullOrEmpty(id) ? Identity : new Atlas(id));
        }

        static void Bind(TextMeshProUGUI field,Atlas processor)
        {
            var current=field.textPreprocessor;
            if (current!=null && !(current is Labels) && !(current is Atlas)) return;
            if (field.GetComponentInParent<TMP_InputField>() || field.GetComponentInParent<InputField>()) return;
            field.textPreprocessor=processor;
            field.SetLayoutDirty();
            field.SetVerticesDirty();
        }
    }
}
