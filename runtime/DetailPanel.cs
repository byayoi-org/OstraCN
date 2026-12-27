using System;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using TMPro;
using Ostranauts.UI.MegaToolTip;
using Ostranauts.UI.MegaToolTip.DataModules;
using Ostranauts.UI.MegaToolTip.DataModules.SubElements;

namespace OstraCN
{
    // MegaToolTip uses independent TMP fields for the name, description,
    // numeric caption and formatted reading. Do not touch the reading or the CO.
    internal sealed class DetailPanel : ITextPreprocessor
    {
        static readonly FieldInfo NumberName = AccessTools.Field(typeof(NumbElement),"_txtCondName");
        static readonly FieldInfo Body = AccessTools.Field(typeof(ItemModule),"_txtDescription");
        static readonly FieldInfo Title = AccessTools.Field(typeof(ItemModule),"_txtFullName");
        static readonly FieldInfo ShortName = AccessTools.Field(typeof(TooltipPreviewButton),"_txtCOName");
        static readonly FieldInfo Owner = AccessTools.Field(typeof(TooltipPreviewButton),"_co");
        static readonly FieldInfo TipTitle = AccessTools.Field(typeof(GUITooltip2),"m_title");
        static readonly FieldInfo NearbyObjects = AccessTools.Field(typeof(GUIItemList),"m_aCOs");
        readonly TooltipPreviewButton preview;
        readonly GUITooltip2 tip;
        readonly GUIItemList nearby;
        DetailPanel(TooltipPreviewButton button=null,GUITooltip2 tooltip=null,GUIItemList list=null)
        { preview=button; tip=tooltip; nearby=list; }

        static bool Bound(FieldInfo field,object owner,TMP_Text label)
        {
            return field!=null && ReferenceEquals(field.GetValue(owner),label);
        }

        static void Readable(TMP_Text label)
        {
            // Faux bold on the small Chinese fallback obscures the inner strokes.
            if ((label.fontStyle & FontStyles.Bold)!=0) label.fontStyle &= ~FontStyles.Bold;
            if ((int)label.fontWeight>(int)FontWeight.Regular) label.fontWeight=FontWeight.Regular;
        }

        internal static ITextPreprocessor Select(TMP_Text label)
        {
            if (label.name=="txtItemList" && label.transform.parent && label.transform.parent.name=="ItemList") {
                var list=label.GetComponentInParent<GUIItemList>(true);
                if(list && NearbyObjects!=null)return new DetailPanel(null,null,list);
            }
            if (label.name=="txtBody") {
                var tooltip=label.GetComponentInParent<GUITooltip2>(true);
                if (tooltip) return new DetailPanel(null,tooltip);
            }
            var number=label.GetComponentInParent<NumbElement>(true);
            if (number && Bound(NumberName,number,label)) { Readable(label); return DetailText.Number; }
            var item=label.GetComponentInParent<ItemModule>(true);
            if (item) {
                if (Bound(Body,item,label))return item is PersonModule ? DetailText.About : DetailText.Description;
                if (Bound(Title,item,label)) {
                    if (item is PersonModule) return DetailText.Identity;
                    Readable(label);
                    return DetailText.ItemTitle;
                }
            }
            var button=label.GetComponentInParent<TooltipPreviewButton>(true);
            if (button && Bound(ShortName,button,label)) { Readable(label); return new DetailPanel(button); }
            return null;
        }

        static bool IsPlan(CondOwner co)
        {
            return co && co.pspec==null && co.strName!=null &&
                (co.strName=="Placeholder" || co.strName.EndsWith("_Placeholder",StringComparison.Ordinal));
        }

        public string PreprocessText(string text)
        {
            if (Language.English) return tip ? EnglishText.Show(text) : text;
            if (String.IsNullOrEmpty(text) || text.Length>32768)return text;
            if(nearby){
                var items=NearbyObjects.GetValue(nearby) as System.Collections.Generic.List<CondOwner>;
                if(items==null)return Play.ItemList(text);
                // GUIItemList emits one line per non-null owner. Do not translate
                // a crew member whose chosen name happens to be an item name.
                int i=0;
                return Play.ItemList(text,delegate(string key) {
                    while(i<items.Count && !items[i])i++;
                    if(i>=items.Count)return false;
                    var co=items[i++];
                    return co.pspec==null && (key!="Placeholder" || IsPlan(co));
                });
            }
            if (preview) {
                // The public CO getter can reacquire the target. Read the bound
                // reference directly so rendering never changes selection.
                var co=Owner==null ? null : Owner.GetValue(preview) as CondOwner;
                if (!co || co.pspec!=null)return text;
                if(text=="Placeholder")return IsPlan(co) ? DetailText.Plan : text;
                return DetailText.ItemTitle.PreprocessText(text);
            }
            if (tip) {
                var title=TipTitle==null ? null : TipTitle.GetValue(tip) as TMP_Text;
                return (title ? DetailText.Hint(title.text,text) : null) ?? StartPanels.SkillBody.PreprocessText(text);
            }
            return text;
        }
    }

