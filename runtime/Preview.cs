using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace OstraCN
{
    // TMP keeps the original string for game logic. Only the rendered copy is translated.
    internal sealed class Labels : ITextPreprocessor
    {
        internal static readonly Labels Instance = new Labels();
        internal static readonly Labels Hiring = new Labels();
        internal static readonly Labels ShipCategory = new Labels();
        static readonly Regex StockLine = new Regex(@"(?m)^Inventory of (?<item>Any[A-Za-z0-9]+) at (?<n>-?[0-9]{1,9}(?:[.,][0-9]{1,9})?%)(?= *\r?$)");
        // Only peel matching outer tags. Never change text inside a tag or a partial sentence.
        static readonly Regex Wrapper = new Regex(
            @"\A(?:<(?<tag>b|i|u|s)>|<(?<tag>color)=#(?:[0-9a-f]{6}|[0-9a-f]{8})>|<(?<tag>size)=[0-9]{1,3}%?>)(?<body>.+)</\k<tag>>\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // A name may itself start with a quantity-like word (e.g. "4x Switch").
        // Prefer a trailing stack count, then validate the whole remaining name.
        static readonly Regex Quantity = new Regex(
            @"\A(?:(?<body>.+?) ?\([xX][0-9]{1,6}\)|(?<body>.+) +[xX×] *[0-9]{1,6}|[0-9]{1,6} *[xX×] +(?<body>.+))\z");
        static readonly Regex Count = new Regex(@"\A[0-9]{1,7}\z");
        static readonly Regex Bounty = new Regex(@"\A(?:(Dead: )([0-9][0-9., ]{0,23})|(Alive: )([0-9][0-9., ]{0,23}))\z");
        static readonly Regex RegId = new Regex(@"\A[A-Za-z0-9][A-Za-z0-9_.-]{0,47}\z");
        static readonly Regex ValueRange = new Regex(@"\A[0-9][0-9., ]{0,22} - [0-9][0-9., ]{0,22}\z");
        static readonly string[] ShipFields = { "Make: ", "Model: ", "Year: ", "Designation: ", "Dimensions: ",
            "Mass: ", "RCS Count: ", "Torch Drive: ", "Location: ", "Docked: ", "Mortgage: ", "Payment per shift: " };
        static readonly string[] ResumeFields = { "Name: ", "\nAge: ", "\nHomeworld: ", "\nLegal Status: ", "\nCurrent Employer: " };
        static readonly string[] RegistryFields = { "Ship Sale: ", "Ship Purchase: " };

        public string PreprocessText(string text)
        {
            if (Language.English) return this == ShipCategory ? text : EnglishText.Show(text);
            if (String.IsNullOrEmpty(text) || text.Length > 8192) return text;
            if (text=="Release Build: 1.1.0.13") return "正式版 1.1.0.13";
            if (text==Table.CrewPlaceholder) return "正在载入船员日志…";
            if (text.Length>=Table.CreditsEn.Length && text.StartsWith("<b>Ostranauts</b>\nA Game by ",StringComparison.Ordinal))
                return StartPanels.Credits(text);
            if (this == ShipCategory) return ShipTerm(text, Table.ShipClass);
            if (this == Hiring && text == "Fire") return Table.Fragments[text];
            if (text.IndexOf("Inventory of Any", StringComparison.Ordinal) >= 0)
                return StockLine.Replace(text, delegate(Match line) {
                    string item;
                    return Table.Goods.TryGetValue(line.Groups["item"].Value, out item)
                        ? item + "库存：" + line.Groups["n"].Value : line.Value;
                });
            if (text.Length > 1024) return text;
            string transit = Transit.Display(text);
            if (transit != null) return transit;
            if (text.Length >= 50)
            {
                string translated = ShipTerm(text,Table.ShipText);
                if (translated != text) return translated;
            }
            if (text.StartsWith("Make: ", StringComparison.Ordinal) || text.StartsWith("Name: ", StringComparison.Ordinal))
            {
                string report = Report(text);
                if (report != null) return report;
            }
            if (text.Length > 256) return ShipTerm(text,Table.Labels);
            string named=GateNames.Label(text);
            if(named!=text)return named;
            return Translate(text, false, 0) ?? UIPhrases.Translate(text);
        }

        static string ShipTerm(string text, Dictionary<string,string> terms)
        {
            string key = text.Trim(), value;
            if (key.Length == 0 || !terms.TryGetValue(key, out value)) return text;
            if (key.Length == text.Length) return value;
            int i = text.IndexOf(key, StringComparison.Ordinal);
            return text.Substring(0,i) + value + text.Substring(i + key.Length);
        }

        // These two forms have a fixed, ordered header. Unknown rows and values
        // (names, models, locations, addresses and prices) are never looked up.
        static string Report(string text)
        {
            if (text.IndexOf('\n') < 0) return null;
            bool ship = text[0] == 'M';
            string[] fields = ship ? ShipFields : ResumeFields;
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            string[] lines = text.Split(new[] { newline }, StringSplitOptions.None);
            int matched = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) continue;
                if (!ship && matched == 4 && lines[i].StartsWith("  ", StringComparison.Ordinal)) continue;
                if (ship && matched == 10 && lines[i] == "N/A")
                {
                    lines[i] = Table.Fragments["N/A"];
                    matched = fields.Length;
                    continue;
                }
                if (matched == fields.Length) return null;
                string field = fields[matched++], prefix = field.TrimStart('\n');
                if (!lines[i].StartsWith(prefix, StringComparison.Ordinal)) return null;
                string value = lines[i].Substring(prefix.Length);
                // PageEvent writes "Mortgage: N/A" and omits the payment row
                // for an owned ship. Accept the short form only at this position.
                bool absent = ship && String.Equals(value, "N/A", StringComparison.OrdinalIgnoreCase);
                if (field == "Mortgage: " && absent)
                {
                    value = Table.Fragments["N/A"];
                    matched = fields.Length;
                }
                if (field == "Designation: ") value = absent ? Table.Fragments["N/A"] : ShipTerm(value,Table.ShipClass);
                if (field == "Make: " && value == "Custom") value = "定制";
                if (((field == "Torch Drive: " || field == "Docked: ") && (value == "Yes" || value == "No")) ||
                    (field == "\nCurrent Employer: " && value == "None")) value = Table.Fragments[value];
                lines[i] = Table.Fragments[field] + value;
            }
            return matched == fields.Length ? String.Join(newline, lines) : null;
        }

        // Friendly names retain their usual case-insensitive matching. IDs
        // must match the exact vanilla spelling and a whole display field.
        internal static bool TryItem(string key, out string zh)
        {
            if (Table.ItemIds.TryGetValue(key,out zh) || Table.FallbackNames.TryGetValue(key,out zh)) return true;
            if (key=="Fire") { zh="火焰"; return true; }
            return Table.Items.Contains(key) && Table.Labels.TryGetValue(key,out zh);
        }

        internal static string ItemCaption(string text)
        {
            return Translate(text, false, 0, true) ?? Instance.PreprocessText(text);
        }

        static string Translate(string text, bool itemOnly, int depth, bool itemCaption=false)
        {
            string result;
            string key = text.Trim();
            if (key.Length == 0) return null;
            bool known = itemOnly || itemCaption
                ? TryItem(key, out result)
                : Table.Labels.TryGetValue(key, out result) || Table.FallbackNames.TryGetValue(key, out result)
                  || DisplayIds.Caption(key,out result);
            if (!known && (result = Composite(key, itemOnly, depth)) == null)
            {
                if (depth >= 4) return null;
                Match match = key[0] == '<' ? Wrapper.Match(key) : Match.Empty;
                if (!match.Success)
                {
                    if (itemOnly || (!Char.IsDigit(key[0]) && !Char.IsDigit(key[key.Length-1]) &&
                        !(key[key.Length-1] == ')' && key.IndexOf("(x", StringComparison.OrdinalIgnoreCase) > 0))) return null;
                    match = Quantity.Match(key);
                    if (!match.Success) return null;
                    itemOnly = true;
                }
                Group body = match.Groups["body"];
                string inner = Translate(body.Value, itemOnly, depth + 1, itemCaption);
                if (inner == null) return null;
                result = key.Substring(0, body.Index) + inner + key.Substring(body.Index + body.Length);
            }
            if (key.Length == text.Length) return result;
            int offset = text.IndexOf(key, StringComparison.Ordinal);
            return text.Substring(0, offset) + result + text.Substring(offset + key.Length);
        }

        // A comma is also valid inside item names. Match the longest complete item
        // first, and leave the entire line alone if any element is unknown.
        internal static string ItemList(string text)
        {
            var parts = new List<string>();
            int start = 0;
            while (start < text.Length && parts.Count < 24)
            {
                int end = text.Length;
                string translated = null;
                while (end > start)
                {
                    string item = text.Substring(start, end - start);
                    if (TryItem(item, out translated)) break;
                    end = text.LastIndexOf(", ", end - 1, StringComparison.Ordinal);
                }
                if (translated == null) return null;
                parts.Add(translated);
                if (end == text.Length) return String.Join("、", parts.ToArray());
                start = end + 2;
            }
            return null;
        }

        static string Composite(string key, bool itemOnly, int depth)
        {
            if (depth >= 4) return null;
            // Stock trade rows append one condition phrase and mark slotted items with '* '.
            bool starred = key.StartsWith("* ", StringComparison.Ordinal);
            char last = key[key.Length - 1];
            if (starred || last == ')' || last == '）')
            {
                int start = starred ? 2 : 0;
                int end = key.Length;
                string suffix = "";
                for (int i = 0; i < Table.TermsEn.Length; i++)
                {
                    string en = Table.TermsEn[i], zh = Table.TermsZh[i];
                    if (key.EndsWith(en, StringComparison.OrdinalIgnoreCase)) end -= en.Length;
                    else if (key.EndsWith(zh, StringComparison.Ordinal)) end -= zh.Length;
                    else continue;
                    suffix = zh.Replace("， ", "，");
                    break;
                }
                if ((starred || suffix.Length > 0) && end > start)
                {
                    string item = key.Substring(start, end - start);
                    string label;
                    if (TryItem(item, out label))
                        return (starred ? "* " : "") + label + suffix;
                }
            }
            if (itemOnly) return null;
            if (key.EndsWith(" tiles selected", StringComparison.Ordinal))
            {
                string digits = key.Substring(0, key.Length - " tiles selected".Length);
                if (Count.IsMatch(digits)) return Table.Fragments[" tiles selected"].Replace("{n}", digits);
            }
            if (key.StartsWith("POINTS LEFT ", StringComparison.Ordinal))
            {
                string digits = key.Substring("POINTS LEFT ".Length);
                if (Count.IsMatch(digits)) return Table.Fragments["POINTS LEFT "] + digits;
            }
            if (key.StartsWith("Dead: ", StringComparison.Ordinal) || key.StartsWith("Alive: ", StringComparison.Ordinal))
            {
                if (Bounty.IsMatch(key)) return key.Replace("Dead: ", Table.Fragments["Dead: "])
                    .Replace("Alive: ", Table.Fragments["Alive: "]);
            }
            if (key.StartsWith("Ship ", StringComparison.Ordinal))
            {
                foreach (string prefix in RegistryFields)
                {
                    if (!key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                    string reg = key.Substring(prefix.Length);
                    if (RegId.IsMatch(reg)) return Table.Fragments[prefix] + reg;
                }
            }
            if (key.StartsWith("Estimated value: $", StringComparison.Ordinal))
            {
                string value = key.Substring("Estimated value: $".Length);
                if (ValueRange.IsMatch(value)) return Table.Fragments["Estimated value: $"] + value;
            }
            if (key.StartsWith("Model: ", StringComparison.Ordinal))
            {
                int maker = key.IndexOf(" Make: ", StringComparison.Ordinal);
                if (maker > 7 && maker + 7 < key.Length)
                    return Table.Fragments["Model: "] + key.Substring(7, maker - 7) + Table.Fragments[" Make: "] + key.Substring(maker + 7);
            }
            if (key.StartsWith("Career History\n", StringComparison.Ordinal))
                return Table.Labels["Career History"] + key.Substring("Career History".Length)
                    .Replace("\nCareer ended.", "\n" + Table.Fragments["\nCareer ended."]);
            // Only transit labels whose source destination is a dynamic registry
            // prefix may be followed by a registry ID. The suffix is opaque.
            int bar = key.IndexOf(" | ", StringComparison.Ordinal);
            if (bar > 0 && bar + 3 < key.Length)
            {
                string station = key.Substring(0, bar), label;
                if (Array.IndexOf(Table.TransitWithId, station) >= 0 &&
                    Table.Labels.TryGetValue(station, out label)) return label + key.Substring(bar);
            }
            foreach (string prefix in Table.Trades)
            {
                if (!key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string items = ItemList(key.Substring(prefix.Length));
                return items == null ? null : Table.Trades[1] + items;
            }
            string[] format = key.StartsWith(Table.BlockedZh[0], StringComparison.Ordinal) ?
                Table.BlockedZh : Table.BlockedEn;
            if (key.StartsWith(format[0], StringComparison.Ordinal) && key.EndsWith(format[2], StringComparison.Ordinal))
            {
                int mid = key.IndexOf(format[1], format[0].Length, StringComparison.Ordinal);
                int pos = mid + format[1].Length;
                string slot;
                if (mid > format[0].Length && pos < key.Length - format[2].Length &&
                    Table.Slots.TryGetValue(key.Substring(format[0].Length, mid - format[0].Length), out slot))
                {
                    string list = ItemList(key.Substring(pos, key.Length - format[2].Length - pos));
                    if (list != null) return Table.BlockedZh[0] + slot + Table.BlockedZh[1] + list + Table.BlockedZh[2];
                }
            }
            return null;
        }
    }

    [BepInPlugin(Id, "OstraCN Preview", Table.Version)]
    [BepInProcess("Ostranauts.exe")]
    public sealed class Preview : BaseUnityPlugin
    {
        const string Id = "local.ostracn.preview";
        static ManualLogSource log;
        static TMP_FontAsset fallback;
        internal static TMP_FontAsset ChineseFont {get{return fallback;}}
        static Font legacy;
        static bool failed, creating, legacyFailed;
        static Type hirePanel;
        static readonly Dictionary<Type,Dictionary<FieldInfo,ITextPreprocessor>> panels =
            new Dictionary<Type,Dictionary<FieldInfo,ITextPreprocessor>>();
        static void RegisterFields(string typeName, ITextPreprocessor processor, string output, params string[] identifiers)
        {
            var type = Type.GetType(typeName + ", Assembly-CSharp", false);
            if (type == null || !typeof(Component).IsAssignableFrom(type)) return;
            Dictionary<FieldInfo,ITextPreprocessor> fields;
            if (!panels.TryGetValue(type,out fields)) fields=new Dictionary<FieldInfo,ITextPreprocessor>();
            foreach (var name in identifiers)
            {
                var field = AccessTools.Field(type, name);
                if (field != null) fields[field]=null;
            }
            var display = AccessTools.Field(type, output);
            if (display != null) fields[display]=processor;
            if (fields.Count>0) panels[type]=fields;
        }

        static ITextPreprocessor SelectProcessor(TMP_Text label)
        {
            // Some views call Transform.Find during Init/Awake, after the TMP
            // child can already have been enabled. Match the same view and path.
            var tr=label.transform;
            string name=tr.name;
            if(name=="txtLoading" && tr.parent && tr.parent.name=="pnlBackground" &&
                label.GetComponentInParent<Ostranauts.LoadingScreen>(true))return Loading.Instance;
            var detail=DetailPanel.Select(label);
            if(detail!=null)return detail;
            var comms=CommsPanel.Select(label);
            if(comms!=null)return comms;
            var start=StartPanels.Select(label);
            if (start!=null) return start;
            var nav=NavigationNote.Select(label);
            if(nav!=null)return nav;
            if (tr.parent && ((name=="txtVersion" && tr.parent.name=="Canvas GUI") ||
                (name=="txtStatus" && tr.parent.name=="pnlComms")))
            {
                if(!label.enableAutoSizing)label.fontSizeMax=label.fontSize;
                label.fontSizeMin=Math.Min(6f,label.fontSizeMax);
                label.enableAutoSizing=true;
            }
            if (name=="txtBody" && tr.parent && tr.parent.GetComponent<GUIPDAGigRow>())
                return Gigs.Instance;
            if (name=="txt")
            {
                var pda=label.GetComponentInParent<GUIPDA>(true);
                if (pda && pda.transform.Find("pnlGigNexus/pnlGig/Viewport/txt")==tr) return Gigs.Instance;
            }
            foreach (var group in panels)
            {
                var panel = label.GetComponentInParent(group.Key,true);
                if (!panel) continue;
                foreach (var pair in group.Value)
                {
                    var value=pair.Key.GetValue(panel);
                    if (ReferenceEquals(value,label)) return pair.Value;
                    var lines=value as TMP_Text[];
                    if (lines!=null && pair.Value==Atlas.Navigation && Array.IndexOf(lines,label)>=0)
                        return new Atlas(lines);
                }
                if (panel is GUIJobs && name=="txtValue" &&
                    panel.transform.Find("pnlSidebar/pnlMain/Viewport/pnlMainContent/txtValue")==tr)
                    return Gigs.Instance;
                if (panel is GUISocialStatus && tr.parent==panel.transform)
                {
                    if (name=="txtName") return null;
                    if (name=="txtAbout" || name=="txtStatus" || name=="txtSkills01" || name=="txtTraits01")
                        return Contacts.Instance;
                }
                if (panel is GUISocialCombat2 &&
                    ((name=="txt" && panel.transform.Find("pnlPreview/txt")==tr) ||
                     label.GetComponentInParent<GUIContextButton>(true))) return Choices.Instance;
                if (panel is GUICondRuleStat && name=="txt" && tr.parent==panel.transform) return Status.Instance;
                if (panel is GUICondRuleStat2 &&
                    ((name=="txtBack" && tr.parent==panel.transform) ||
                     (name=="txtFore" && panel.transform.Find("bmpMask/txtFore")==tr))) return Status.Instance;
                if (panel is GUIPlayerStatusBar && name=="lbl" && tr.parent==panel.transform) return Status.Instance;
                if (panel is GUITooltip2 && (name=="txtTitle" || name=="txtSubtitle") && tr.parent==panel.transform)
                    return Status.Tooltip;
            }
            var uiPhrase=UIPhrases.Select(label);
            if(uiPhrase!=null)return uiPhrase;
            var zone=Zones.Select(label);
            if(zone!=null)return zone;
            return hirePanel != null && label.GetComponentInParent(hirePanel) != null ? Labels.Hiring : Labels.Instance;
        }

        void Update() { Language.Poll(); }
        void OnGUI() { Language.Notice(); }

        void Awake()
        {
            log = Logger;
            Language.Initialize(Config, Logger);
            hirePanel = Type.GetType("GUIHire, Assembly-CSharp", false);
            const string gui = "Ostranauts.ShipGUIs.";
            RegisterFields(gui+"ShipBroker.UsedShipListEntry",Labels.ShipCategory,"txtDesignation","txtPublicName","txtRegNr","txtMake","txtModel");
            RegisterFields(gui+"ShipBroker.DerelictShipEntry",Labels.ShipCategory,"txtName","txtPublicName","txtRegNr");
            foreach (string type in new[]{"GUIXPDR",gui+"NavStation.NavModTransponder"})
                RegisterFields(type,Labels.ShipCategory,"txtDesignation","txtShipName","txtRegID","txtMake","txtModel");
            RegisterFields(gui+"NavStation.NavModTargetData",Atlas.Navigation,"txtArray");
            RegisterFields(gui+"Jobs.GUIBountyDetails",Atlas.Faction,"txtClient","txtTargetName","txtDropOffLocation","txtRegId");
            RegisterFields(gui+"Jobs.GUIBountyRowSingle",null,"txtTargetName","txtLocation");
            RegisterFields(gui+"PDA.GUIPDAFerryHeaderRow",Atlas.Station,"txtName");
            RegisterFields(gui+"Transit.GUITransitButton",Atlas.Station,"txtStopName");
            RegisterFields(gui+"Transit.GUITransitStop",Atlas.Station,"txtElevatorText");
            RegisterFields("GUIFFWD",Atlas.Path,"txtShipPath");
            RegisterFields("GUIOrbitDraw",Atlas.Range,"txtRange");
            RegisterFields("Ostranauts.LoadingScreen",Loading.Instance,"txtLoadingText");
            RegisterFields("GUIJobs",Gigs.Instance,"txtValue");
            RegisterFields("GUISocialStatus",Contacts.Instance,"txtThemAbout","txtThemName");
            foreach (var field in new[]{"txtThemStatus","txtThemTraits01","txtThemSkills01"})
                RegisterFields("GUISocialStatus",Contacts.Instance,field);
            RegisterFields("GUISocialsRow",Contacts.Instance,"txtBody","txtName");
            RegisterFields("GUISocialCombat2",Choices.Instance,"txtPreview");
            RegisterFields("GUITooltip",Choices.Tooltips,"tooltipText");
            RegisterFields("GUITaskRow",TaskStatus.Instance,"txtStatus");
            RegisterFields("Ostranauts.UI.MegaToolTip.DataModules.SubElements.CondElement",Status.Instance,"_txtCondName");
            RegisterFields("GUICondRuleStat",Status.Instance,"txt");
            RegisterFields("GUICondRuleStat2",Status.Instance,"txtBack");
            RegisterFields("GUICondRuleStat2",Status.Instance,"txtFore");
            RegisterFields("GUIPlayerStatusBar",Status.Instance,"txtLabel");
            RegisterFields("GUITooltip2",Status.Tooltip,"m_title");
            RegisterFields("GUITooltip2",Status.Tooltip,"m_subtitle");
            const string selector="Ostranauts.UI.Combat.GUIFightSelector";
            RegisterFields(selector,Arena.Instance,"txtShipDefensive","txtShipName","txtShipDimensions","txtShipMass","txtShipRCS");
            foreach (var field in new[]{"txtShipOffensive","txtShipSensors","txtShipTorch"})
                RegisterFields(selector,Arena.Instance,field);
            RegisterFields("Ostranauts.UI.Combat.GUIFightShipLineItem",Labels.ShipCategory,"_txtDescription","_txtName");
            RegisterFields("Ostranauts.ArenaMode.GUIFightBar",Arena.Instance,"_waveTxt","_timeTxt");
            RegisterFields("Ostranauts.ArenaMode.GUIFightStatsPage",Arena.Instance,"_txtPointsTotal");
            var patcher = new Harmony(Id);
            try
            {
                // The preloader normally starts before the first scene.
                foreach (Type type in new [] { typeof(TextMeshProUGUI), typeof(TextMeshPro) })
                    patcher.Patch(AccessTools.DeclaredMethod(type, "OnEnable"),
                        postfix: new HarmonyMethod(typeof(Preview), "Attach"));
                patcher.Patch(AccessTools.DeclaredMethod(typeof(Text), "OnEnable"),
                    postfix: new HarmonyMethod(typeof(Preview), "LegacyEnabled"));
                patcher.Patch(AccessTools.PropertySetter(typeof(Text), "text"),
                    postfix: new HarmonyMethod(typeof(Preview), "LegacyChanged"));
                Logger.LogInfo("OstraCN ready, UI phrases: " + Table.Labels.Count);
                patcher.Patch(AccessTools.DeclaredMethod(typeof(Ostranauts.Objectives.ObjectivePanel),"ResizeForText"),
                    postfix:new HarmonyMethod(typeof(Play),"FitObjective"));
                patcher.Patch(AccessTools.DeclaredMethod(typeof(Info),"RepositionTitle"),
                    postfix:new HarmonyMethod(typeof(UILayout),"RefitTitle"));
                Legacy.Install(Logger);
                Atlas.Install(Logger);
                Dialogue.Install(Logger);
                StoryTokens.Install(Logger);
                StoryReplies.Install(Logger);
                CombatLog.Install(Logger);
                RestoreTutorial.Install(Logger);
                NavigationNote.Install(Logger);
                CommsPanel.Install(Logger);
                MenuButtons.Install(Logger);
                ManualReader.Install(Logger);
                EncounterCaption.Install(Logger);
                StationSigns.Install(Logger);
                PauseLabel.Install(Logger);
            }
            catch (Exception ex)
            {
                Logger.LogError("Could not enable UI translation: " + ex);
                patcher.UnpatchSelf();
            }
        }

        static void Attach(TMP_Text __instance)
        {
            if (failed || creating || !__instance) return;
            try
            {
                if (!fallback)
                {
                    creating = true;
                    try
                    {
                        string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "msyh.ttc");
                        if (!File.Exists(file)) throw new FileNotFoundException("Microsoft YaHei is required", file);
                        var font = TMP_FontAsset.CreateFontAsset(file, 0, 56, 6, GlyphRenderMode.SDFAA, 2048, 2048);
                        if (!font) throw new InvalidOperationException("Cannot open " + file);
                        font.isMultiAtlasTexturesEnabled = true;
                        if (!font.TryAddCharacters("简体中文设置", false))
                            throw new InvalidOperationException("Chinese glyph check failed");
                        font.name = "OstraCN YaHei";
                        UILayout.ConfigureFont(font);
                        font.hideFlags = HideFlags.HideAndDontSave;
                        fallback = font;
                        log.LogInfo("YaHei TMP glyph check OK");
                    }
                    finally { creating = false; }
                }
                var list = TMP_Settings.fallbackFontAssets;
                if (list == null) TMP_Settings.fallbackFontAssets = list = new List<TMP_FontAsset>();
                if (!list.Contains(fallback)) list.Add(fallback);
                if (__instance.textPreprocessor == null && !__instance.GetComponentInParent<InputField>(true))
                {
                    var input=__instance.GetComponentInParent<TMP_InputField>(true);
                    if(input){
                        if(ReferenceEquals(input.placeholder,__instance) && !ReferenceEquals(input.textComponent,__instance)){
                            __instance.textPreprocessor=UIPhrases.Placeholder;
                            __instance.SetVerticesDirty();
                        }
                        else if(ReferenceEquals(input.textComponent,__instance))Zones.AttachName(input);
                        return;
                    }
                    __instance.textPreprocessor = SelectProcessor(__instance);
                    UILayout.Prepare(__instance);
                    __instance.SetVerticesDirty();
                }
            }
            catch (Exception ex)
            {
                failed = true;
                log.LogError("TMP translation disabled: " + ex);
            }
        }

        // Inspect the rendered copy so an English source can also request Chinese glyphs.
        static void LegacyEnabled(Text __instance) { LegacyChanged(__instance); }
        internal static void LegacyChanged(Text __instance)
        {
            if (legacyFailed || !__instance || !__instance.font || (legacy && __instance.font == legacy)) return;
            try
            {
                string text = Legacy.ForDisplay(__instance.text, __instance);
                if (String.IsNullOrEmpty(text)) return;
                foreach (char c in text)
                {
                    if (c < '\u4e00' || c > '\u9fff' || __instance.font.HasCharacter(c)) continue;
                    if (!legacy)
                    {
                        legacy = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 18);
                        if (!legacy || !legacy.HasCharacter('中')) throw new InvalidOperationException("Missing YaHei");
                        legacy.hideFlags = HideFlags.HideAndDontSave;
                    }
                    __instance.font = legacy;
                    break;
                }
            }
            catch (Exception ex)
            {
                legacyFailed = true;
                log.LogWarning("Legacy font fallback disabled: " + ex.Message);
            }
        }
    }
}
