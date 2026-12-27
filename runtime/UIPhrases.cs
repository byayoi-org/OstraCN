using System;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using TMPro;
using Ostranauts.UI.PDA;
using Ostranauts.ShipGUIs.Jobs;
using Ostranauts.ShipGUIs.ShipBroker;

namespace OstraCN
{
    // Short commands are only meaningful on the corresponding control.
    // LOAD, for example, means reload ammunition on the PDA and load a save elsewhere.
    internal sealed class UIPhrases : ITextPreprocessor
    {
        enum Panel { Caption, Job, Gas, Sale, Threat, Effects, Hint }
        internal static readonly ITextPreprocessor Placeholder=new UIPhrases(Panel.Hint);
        readonly Panel panel;
        readonly string source,caption;
        UIPhrases(Panel panel){this.panel=panel;}
        UIPhrases(string source,string caption){this.source=source;this.caption=caption;}
        static readonly UIPhrases Job=new UIPhrases(Panel.Job), Gas=new UIPhrases(Panel.Gas),
            Sale=new UIPhrases(Panel.Sale), Threat=new UIPhrases(Panel.Threat), Effects=new UIPhrases(Panel.Effects);
        // Dictionary-only checks and the legacy renderer never resolve game bindings.
        static class Fields
        {
            internal static readonly FieldInfo JobTitle=AccessTools.Field(typeof(GUIJobItem),"_title"),
                Pressure=AccessTools.Field(typeof(GUIItemList),"txt_pressureList"),
                CrewEffects=AccessTools.Field(typeof(GUIFFWDRow),"txtCrew");
        }

        static bool Bound(TMP_Text label,FieldInfo field)
        {
            if(field==null)return false;
            var owner=label.GetComponentInParent(field.DeclaringType,true);
            return owner && ReferenceEquals(field.GetValue(owner),label);
        }