    // Keep translation rules independent of Unity field bindings so they can
    // be checked offline without loading the game assembly.
    internal sealed class DetailText : ITextPreprocessor
    {
        internal static readonly DetailText Number = new DetailText();
        internal static readonly DetailText Description = new DetailText();
        internal static readonly DetailText About = new DetailText();
        internal static readonly DetailText Identity = new DetailText();
        internal static readonly DetailText ItemTitle = new DetailText();
        internal const string Plan="待安装";
        const string Suffix=" Placeholder";
        // GetCOPlaceholder appends the suffix to FriendlyName. Keep the original
        // English name in the game data and resolve its complete state in one go.
        internal static string Planned(string name)
        {
            if(!name.EndsWith(Suffix,StringComparison.Ordinal) || name.Length<=Suffix.Length)return null;
            string item=name.Substring(0,name.Length-Suffix.Length),zh;
            return Table.Items.Contains(item) && Table.Labels.TryGetValue(item,out zh) ? Plan+"："+zh : null;
        }
        static string Caption(string text)
        {
            if (!text.EndsWith(":",StringComparison.Ordinal)) return text;
            string key=text.Substring(0,text.Length-1),zh;
            if (key=="Gas")return "气体：";
            if (key=="Smoke")return "烟雾：";
            if ((key=="Mass" || Table.Conditions.Contains(key)) && Table.Labels.TryGetValue(key,out zh))
                return zh+"：";
            return text;
        }

        // Each faction is a JsonFaction.strNameFriendly. One legal name includes
        // a comma ("Prokofiev Penal Colony, LLC"). Match it before splitting.
        static string Factions(string names)
        {
            if (names=="n/a" || names=="None")return "无";
            string zh;
            if (Table.Factions.TryGetValue(names,out zh))return zh;
            string[] parts=names.Split(new[]{", "},StringSplitOptions.None);
            var result=new System.Collections.Generic.List<string>();
            for(int i=0;i<parts.Length;i++) {
                if (i+1<parts.Length && Table.Factions.TryGetValue(parts[i]+", "+parts[i+1],out zh))i++;
                else if (!Table.Factions.TryGetValue(parts[i],out zh))zh=parts[i];
                result.Add(zh);
            }
            return String.Join("、",result.ToArray());
        }

        const string FactionLabel="Factions: ";
        static string ItemDescription(string text)
        {
            // ItemModule appends a blank line and the faction list. Earlier
            // paragraphs may contain player notes, embedded command syntax or tags.
            int start=text.LastIndexOf('\n')+1;
            if (start>0) {
                int prev=start-2;
                if (prev>=0 && text[prev]=='\r')prev--;
                if (prev<0 || text[prev]!='\n')return text;
            }
            if (text.IndexOf(FactionLabel,start,StringComparison.Ordinal)!=start)return text;
            string names=text.Substring(start+FactionLabel.Length);
            if(names.Length==0 || names.IndexOfAny(new[]{'<','>','\r'})>=0)return text;
            return text.Substring(0,start)+"所属派系："+Factions(names);
        }

        const string Open="<color=#999999>",Close="</color>";
        static readonly Regex Field = new Regex(
            @"\A(Age|Gender|Career|Homeworld|Strata|Factions|My Standings|They See Us As|We See Them As): "+Open+
            @"([^<>\r\n]*)"+Close+@"\z");
        static string Term(string text)
        {
            string zh;
            if (text=="None" || text=="n/a")return "无";
            return Table.ContactTerms.TryGetValue(text,out zh) || Table.ContactStatus.TryGetValue(text,out zh) ? zh : text;
        }

