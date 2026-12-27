using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace OstraCN
{
    // Objective keys are used by the tutorial and by the info panel. Leave
    // their internal values intact, including the current input binding.
    internal static class Play
    {
        internal static readonly StartPanels Goal=new StartPanels();
        internal static readonly StartPanels Nearby=new StartPanels();
        internal static readonly StartPanels Article=new StartPanels();
        internal static readonly StartPanels Duty=new StartPanels();
        internal static readonly StartPanels TopBar=new StartPanels();
        internal static readonly StartPanels Company=new StartPanels();
        internal static readonly StartPanels Job=new StartPanels();
        internal static readonly StartPanels AllActions=new StartPanels();
        internal static readonly StartPanels Pages=new StartPanels();
        static readonly Regex PageNumber=new Regex(@"\A([0-9]{1,4}) of ([0-9]{1,4})\z");
        static readonly Regex JobName=new Regex(@"\A(install|uninstall|repair|scrap|reset|dismantle)([ \t\r\n]*(?:\([x×][0-9., ]{1,18}\))?)\z");

        internal static StartPanels Select(Component owner,string name,string parent)
        {
            if(name=="txtItemList" && parent=="ItemList")return Nearby;
            if(name=="txtKey" && parent=="AllButton" && owner is TMP_Text &&
                owner.transform.parent.parent && owner.transform.parent.parent.name=="Container")
            {
                var key=(TMP_Text)owner;
                if(!key.enableAutoSizing)key.fontSizeMax=key.fontSize;
                key.fontSizeMin=Math.Min(6f,key.fontSizeMax);
                key.enableAutoSizing=true;
                key.fontStyle &= ~FontStyles.Bold;
                return AllActions;
            }
            if(name=="txtColumn(Clone)" && parent=="pnlItems" && owner.GetComponentInParent<GUIDuties>(true))return Duty;
            if((name=="txtAppName" && parent=="prefabPDAAppHotbarIcon 1(Clone)") ||
                (name=="txtSubtitle" && parent=="pnlTopBar"))return TopBar;
            if(name=="txtTitleValue" && (parent=="GUIDuties(Clone)" || parent=="GUIRoster(Clone)"))return Company;
            bool objective=(name=="txtTitle" || name=="txtDescription") &&
                (parent=="NewObjectiveFlyIn(Clone)" || parent=="PDAObjectiveListElement(Clone)" ||
                 owner.GetComponentInParent<Ostranauts.Objectives.ObjectivePanel>(true));
            bool article=name=="LookupLabel (1)" && parent=="ArticleSeries";
            if(name=="LookupLabel" && parent=="ArticleSeries")return Pages;
            bool gig=(name=="txt(Clone)" || name=="txt(Clone)(Clone)") && parent=="pnlListContent" &&
                owner.GetComponentInParent<GUIPDA>(true);
            if(objective || article || gig || parent=="progressBar" && owner is TextMeshPro)
            {
                var label=owner as TMP_Text;
                if(label)
                {
                    if(!label.enableAutoSizing)label.fontSizeMax=label.fontSize;
                    label.fontSizeMin=Math.Min(6f,label.fontSizeMax*.4f);
                    label.enableAutoSizing=true;
                    if(objective && name=="txtDescription" && parent=="NewObjectiveFlyIn(Clone)")
                        Brighten(label,.76f);
                    if(parent=="progressBar") {
                        // The original 3D pixel font requests synthetic bold on
                        // fallback glyphs as well. Use the regular CJK face here.
                        label.fontStyle &= ~FontStyles.Bold;
                        label.fontWeight=FontWeight.Regular;
                        if(Preview.ChineseFont)label.font=Preview.ChineseFont;
                        Brighten(label,.93f);
                    }
                }
                if(objective)return Goal;
                if(article)return Article;
                if(parent=="progressBar")return Job;
            }
            return null;
        }

        static void Brighten(TMP_Text label,float level)
        {
            Color c=label.color;
            if(c.r>0f && c.r<level && Math.Abs(c.r-c.g)<.01f && Math.Abs(c.r-c.b)<.01f)
                label.color=new Color(level,level,level,c.a);
        }

        // ResizeForText sizes the card using preferredHeight, but the text
        // itself remains in a 40-unit box. Extend only its bottom text margin.
        // This keeps the layout's original icon, link and help button anchors.
        internal static void FitObjective(Ostranauts.Objectives.ObjectivePanel __instance,
            TextMeshProUGUI ____txtDescription)
        {
            var body=____txtDescription;
            if(!body || body.textPreprocessor!=Goal || __instance.name!="NewObjectiveFlyIn(Clone)")return;
            var r=body.rectTransform;
            var panel=r.parent as RectTransform;
            if(!panel || panel!=__instance.transform || body.alignment!=TextAlignmentOptions.TopLeft)return;
            float space=r.localPosition.y+r.rect.yMax-panel.rect.yMin-6f;
            var margin=body.margin;
            margin.w=Math.Min(0f,r.rect.height-space);
            if(body.margin!=margin)body.margin=margin;
        }

        internal static string JobTitle(string text)
        {
            Match m=JobName.Match(text);
            if(!m.Success)return Labels.Instance.PreprocessText(text);
            string label;
            switch(m.Groups[1].Value) {
                case "install":label="安装";break;
                case "uninstall":label="拆卸";break;
                case "dismantle":label="拆解";break;
                case "scrap":label="拆成废料";break;
                case "repair":label="维修";break;
                default:label="重置";break;
            }
            return label+m.Groups[2].Value;
        }
        internal static string Page(string text)
        {
            return PageNumber.Replace(text,"$1 / $2");
        }
        internal static string Duties(string text)
        {
            switch(text){
                case "Haul":return "搬运";
                case "Demolish":return "拆除";
                case "Restore":return "翻新";
                case "Construct":return "建造";
                case "Repair":return "维修";
                case "Patch":return "修补";
                case "Operate":return "操作";
                case "Firefight":return "灭火";
                default:return Labels.Instance.PreprocessText(text);
            }
        }

        internal static string Objective(string text)
        {
            string value;
            if(Table.Objectives.TryGetValue(text,out value))return value;
            foreach(string[] parts in Table.ObjectiveKeys)
            {
                if(parts.Length==6){
                    if(!text.StartsWith(parts[0],StringComparison.Ordinal) || !text.EndsWith(parts[2],StringComparison.Ordinal))continue;
                    int separator=text.IndexOf(parts[1],parts[0].Length,StringComparison.Ordinal);
                    int after=separator+parts[1].Length;
                    int last=text.Length-parts[2].Length;
                    if(separator<=parts[0].Length || last<=after || separator-parts[0].Length>512 || last-after>512 ||
                        text.Contains("\n") || text.Contains("\r"))continue;
                    return parts[3]+text.Substring(parts[0].Length,separator-parts[0].Length)+parts[4]+text.Substring(after,last-after)+parts[5];
                }
                int n=text.Length-parts[0].Length-parts[1].Length;
                if(n<1 || n>512 || !text.StartsWith(parts[0],StringComparison.Ordinal) ||
                    !text.EndsWith(parts[1],StringComparison.Ordinal)) continue;
                string key=text.Substring(parts[0].Length,n);
                if(key.IndexOf('\n')>=0 || key.IndexOf('\r')>=0)continue;
                return parts[2]+key+parts[3];
            }
            return Labels.Instance.PreprocessText(text);
        }
        internal static string ItemList(string text,Func<string,bool> isItem=null)
        {
            var rows=text.Split('\n');
            bool changed=false;
            for(int i=0;i<rows.Length;i++)
            {
                string row=rows[i], key=row.Trim(), zh;
                if(key.Length==0)continue;
                int pos=row.IndexOf(key,StringComparison.Ordinal);
                const string open="<color=#",close="]</color>",damage="<sprite=\"FontSprites\" index=16>";
                if(key.StartsWith(open,StringComparison.Ordinal) && key.Length>16+close.Length &&
                    key.Substring(14,2)==">[" && key.EndsWith(close,StringComparison.Ordinal)){
                    pos+=16;
                    key=key.Substring(16,key.Length-16-close.Length);
                }
                if(key.EndsWith(damage,StringComparison.Ordinal))key=key.Substring(0,key.Length-damage.Length);
                if(isItem!=null && !isItem(key))continue;
                string gate=GateNames.Label(key);
                if(gate!=key)zh=gate;
                else if(isItem!=null && key=="Placeholder")zh=DetailText.Plan;
                else if(!Table.Items.Contains(key) || !Table.Labels.TryGetValue(key,out zh)){
                    zh=DetailText.Planned(key);
                    if(zh==null)continue;
                }
                rows[i]=row.Substring(0,pos)+zh+row.Substring(pos+key.Length);
                changed=true;
            }
            return changed?String.Join("\n",rows):text;
        }
    }
}