        internal static ITextPreprocessor Select(TMP_Text label)
        {
            if(!label)return null;
            var tr=label.transform;
            if(!tr.parent)return null;
            if(Bound(label,Fields.JobTitle))return Job;
            string name=tr.name,parent=tr.parent.name;
            if(name=="lblKnob" && parent=="Container" && label.rectTransform.rect.width<28)
                return new UIPhrases("SHIP LABELS","标签");
            if(name=="TextMeshPro Text"){
                switch(parent){
                    case "SaveOnClose":return new UIPhrases("Save on quit","退出时保存");
                    case "SaveFileInput":return new UIPhrases("Save As:","另存为：");
                    case "ModularSearchlayout":return new UIPhrases("Load layout:","载入布局：");
                    case "RebuildToggle":return new UIPhrases("Rebuild layout","重建布局");
                    case "Toggle":return new UIPhrases("Load last layout?","载入上次布局？");
                    case "SearchResult":return new UIPhrases("Search Result","搜索结果");
                    case "NodeViewParent":return new UIPhrases("What properties should be visible?","要显示哪些属性？");
                    case "NewNodeRoot":return new UIPhrases("NEW NODE CREATION KIT","新建节点");
                    case "Title":return new UIPhrases("*CHANGES PENDING*","*有未保存的更改*");
                }
            }
            if(parent=="Canvas"){
                if(name=="filterlabel")return new UIPhrases("type filter:","筛选类型：");
                if(name=="filterlabel (1)")return new UIPhrases("node search:","搜索节点：");
            }
            if(name=="txtPressureList" && Bound(label,Fields.Pressure))return Gas;
            if(name=="txtCrew" && Bound(label,Fields.CrewEffects))return Effects;
            if(name=="txtCrew" && (parent=="pnlFFWDCrewHeader" || parent=="pnlFFWDCrewReportHeader"))
                return new UIPhrases("Crew Name","船员姓名");
            if(name=="txtLocation" && (label.GetComponentInParent<SellShipEntry>(true) ||
                label.GetComponentInParent<SellXPDREntry>(true)))return Sale;
            if((name=="txtThreat" && label.GetComponentInParent<GUIBountyRowSingle>(true)) ||
                (name=="txtDangerLevel" && label.GetComponentInParent<GUIBountyDetails>(true)))return Threat;
            if(parent=="btnPlay" && label.GetComponentInParent<GUIPDA>(true))return new UIPhrases("Play","开始");
            if(parent=="btnReload" && label.GetComponentInParent<Ostranauts.UI.Mods.GUIMods>(true))
                return new UIPhrases("Reload","重新加载");
            if(name=="lbDrag" && label.GetComponentInParent<Ostranauts.ShipGUIs.NavStation.NavModFlightDynamics>(true))
                return new UIPhrases("Drag","阻力");
            if(name=="txtShift" && label.GetComponentInParent<Ostranauts.UI.CrewBar.GUICrewCard>(true))
                return new UIPhrases("Free","自由活动");
            if(name=="lblGroup" && label.GetComponentInParent<Ostranauts.ShipGUIs.GUIZones>(true))
                return new UIPhrases("Group","分组");
            if(name=="txtLoading" && (parent=="Left" || parent=="Right") &&
                label.GetComponentInParent<Ostranauts.ShipGUIs.GUIRotor>(true))
                return parent=="Left"?new UIPhrases("ALL","全部"):new UIPhrases("SINGLE","单台");
            if(name=="lblLabelsMixed" && parent=="Container" && tr.parent.parent &&
                tr.parent.parent.name=="SubPanelEngineMode")return new UIPhrases("MIXED","混合");
            if(parent=="knobGate" && label.GetComponentInParent<GUIBreaker>(true)) {
                switch(name){
                    case "lblLabelsAND":return new UIPhrases("AND","与");
                    case "lblLabelsOR":return new UIPhrases("OR","或");
                    case "lblLabelsNAND":return new UIPhrases("NAND","与非");
                    case "lblLabelsNOR":return new UIPhrases("NOR","或非");
                }
            }
            if(name=="txt" && (parent=="btnRare" || parent=="btnCommon" || parent=="btnNormal") &&
                label.GetComponentInParent<Ostranauts.UI.ShipEdit.GUIShipEdit>(true)){
                if(parent=="btnRare")return new UIPhrases("Rare","罕见");
                return parent=="btnCommon"?new UIPhrases("Common","常见"):new UIPhrases("Normal","普通");
            }
            return null;
        }

        static string JobCaption(string text)
        {
            switch(text){
                case "CANC":return "取消";
                case "UNIN":return "拆卸";
                case "SCRA":return "报废";
                case "REPR":return "维修";
                case "DISM":return "拆解";
                case "HAUL":return "搬运";
                case "MINE":return "采矿";
                case "LOAD":return "装填";
                case "HULL":return "船体";
                case "HVAC":return "暖通";
                case "POWR":return "供电";
                case "SENS":return "传感器";
                case "CTRL":return "控制";
                case "FURN":return "家具";
                case "APPS":return "电器";
                case "MISC":return "其他";
            }
            // GUIJobItem.SetData inserts a hyphen before character 15 of
            // each long word. Undo this only for an exact known item.
            if(text.Length>16 && text.Length<256 && text.IndexOf('-')>=14 && !Table.Items.Contains(text)){
                var words=text.Split(' ');
                for(int i=0;i<words.Length;i++)
                    if(words[i].Length>16 && words[i][14]=='-')words[i]=words[i].Remove(14,1);
                string item=String.Join(" ",words),value;
                if(Table.Items.Contains(item) && Table.Labels.TryGetValue(item,out value))return value;
            }
            return null;
        }

