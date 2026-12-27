using System;
using BepInEx.Logging;
using HarmonyLib;
using Ostranauts.ShipGUIs.NavStation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OstraCN
{
    // This note lives on the navigation console's animated button, outside GUIOneSheet.
    // The console still owns the button, its movement and the tutorial's dismissal event.
    internal sealed class NavigationNote : MonoBehaviour
    {
        const string Path = "manuals/DON'T CRASH/000.png";
        static ManualLogSource log;
        static readonly Color Ink = new Color32(19,54,97,255);
        static readonly Color Blue = new Color32(17,71,136,255);
        static readonly Color Rule = new Color32(148,169,184,255);
        RawImage image;
        RectTransform sheet;

        // NAME, OUT, SHIP and similar captions have other meanings outside this panel.
        // Match the control first, then translate only its own static caption at render time.
        sealed class Dial : ITextPreprocessor
        {
            readonly string source,caption;
            internal Dial(string source,string caption){this.source=source;this.caption=caption;}
            public string PreprocessText(string text)
            {
                if(Language.English)return text;
                if(text==source)return caption;
                if(text==source+"\n")return caption+"\n";
                return Labels.Instance.PreprocessText(text);
            }
        }

        static Dial Caption(Transform tr)
        {
            switch(tr.name)
            {
                case "txt":
                    switch(tr.parent.name)
                    {
                        case "btnZoomStn":return new Dial("STN","空间站");
                        case "btnZoomATC":return new Dial("ATC","空管区");
                        case "btnZoomPlanet":return new Dial("PLA","行星");
                        case "btnZoomInner":return new Dial("INR","内行星");
                        case "btnZoomOuter":return new Dial("OUT","外行星");
                        case "btnTimeRateReset":return new Dial("RESET","现在");
                        case "btnProxClear":
                        case "btnTrackClear":return new Dial("CLEAR","解除");
                    }
                    break;
                case "lblFFWDPast":return new Dial("REV","回拨");
                case "lblFFWDFuture":return new Dial("FWD","快进");
                case "lblFollowShip":
                case "lblShip":return tr.name=="lblFollowShip" || tr.parent.name=="TrackingMode"
                    ? new Dial("SHIP","本船") : null;
                case "lblTRG":
                case "lblRefOff":
                case "lblFollowTarget":return new Dial("TRG","目标");
                case "lblBary":
                case "lblRefBary":return new Dial("BARY","质心");
                case "lblRef":
                case "lblTitle":return tr.name=="lblRef" || tr.parent.name=="Focus"
                    ? new Dial("FOCUS","焦点") : null;
                case "lblLabelsName":
                case "lblName":return tr.name=="lblLabelsName" || tr.parent.name=="ShipLabels"
                    ? new Dial("NAME","船名") : null;
                case "lblLabelsAlt":
                case "lblAlt":return tr.name=="lblLabelsAlt" || tr.parent.name=="ShipLabels"
                    ? new Dial("ALT","交替") : null;
                case "lblLow":if(tr.parent.name=="pnlEfficiency")return new Dial("Low","低");break;
                case "lblHigh":if(tr.parent.name=="pnlEfficiency")return new Dial("High","高");break;
                case "lblCrsCoastMin":return new Dial("LONG","长");
                case "lblCrsCoastMax":return new Dial("SHORT","短");
            }
            return null;
        }

        internal static ITextPreprocessor Select(TMP_Text label)
        {
            var tr=label.transform;
            if(!tr.parent)return null;
            var dial=Caption(tr);
            if(dial==null || (!label.GetComponentInParent<NavModBase>(true) &&
                !label.GetComponentInParent<GUIOrbitDraw>(true)))return null;
            if(!label.enableAutoSizing)label.fontSizeMax=label.fontSize;
            label.fontSizeMin=Math.Min(6f,label.fontSizeMax);
            label.enableAutoSizing=true;
            return dial;
        }

        internal static void Install(ManualLogSource logger)
        {
            log=logger;
            var hooks=new Harmony("local.ostracn.navnote");
            try
            {
                hooks.Patch(AccessTools.DeclaredMethod(typeof(GUIOrbitDraw),"Awake"),
                    postfix:new HarmonyMethod(typeof(NavigationNote),"Attach"));
            }
            catch(Exception ex){hooks.UnpatchSelf();log.LogError("Navigation note unavailable: "+ex);}
        }

        static void Attach(GUIOrbitDraw __instance,Button ___btnNote)
        {
            try
            {
                // The older console has the same children but no serialized button reference.
                var note=___btnNote?___btnNote.transform:__instance.transform.Find("btnNote");
                if(!note || !note.GetComponent<Button>())return;
                var bmp=note.Find("bmp");
                if(bmp && bmp.GetComponent<RawImage>() && !bmp.GetComponent<NavigationNote>())
                    bmp.gameObject.AddComponent<NavigationNote>();
            }
            catch(Exception ex){log.LogWarning("Cannot bind navigation note: "+ex.Message);}
        }

        void OnEnable()
        {
            image=GetComponent<RawImage>();
            // A console can receive the actual PNG after Awake. Observe only its own image.
            image.RegisterDirtyMaterialCallback(Refresh);
            Refresh();
        }
        void OnDisable()
        {
            if(image)image.UnregisterDirtyMaterialCallback(Refresh);
        }
        internal void Refresh()
        {
            try
            {
                var texture=image?image.texture:null;
                if(Language.English || !isActiveAndEnabled || !texture || !image.enabled ||
                    !String.Equals(texture.name,Path,StringComparison.OrdinalIgnoreCase))
                {
                    if(sheet)sheet.gameObject.SetActive(false);
                    return;
                }
                if(!sheet)Create();
                sheet.gameObject.SetActive(true);
            }
            catch(Exception ex)
            {
                if(sheet)sheet.gameObject.SetActive(false);
                enabled=false;
                log.LogWarning("Navigation note left unchanged: "+ex.Message);
            }
        }

        // All units are fractions of the original image, measured from the top left.
        static RectTransform Box(Transform parent,string name,float x,float y,float right,float bottom)
        {
            var box=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            box.SetParent(parent,false);
            box.anchorMin=new Vector2(x,1f-bottom);
            box.anchorMax=new Vector2(right,1f-y);
            box.offsetMin=box.offsetMax=Vector2.zero;
            return box;
        }
        static void Fill(RectTransform box,Color color)
        {
            var bg=box.gameObject.AddComponent<Image>();
            bg.raycastTarget=false;
            bg.color=color;
        }
        void Label(string name,string value,float x,float y,float right,float bottom,Color color,
            TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft)
        {
            var t=Box(sheet,name,x,y,right,bottom).gameObject.AddComponent<TextMeshProUGUI>();
            t.raycastTarget=false;
            t.richText=false;
            t.textWrappingMode=TextWrappingModes.NoWrap;
            t.alignment=align;
            t.overflowMode=TextOverflowModes.Truncate;
            t.color=color;
            t.fontSizeMin=4;
            t.fontSize=t.fontSizeMax=128;
            t.enableAutoSizing=true;
            t.text=value;
        }
        void Section(string name,string title,float y)
        {
            Label(name,title,.057f,y,.40f,y+.046f,Blue);
            Fill(Box(sheet,"Rule",.405f,y+.023f,.96f,y+.025f),Rule);
        }
        void Create()
        {
            var title=Table.Artwork[Path][2];
            sheet=Box(transform,"OstraCNNavNote",0,0,1,1);
            sheet.gameObject.SetActive(false);
            Fill(sheet,new Color32(244,237,223,255));
            Fill(Box(sheet,"Margin",.027f,0,.030f,1),new Color32(190,107,92,255));
            Label("Title",title,.055f,.012f,.49f,.088f,Blue);
            Label("Hint","点击便签展开或收起",.51f,.032f,.96f,.071f,Ink,TextAlignmentOptions.MidlineRight);
            Section("Controls","飞行模式",.106f);
            Label("Keys","导航模式拨到上挡为“地图控制”，下挡为“姿控机动”（RCS）。\n"+
                "W 前进　 S 后退　 A 左移　 D 右移\n"+
                "Q 逆时针转　 E 顺时针转　 R 停止旋转",
                .057f,.155f,.97f,.284f,Ink);
            Section("Approach","对接检查表",.308f);
            Label("Steps","1　点击目标，转到方位角 BRG 为 0°（即 360°）。\n"+
                "2　飞向目标，记得留足减速距离！\n"+
                "3　距离 RNG 小于 5 km 时，点击右侧的“切换到通信面板”。\n"+
                "4　选择“呼叫飞船”，选中目标船，申请对接许可。\n"+
                "5　对准两船的对接环，以低于 100 m/s 的相对速度接近。\n"+
                "6　等“对接夹对准”绿灯亮起，按下“对接夹”（CLAMPS）。\n"+
                "7　每人来一杯“不朽”伏特加！",
                .057f,.359f,.97f,.648f,Ink);
            Section("Reference","仪表速查",.663f);
            Label("Target","VREL　相对速度\nVCRS　横向速度\nRNG　 距离\nBRG　 方位角，0° 为正前方",
                .057f,.718f,.503f,.865f,Ink);
            Label("Ship","P.O.R.　最近或最大的引力井\nΔv　剩余燃料可改变的速度（m/s）\nRCS　姿态控制系统，提供推力\nETA　预计抵达时间",
                .522f,.718f,.97f,.865f,Ink);
            Fill(Box(sheet,"LegendRule",.057f,.886f,.96f,.888f),Rule);
            Label("Legend","星图图例　箭头代表飞船，十字是目标，星号代表未知物。\n"+
                "弧形阴影是行星或小行星，中央的箭头是本船。",
                .057f,.897f,.97f,.98f,Ink);
        }
    }
}
