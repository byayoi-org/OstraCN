using System;
using Ostranauts.ShipGUIs.MFD;
using UnityEngine;
using UnityEngine.UI;

namespace OstraCN
{
    // Only affects the UI.Text display copy. Keep the source, hit box, transforms,
    // and preferred dimensions used by layout groups and scrollable stories intact.
    internal static class LegacyLayout
    {
        internal static string Caption(Text label,string source)
        {
            switch(source)
            {
                case "Uniques":
                    if(label.transform.parent && label.transform.parent.name=="btnUniques")return "独特部件";
                    break;
                case "高的 / HIGH-": case "好的 / NOMINAL-": case "没有任何 / NONE-":
                    var tr=label.transform;
                    if(!tr.parent || tr.parent.name!="pnlEfficiency" ||
                        !label.GetComponentInParent<Ostranauts.ShipGUIs.GUIRotor>(true))return null;
                    if(tr.name=="lblHigh" && source=="高的 / HIGH-")return "高-";
                    if(tr.name=="lblNominal" && source=="好的 / NOMINAL-")return "正常-";
                    if(tr.name=="lblMin" && source=="没有任何 / NONE-")return "无-";
                    break;
                case "CT Name:":
                    if(label.name=="lblName" && label.transform.parent && label.transform.parent.name=="grpName")
                        return "触发器名：";
                    break;
                case "Duration (h):":
                    if(label.transform.parent && label.transform.parent.name=="grpDuration")return "时长（h）：";
                    break;
                case "Data Editor\n": case "Clear Scene\n": case "Crew Sim\n":
                    if(label.GetComponentInParent<Button>(true))return Labels.Instance.PreprocessText(source).TrimEnd('\n');
                    break;
            }
            return null;
        }

        static string FixedLabel(Text owner)
        {
            if(!owner || !owner.font || !owner.font.dynamic)return null;
            switch(owner.name)
            {
                case "txtTime": case "txtTimeLabels": case "lblReg": case "lblValue":
                case "txtRNGETA": case "txtBRGVCRS": return null;
            }
            string source=owner.text;
            if(String.IsNullOrEmpty(source) || source.Length>160 ||
                owner.GetComponentInParent<GUIMFDDisplay>(true) || owner.GetComponentInParent<InputField>(true) ||
                owner.GetComponentInParent<TMPro.TMP_InputField>(true))return null;
            // Paragraphs under the career viewport have their own measured height.
            var tr=owner.transform;
            if(tr.parent && tr.parent.name=="pnlMainContent")return null;
            var fitter=owner.GetComponent<ContentSizeFitter>();
            if(fitter && fitter.enabled && fitter.verticalFit!=ContentSizeFitter.FitMode.Unconstrained)return null;
            string shown=Legacy.ForDisplay(source,owner);
            if(String.IsNullOrEmpty(shown) || shown.Length>160 || shown.IndexOf("<size=",StringComparison.OrdinalIgnoreCase)>=0)return null;
            for(int i=0;i<shown.Length;i++)
                if(shown[i]>='\u4e00' && shown[i]<='\u9fff')return shown;
            return null;
        }

        static TextGenerator measure;
        static bool measuring;
        static bool Fits(string text,TextGenerationSettings s)
        {
            // Preferred lengths are in font pixels, generationExtents in canvas units.
            float scale=s.scaleFactor>0?s.scaleFactor:1;
            if(s.horizontalOverflow==HorizontalWrapMode.Overflow &&
                measure.GetPreferredWidth(text,s)>(s.generationExtents.x-.5f)*scale)return false;
            return measure.GetPreferredHeight(text,s)<=s.generationExtents.y*scale+.5f;
        }

        internal static void Fit(Text owner,ref TextGenerationSettings settings)
        {
            // Text.preferredWidth and .preferredHeight call here with an unbounded
            // axis. Fitting those requests would feed the result back into layout.
            var box=settings.generationExtents;
            if(measuring || box.x<4 || box.y<4 || settings.fontSize<=0)return;
            string value=FixedLabel(owner);
            if(value==null)return;
            var s=settings;
            int max=s.resizeTextForBestFit?s.resizeTextMaxSize:s.fontSize;
            if(max<1)return;
            if(s.resizeTextForBestFit)max=Math.Min(max,Math.Max(1,(int)Math.Ceiling(box.y)));
            if(max<=18)
            {
                if(s.fontStyle==FontStyle.Bold)s.fontStyle=FontStyle.Normal;
                if(s.fontStyle==FontStyle.BoldAndItalic)s.fontStyle=FontStyle.Italic;
            }
            int min=Math.Min(max,Math.Max(10,(int)(max*.68f)));
            bool single=value.IndexOf('\n')<0 && (box.y<min*2.2f ||
                s.horizontalOverflow==HorizontalWrapMode.Overflow || owner.name=="txtTitle");
            if(single)s.horizontalOverflow=HorizontalWrapMode.Overflow;
            s.resizeTextForBestFit=false;
            s.fontSize=max;
            try
            {
                measuring=true;
                if(measure==null)measure=new TextGenerator();
                if(!Fits(value,s))
                {
                    if(s.lineSpacing>1.05f)s.lineSpacing=1.05f;
                    int lo=min,hi=max;
                    while(lo<hi)
                    {
                        s.fontSize=lo+(hi-lo+1)/2;
                        if(Fits(value,s))lo=s.fontSize;
                        else hi=s.fontSize-1;
                    }
                    s.fontSize=lo;
                }
                // Preserve full glyphs even when the line box is a pixel too tall.
                // KeepInside will fit any residual overhang using the emitted quads.
                s.verticalOverflow=VerticalWrapMode.Overflow;
                settings=s;
            }
            finally {measuring=false;}
        }

        static void KeepInside(Text __instance,VertexHelper __0)
        {
            if(__0==null || __0.currentVertCount==0 || FixedLabel(__instance)==null)return;
            Rect r=__instance.rectTransform.rect;
            if(r.width<4f || r.height<4f)return;
            float x0=float.MaxValue,x1=float.MinValue,y0=float.MaxValue,y1=float.MinValue;
            var v=new UIVertex();
            for(int i=0;i+3<__0.currentVertCount;i+=4)
            {
                __0.PopulateUIVertex(ref v,i);
                Vector3 a=v.position;
                __0.PopulateUIVertex(ref v,i+2);
                Vector3 b=v.position;
                if(Math.Abs(b.x-a.x)<.01f || Math.Abs(b.y-a.y)<.01f)continue;
                x0=Math.Min(x0,Math.Min(a.x,b.x)); x1=Math.Max(x1,Math.Max(a.x,b.x));
                y0=Math.Min(y0,Math.Min(a.y,b.y)); y1=Math.Max(y1,Math.Max(a.y,b.y));
            }
            if(x0>=r.xMin && x1<=r.xMax && y0>=r.yMin && y1<=r.yMax)return;
            float scale=Math.Min(1f,Math.Min((r.width-.5f)/(x1-x0),(r.height-.5f)/(y1-y0)));
            float x=Mathf.Clamp(x0,r.xMin,r.xMax-(x1-x0)*scale);
            float y=Mathf.Clamp(y0,r.yMin,r.yMax-(y1-y0)*scale);
            for(int i=0;i<__0.currentVertCount;i++)
            {
                __0.PopulateUIVertex(ref v,i);
                var p=v.position;
                p.x=x+(p.x-x0)*scale;
                p.y=y+(p.y-y0)*scale;
                v.position=p;
                __0.SetUIVertex(v,i);
            }
        }
    }
}