        public string PreprocessText(string text)
        {
            if (Language.English) return EnglishText.Show(text);
            if(String.IsNullOrEmpty(text))return text;
            switch(panel){
                case Panel.Caption:
                    string key=text.Trim();
                    if(String.Equals(key,source,StringComparison.OrdinalIgnoreCase))
                        return text.Replace(key,caption);
                    break;
                case Panel.Hint:
                    // Only the placeholder Graphic receives this processor. Never
                    // consult the general dictionary for other input strings.
                    switch(text){
                        case "Enter Text...":case "Enter text...":return "请输入文本…";
                        case "Enter text... ":return "请输入文本… ";
                        case "Enter number...":return "请输入数字…";
                        case "Enter zone name...":return "请输入区域名称…";
                        case "Enter your name...":return "请输入姓名…";
                        case "Enter term...":return "请输入关键词…";
                        case "Enter Ship Name":return "请输入船名";
                        case "Enter save name...":return "请输入存档名称…";
                        case "Search...":return "搜索…";
                        case "Name:":return "名称：";
                        case "Conditions":return "状态";
                        case "e.g.: !OKLG,VNCA,...  '!' excludes, empty = everywhere":
                            return "例：!OKLG,VNCA,…  “!”表示排除，留空表示全部区域";
                        default:return text;
                    }
                case Panel.Job:return JobCaption(text) ?? Labels.Instance.PreprocessText(text);
                case Panel.Gas:
                    return text.Replace(">Smoke</color>",">烟雾</color>").Replace(">TEMP</color>",">温度</color>")
                        .Replace("> NONE</color>","> 无</color>");
                case Panel.Sale:
                    const string dock="docked with ";
                    if(text.StartsWith(dock,StringComparison.Ordinal) && text.Length>dock.Length)
                        return "已与 "+text.Substring(dock.Length)+" 对接";
                    break;
                case Panel.Threat:if(text=="Unknown")return "未知";break;
                case Panel.Effects:
                    const string effects="\n<i>Active Effects</i>";
                    return text.EndsWith(effects,StringComparison.Ordinal)
                        ? text.Substring(0,text.Length-effects.Length)+"\n<i>当前效果</i>" : text;
            }
            return Labels.Instance.PreprocessText(text);
        }

        // The dynamic prices are formatted by the player's culture. Preserve
        // their exact punctuation (including narrow no-break digit separators).
        const string Number=@"[0-9][0-9.,'\u00a0\u202f ]{0,24}";
        static readonly Regex Transfer=new Regex(@"\A("+Number+@") units for \$("+Number+@") total Mass: ("+Number+@")kg\z");
        static readonly Regex Prepay=new Regex(@"\A\$("+Number+@") Total amount: (\$?"+Number+@")\z");
        static readonly Regex TradeTier=new Regex(@"\ARequired Reputation: ([+-]?"+Number+@")\z");
        static readonly Regex Discount=new Regex(@"\A([0-9]{1,3})% Visa Discount: Active\z");
        static readonly Regex Bounty=new Regex(@"\ADead: ("+Number+@") Alive: ("+Number+@")\z");
        static readonly Regex Points=new Regex(@"\A("+Number+@") (?:POINTS TO|points to)\z");
        static readonly Regex Range=new Regex(@"\A([0-9]{1,12}) km away from here\z");
        static readonly Regex Room=new Regex(@"\ARoom size: ([0-9]{1,8})\z");
        static readonly Regex Parts=new Regex(@"\AParts Count: ([0-9]{1,8})\z");
        static readonly Regex Version=new Regex(@"\ACAUTION: Saves older than v([0-9]+(?:\.[0-9]+){1,4}) may experience problems\.\z");
        static readonly Regex Storage=new Regex(@"\A("+Number+@" (?:MB|GB)) (?:free|available)(?: \| <color=red>LOW (CLOUD|DISK) SPACE!</color>)?\z");
        static readonly Regex Repair=new Regex(@"\ARepaired ("+Number+@") damage on ([0-9]{1,9}) parts\.\z");
        static readonly Regex Bulk=new Regex(@"\ABulk trade: ([0-9]{1,12}) x ([^<>\r\n]+)\z");
        const string NoShips="No legally owned ships could be found for Captain";
        const string NewXPDR="New Ship Transponder: ";