        static string PersonField(string line)
        {
            var m=Field.Match(line);
            if(!m.Success)return line;
            string name=m.Groups[1].Value,value=m.Groups[2].Value;
            switch(name) {
                case "Age": name="年龄"; break;
                case "Gender":
                    name="性别";
                    if(value=="Male")value="男性";
                    else if(value=="Female")value="女性";
                    else if(value=="Non-Binary" || value=="Nonbinary")value="非二元";
                    else if(value=="n/a")value="未知";
                    break;
                case "Career": name="职业"; value=Term(value); break;
                case "Homeworld": name="出身地"; value=Term(value); break;
                case "Factions": name="所属派系"; value=Factions(value); break;
                case "My Standings": name="我方声望"; value=value.Replace("; Fear: ","，恐惧值："); break;
                default:
                    name=name=="Strata"?"法律身份":name=="They See Us As"?"对方眼中的我":"我眼中的对方";
                    value=String.Join("、",Array.ConvertAll(value.Split(new[]{", "},StringSplitOptions.None),Term));
                    break;
            }
            return name+"："+Open+value+Close;
        }

        static string PersonDescription(string text)
        {
            string[] lines=text.Split('\n');
            for(int i=0;i<lines.Length;i++) {
                string s=lines[i],tail=s.EndsWith("\r",StringComparison.Ordinal)?"\r":"";
                if(tail.Length>0)s=s.Substring(0,s.Length-1);
                int gender=s.IndexOf("  Gender: ",StringComparison.Ordinal);
                if(gender>0 && s.StartsWith("Age: ",StringComparison.Ordinal))
                    s=PersonField(s.Substring(0,gender))+"  "+PersonField(s.Substring(gender+2));
                else s=PersonField(s);
                lines[i]=s+tail;
            }
            return String.Join("\n",lines);
        }

        // NumbElement.OnPointerEnter passes its own label and description to
        // GUITooltip2. The stock CH4 row reuses the NH3 sentence.
        internal static string Hint(string title,string text)
        {
            if(String.IsNullOrEmpty(title) || String.IsNullOrEmpty(text))return null;
            string gas=null;
            switch(title) {
                case "O2": if(text=="Amount of Oxygen gas in mass (Kg) and pressure (KPa)")gas="氧气";break;
                case "N2": if(text=="Amount of Nitrogen gas in mass (Kg) and pressure (KPa)")gas="氮气";break;
                case "NH3": if(text=="Amount of Ammonia gas in mass (Kg) and pressure (KPa)")gas="氨气";break;
                case "CH4": if(text=="Amount of Ammonia gas in mass (Kg) and pressure (KPa)")gas="甲烷";break;
                case "CO2": if(text=="Amount of Carbon Dioxide gas in mass (Kg) and pressure (KPa)")gas="二氧化碳";break;
                case "CO": if(text=="Amount of carbon monoxide in mass (Kg) and pressure (KPa)")gas="一氧化碳";break;
                case "H2SO4": if(text=="Amount of sulfiric acid in mass (Kg) and pressure (KPa)")gas="硫酸蒸气";break;
                case "Smoke": case "烟雾": if(text=="Amount of other smoke compounds in mass (Kg) and pressure (KPa)")gas="其他烟雾成分";break;
                case "Gas": case "气体": if(text=="Overall pressure in the container")return "容器内的气体总压。"; break;
                case "Temperature (Gas)": if(text.EndsWith("'s ambient gas temperature (K).",StringComparison.Ordinal))
                        return "周围气体的温度。可按设置显示为摄氏度（C）或开尔文（K）。";break;
                case "Deuterium (Liquid)": if(text.EndsWith("'s liquid D2O in kg.",StringComparison.Ordinal))
                        return "液态重水（D2O）的质量，单位为千克。";break;
                case "Helium (Liquid)": if(text.EndsWith("'s liquid helium in kg.",StringComparison.Ordinal))
                        return "液氦的质量，单位为千克。";break;
                case "He-3 (Liquid)": if(text.EndsWith("'s liquid He-3 in kg.",StringComparison.Ordinal))
                        return "液态氦-3 的质量，单位为千克。";break;
                case "Mass": if(text=="[us-pos] mass in kg.")return "物体的质量，单位为千克。";break;
            }
            return gas==null ? null : gas+"的质量（kg）和分压（kPa）。";
        }

        public string PreprocessText(string text)
        {
            if (Language.English) return this == Identity || this == ItemTitle ? text : EnglishText.Show(text);
            if (String.IsNullOrEmpty(text) || text.Length>32768 || this==Identity)return text;
            if (this==ItemTitle) {
                string gate=GateNames.Label(text);
                return gate!=text ? gate : Planned(text) ?? Labels.Instance.PreprocessText(text);
            }
            if (this==Number)return Caption(text);
            if (this==Description)return ItemDescription(text);
            if (this==About)return PersonDescription(text);
            return text;
        }
    }
}
