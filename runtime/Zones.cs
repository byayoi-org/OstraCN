using System;
using System.Reflection;
using HarmonyLib;
using Ostranauts.ShipGUIs;
using Ostranauts.ShipGUIs.Zones;
using TMPro;
using UnityEngine.UI;

namespace OstraCN
{
    // ZoneListEntry reads back option.text as a dictionary key. Only change
    // what TMP draws, including the detached clones built by TMP_Dropdown.
    internal static class Zones
    {
        internal static ITextPreprocessor Select(TMP_Text label)
        {
            var parent=label.transform.parent;
            if(!parent)return null;
            if(label.name=="Item Label"){
                // AddItem instantiates an active clone, then reparents it.
                // Resolve the owning panel when TMP actually lays it out.
                if(!parent.parent || label.GetComponentInParent<GUIZones>(true) ||
                    label.GetComponentInParent<ZoneListEntry>(true))return new Option(label);
            }
            if(label.name=="Label"){
                if(label.GetComponentInParent<ZoneListEntry>(true) ||
                   (parent.name=="ddlOwner" && label.GetComponentInParent<GUIZones>(true)))return new Option(label);
            }
            if(label.name=="Text" && parent.name=="DropDownButton"){
                var row=label.GetComponentInParent<ZoneListEntry>(true);
                if(row){
                    label.fontSizeMax=label.fontSize;
                    label.fontSizeMin=Math.Min(9f,label.fontSize);
                    label.textWrappingMode=TextWrappingModes.NoWrap;
                    label.enableAutoSizing=true;
                    return new Summary(row);
                }
            }
            return null;
        }

        static string Trigger(string id)
        {
            switch(id){
                case "TriggerTutorialDoor":return "离开初始区";
                case "TriggerTutorialBridge":return "进入教学舰桥";
                case "TriggerTutorialHallwayConduit":return "经过教学走廊";
                case "TriggerEnterShip":return "登船";
                case "TriggerFirstReturnOKLG":return "首次返回 OKLG";
                case "TriggerFirstDockFlotilla":return "首次停靠船队";
                case "TriggerFirstDockNewCal":return "首次停靠新加州";
                case "TriggerFirstDockVLA01":return "首次停靠洛杉矶施工区";
                case "TriggerPOI":return "兴趣点";
                case "TriggerCeresP4XinhuaIntro":return "谷神星·新华";
                case "TriggerCeresP4TitanIntro":return "谷神星·泰坦";
                default:return null;
            }
        }

        static string Category(string name)
        {
            return name.StartsWith("类别：",StringComparison.Ordinal)?name.Substring(3):name;
        }

        sealed class Option:ITextPreprocessor
        {
            readonly TMP_Text label;
            internal Option(TMP_Text label){this.label=label;}
            public string PreprocessText(string text)
            {
                if (Language.English) return text;
                if(String.IsNullOrEmpty(text) || !label)return text;
                if(label.name=="Item Label" && !label.GetComponentInParent<ZoneListEntry>(true) &&
                    !label.GetComponentInParent<GUIZones>(true))return Labels.Instance.PreprocessText(text);
                switch(text){
                    case "Haul":return "储物区";
                    case "Barter":return "交易区";
                    case "Forbid":return "禁行区";
                    case "Trigger":return "触发区";
                    case "TrgOnOwner":return "所有者触发";
                    case "ZoneCaptainAndCrew":return "船长与船员";
                    case "ZoneCaptain":return "仅船长";
                    case "ZoneCrew":return "仅船员";
                    case "ZoneAnyone":return "所有人";
                    case "ZoneNonCrew":return "非本船人员";
                    case "ZonePlayer":return "玩家";
                }
                // Preserve other person-spec keys as distinct editor choices.
                if(label.GetComponentInParent<TMP_Dropdown>(true))return text;
                if(text.StartsWith("Trigger",StringComparison.Ordinal) && label.transform.parent){
                    // The tutorial bridge and door share a stock display name.
                    var toggle=label.transform.parent.GetComponentInChildren<Toggle>(true);
                    if(toggle)return Trigger(toggle.name)??text;
                }
                return Category(Labels.Instance.PreprocessText(text));
            }
        }

        // The stock summary truncates after 22 UTF-16 characters, which can
        // split a category or an editor trigger ID. Read the selected keys.
        sealed class Summary:ITextPreprocessor
        {
            static readonly FieldInfo zone=AccessTools.Field(typeof(ZoneListEntry),"_jsonZone"),
                panel=AccessTools.Field(typeof(ZoneListEntry),"_guiZones");
            readonly ZoneListEntry row;
            internal Summary(ZoneListEntry row){this.row=row;}
            public string PreprocessText(string text)
            {
                if (Language.English) return text;
                if(!row || zone==null || panel==null)return Labels.Instance.PreprocessText(text);
                var data=zone.GetValue(row) as JsonZone;
                var ui=panel.GetValue(row) as GUIZones;
                if(data==null || !ui || data.categoryConds==null || data.categoryConds.Length==0)
                    return Labels.Instance.PreprocessText(text);
                var keys=data.categoryConds;
                string first=CategoryName(ui,keys[0]);
                if(String.IsNullOrEmpty(first))return text;
                if(keys.Length==1)return first;
                string second=CategoryName(ui,keys[1]);
                if(String.IsNullOrEmpty(second))return text;
                if(keys.Length==2 && first.Length+second.Length<=8)return first+"、"+second;
                return first+"等"+keys.Length+"类";
            }
            static string CategoryName(GUIZones ui,string key)
            {
                if(String.IsNullOrEmpty(key))return null;
                string name;
                if(ui.Categories!=null && ui.Categories.TryGetValue(key,out name) && !String.IsNullOrEmpty(name))
                    return Category(name);
                return Trigger(key);
            }
        }

        internal static void AttachName(TMP_InputField input)
        {
            if(input.name!="NameInputField" || !input.GetComponentInParent<ZoneListEntry>(true))return;
            var name=new DefaultName(input);
            input.textComponent.textPreprocessor=name;
            input.onSelect.AddListener(name.Begin);
            input.onDeselect.AddListener(name.End);
            input.textComponent.SetVerticesDirty();
        }

        // GUIZones.GetNewZoneName emits exactly "zone " + a positive integer.
        // Show the original while editing so IME, selection and caret offsets
        // always refer to the actual string, not the shorter Chinese display.
        sealed class DefaultName:ITextPreprocessor
        {
            readonly TMP_InputField input;
            bool editing;
            internal DefaultName(TMP_InputField field){input=field;}
            internal void Begin(string value){editing=true;Refresh();}
            internal void End(string value){editing=false;Refresh();}
            void Refresh()
            {
                if(input && input.textComponent && input.textComponent.isActiveAndEnabled)
                    input.textComponent.ForceMeshUpdate(false,true);
            }
            public string PreprocessText(string text)
            {
                if (Language.English) return text;
                if(editing || !input || input.isFocused || String.IsNullOrEmpty(text))return text;
                string key=input.text;
                if(key==null || key.Length<6 || key.Length>15 || !key.StartsWith("zone ",StringComparison.Ordinal) ||
                    key[5]=='0' || (text!=key && text!=key+"\u200B"))return text;
                for(int i=5;i<key.Length;i++)if(key[i]<'0' || key[i]>'9')return text;
                return "区域"+text.Substring(4);
            }
        }
    }
}