        static string Phrase(string key)
        {
            switch(key){
                case "NO SIGNAL":return "无信号";
                case "Show less":return "收起详情";
                case "<b>VSL</b>":return "<b>飞船</b>";
                case @"/\/\/\ BEFORE":return @"/\/\/\ 战前";
                case @"AFTER \/\/\/":return @"战后 \/\/\/";
                case "Dplt PDCs":return "耗尽近防炮弹药";
                case "Dplt Coilguns":return "耗尽线圈炮弹药";
                case "Dplt Missiles":return "耗尽导弹";
                case "<color=red>LOCKED</color>":return "<color=red>已锁定</color>";
                case "Deliver to:":return "交付至：";
                case NoShips:return "未找到船长名下合法登记的飞船";
            }
            if(key.Length<10)return key;
            if(key[0]>='0' && key[0]<='9'){
                if(key.EndsWith("kg",StringComparison.Ordinal))return Transfer.Replace(key,"$1 件，$$$2，总质量 $3 kg");
                if(key.EndsWith("Discount: Active",StringComparison.Ordinal))return Discount.Replace(key,"$1% 签证折扣：生效中");
                if(key.EndsWith("away from here",StringComparison.Ordinal))return Range.Replace(key,"距此 $1 km");
                if(key.EndsWith(" TO",StringComparison.Ordinal)||key.EndsWith(" to",StringComparison.Ordinal))
                    return Points.Replace(key,"还差 $1 分");
                if(key.Contains(" MB ")||key.Contains(" GB ")){
                    var match=Storage.Match(key);
                    if(match.Success)return "可用空间 "+match.Groups[1].Value+(!match.Groups[2].Success?"":" | <color=red>"+
                        (match.Groups[2].Value=="CLOUD"?"云存储空间不足！":"磁盘空间不足！")+"</color>");
                }
            }
            if(key[0]=='$')return Prepay.Replace(key,"每班 $$$1，合计 $2");
            if(key.StartsWith("Required Reputation:",StringComparison.Ordinal))return TradeTier.Replace(key,"所需声望：$1");
            if(key.StartsWith("Dead: ",StringComparison.Ordinal))return Bounty.Replace(key,"尸体：$1  活捉：$2");
            if(key.StartsWith("Room size:",StringComparison.Ordinal))return Room.Replace(key,"舱室面积：$1 格");
            if(key.StartsWith("Parts Count:",StringComparison.Ordinal))return Parts.Replace(key,"部件数：$1");
            if(key.StartsWith("CAUTION: Saves older",StringComparison.Ordinal))
                return Version.Replace(key,"注意：读取 v$1 之前的存档时可能出现问题。");
            if(key.StartsWith("Repaired ",StringComparison.Ordinal))return Repair.Replace(key,"已修复 $2 个部件的 $1 点损伤。");
            if(key.StartsWith(NoShips+" ",StringComparison.Ordinal))
                return "未找到 "+key.Substring(NoShips.Length+1)+" 船长名下合法登记的飞船";
            if(key.StartsWith(NewXPDR,StringComparison.Ordinal))return "新飞船应答器："+key.Substring(NewXPDR.Length);
            if(key.StartsWith("Bulk trade: ",StringComparison.Ordinal)){
                var match=Bulk.Match(key);
                if(match.Success){
                    string item=match.Groups[2].Value, zh;
                    if(Table.Items.Contains(item) && Table.Labels.TryGetValue(item,out zh))item=zh;
                    return "大宗交易："+match.Groups[1].Value+" × "+item;
                }
            }
            return key;
        }

        internal static string Translate(string text)
        {
            if(String.IsNullOrEmpty(text) || text.Length>256)return text;
            string key=text.Trim(),zh=Phrase(key);
            if(zh==key)return text;
            if(key.Length==text.Length)return zh;
            int at=text.IndexOf(key,StringComparison.Ordinal);
            return text.Substring(0,at)+zh+text.Substring(at+key.Length);
        }
    }
}
