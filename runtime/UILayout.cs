using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OstraCN
{
    // Set a policy once when the label is bound. TMP then refits changing
    // text itself. Do not resize a parent, a click target or an input field.
    internal static class UILayout
    {
        internal static void ConfigureFont(TMP_FontAsset font)
        {
            // TMP copies the atlas-specific weight into each fallback material.
            // A large Latin pseudo-bold radius fills the counters in small Hanzi.
            // This asset is private to the Chinese translation.
            font.boldStyle=.14f;
            if(font.material.HasProperty("_WeightBold"))font.material.SetFloat("_WeightBold",.14f);
        }

        static void Fit(TMP_Text t,float low,float high,bool single)
        {
            if(high<=0)return;
            if(single)t.textWrappingMode=TextWrappingModes.NoWrap;
            t.fontSizeMax=high;
            t.fontSizeMin=Math.Min(low,high);
            t.enableAutoSizing=true;
        }

        static void LiftGray(TMP_Text t,float level)
        {
            var c=t.color;
            if(c.a>=.7f && c.r>=.42f && c.r<level && Math.Abs(c.r-c.g)<.01f && Math.Abs(c.r-c.b)<.01f)
                t.color=new Color(level,level,level,c.a);
        }

        static bool Chinese(string s)
        {
            if(String.IsNullOrEmpty(s))return false;
            foreach(char c in s)if(c>='\u3400' && c<='\u9fff')return true;
            return false;
        }

        static bool IsButton(string s)
        {
            return s.StartsWith("btn",StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("chk",StringComparison.OrdinalIgnoreCase) ||
                s.EndsWith("Button",StringComparison.Ordinal);
        }

        internal static void Prepare(TMP_Text t)
        {
            if(t is TextMeshPro && (t.name=="prefabCCTV" || t.name=="prefabCCTV(Clone)")){
                if(Preview.ChineseFont)t.font=Preview.ChineseFont;
                t.fontStyle &= ~FontStyles.Bold;
                t.fontWeight=FontWeight.Regular;
                Fit(t,2f,4f,true);
                return;
            }
            if(!(t is TextMeshProUGUI) || !t.transform.parent)return;
            var p=t.transform.parent;
            string name=t.name, parent=p.name;
            float size=t.enableAutoSizing?t.fontSizeMax:t.fontSize;
            if(size<=0)return;
            if(name=="Label" && (parent=="chkHe" || parent=="chkShe" || parent=="chkThey" ||
                parent=="chkSeekingHe" || parent=="chkSeekingShe" || parent=="chkSeekingThey")){
                Fit(t,9,size,false);
                return;
            }
            if(name=="txtItemList" && parent=="ItemList"){
                Fit(t,14,size,false);
                return;
            }
            if(parent=="pnlTitle" && p.parent && p.parent.name.StartsWith("GUIRoster",StringComparison.Ordinal)){
                // The roster uses fixed cells for each hourly status. A wrapped
                // colon used to spill into the first crew row.
                if(name=="txtWork" || name=="txtSleep" || name=="txtFree" || name=="txtIdle" ||
                   name=="txtHourly" || name=="txtName")Fit(t,10,size,true);
                return;
            }
            if(name=="txtTitle" && parent=="pnlComms"){
                Fit(t,11,size,true);
                return;
            }
            if(name=="txtStatus" && parent=="pnlComms"){
                Fit(t,8,13,true);
                LiftGray(t,.86f);
                return;
            }
            if(name=="txtDescription" && parent.StartsWith("PDAObjective",StringComparison.Ordinal)){
                LiftGray(t,.75f);
                return;
            }
            if(parent=="RotatedChild" && name=="txt" && p.parent &&
                (p.parent.name=="btnUIRight" || p.parent.name=="btnUILeft")){
                LiftGray(t,.75f);
                return;
            }
            if(name=="PanelLabel" && parent.StartsWith("InfoPanelPrefab",StringComparison.Ordinal)){
                Fit(t,9,size,true);
                return;
            }
            if(name=="DirectoryLabel" && parent=="ScrollContent"){
                Fit(t,11,size,true);
                LiftGray(t,.76f);
                return;
            }
            if((name=="HeaderPos1Text" || name=="HeaderPos2Text") && parent=="BGMimicForLayeringText" ||
                name=="TabTextTitle" && parent=="ModalParentMask"){
                Fit(t,13,size,true);
                return;
            }
            if(parent=="TempMuteButton"){Fit(t,11,15,true);return;}
            if(parent=="pnlHeader" && (name=="txtPrice" || name=="txtBuying" || name=="txtStock" ||
                name=="txtSelling" || name=="txtQuantity" || name=="txtDescription" || name=="txtItem")){
                Fit(t,9,size,true);
                return;
            }
            if(name=="TextMeshPro Text" && (parent=="pnlWanted" || parent=="DebugRespawnShip" ||
                parent=="DebugFastTravel" || parent=="GameObject" && p.parent && p.parent.name=="NewNodeRoot")){
                Fit(t,8,size,true);
                return;
            }
            if((parent=="btnTrashUndo" && name=="txt") ||
                (name=="lblKnob" && parent=="Container" && t.rectTransform.rect.width<28) || (name=="Label" &&
                parent.StartsWith("DD",StringComparison.Ordinal) && parent.EndsWith("Selection",StringComparison.Ordinal)) ||
                (name=="txtTitle" && parent=="imgTop" && t.rectTransform.rect.height<=11)){
                // TMP reserves full ascender + descender room even for a single
                // ideograph. In 9-10 unit slots centre the real glyph ink instead.
                t.verticalAlignment=VerticalAlignmentOptions.Geometry;
                Fit(t,8.5f,Math.Max(8.5f,Math.Min(size,10f)),true);
                return;
            }
            if(name=="txt" && parent.StartsWith("pnlShipInfo",StringComparison.Ordinal)){
                Fit(t,11,size,false);
                return;
            }
            if(name=="lblDocCareers" && parent.StartsWith("GUIChargenCareer",StringComparison.Ordinal)){
                // Only the display copy of this wide progress caption loses its line break.
                t.textPreprocessor=CareerCaption.Instance;
                Fit(t,10,size,true);
                return;
            }
            if(name=="lblTitle" && parent.StartsWith("GUIChargenCareer",StringComparison.Ordinal)){
                Fit(t,9,size,false);
                return;
            }
            if(name=="txtRange" && parent=="pnlOrbits"){
                Fit(t,10,14,true);
                return;
            }
            if((name=="txtRNGETA" && parent=="pnlRNGETA") || (name=="txtBRGVCRS" && parent=="pnlBRGVCRS")){
                Fit(t,10,14,false);
                return;
            }
            if(t.enableAutoSizing)return;
            // Compact form captions, toggles, tabs and buttons. Ignore anything
            // driven by a content fitter, a scrollable body or a custom layout.
            var r=t.rectTransform.rect;
            if(r.width<12 || r.height<9 || r.width>1200 || r.height>140 ||
                r.height>size*4.5f || t.GetComponent<ContentSizeFitter>())return;
            bool button=IsButton(parent) || ((parent=="Background" || parent=="Checkmark") &&
                p.parent && IsButton(p.parent.name));
            bool caption=name=="Label" || name=="Text (TMP)" || name=="txtTitle" || name=="lblTitle" ||
                name=="txtLabel" || name=="lbl" || name=="txtHeader" || name=="lblName" ||
                name=="txtNavMode" || name=="lblOn" || name=="lblOff" || name=="lblCenter(Clone)";
            if(!button && !caption)return;
            string source=t.text;
            if(!String.IsNullOrEmpty(source) && source.Length<192 &&
                (Chinese(source) || Chinese(Labels.Instance.PreprocessText(source)) ||
                 (button && source=="ACTIONS"))){
                Fit(t,Math.Max(7f,size*.58f),size,false);
            }
        }

        sealed class CareerCaption:ITextPreprocessor
        {
            internal static readonly CareerCaption Instance=new CareerCaption();
            public string PreprocessText(string text)
            {
                if (Language.English) return EnglishText.Show(text);
                var s=Labels.Instance.PreprocessText(text);
                return s=="登记\n工作经历"?"登记工作经历":s;
            }
        }

        // Info.DrawMainWindow resets the title to a fixed 32 before positioning
        // the header. Wait for the game to finish measuring and keep its anchors.
        static void RefitTitle(Info __instance)
        {
            var t=__instance.mainWindowTitle;
            if(!t || !t.isActiveAndEnabled || t.textPreprocessor==null ||
                !Chinese(t.textPreprocessor.PreprocessText(t.text)))return;
            var m=t.margin;
            t.margin=new Vector4(m.x,0,m.z,0);
            Fit(t,15,24,true);
            t.ForceMeshUpdate();
        }
    }
}
