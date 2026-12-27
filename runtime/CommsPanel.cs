using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;
using Ostranauts.ShipGUIs.MFD;
using Ostranauts.ShipGUIs.NavStation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OstraCN
{
    // CanvasDockSysDraw is TMP. The matching CanvasATCDraw uses two overlaid
    // legacy Text meshes. None of these display copies are the menu's inputs.
    internal sealed class CommsPanel : BaseMeshEffect
    {
        sealed class Messages : ITextPreprocessor
        {
            readonly bool startup;
            internal Messages(bool status){startup=status;}
            public string PreprocessText(string text)
            {
                if (Language.English) return EnglishText.Show(text);
                if(String.IsNullOrEmpty(text))return text;
                return startup ? Status(text) : Log(text);
            }
        }

        static readonly Messages Boot = new Messages(true), Transcript = new Messages(false);
        internal static ITextPreprocessor Select(TMP_Text label)
        {
            string name=label.name;
            if(name!="txtStatus" && name!="txComms" && name!="txComms(Clone)")return null;
            var view=label.GetComponentInParent<GUIMessageDisplay>(true);
            if(!view)return null;
            if(name=="txtStatus")
            {
                if(view.transform.Find("pnlComms/txtStatus")!=label.transform)return null;
                if(!label.enableAutoSizing)label.fontSizeMax=label.fontSize;
                label.fontSizeMin=Math.Min(6f,label.fontSizeMax);
                label.enableAutoSizing=true;
                label.textWrappingMode=TextWrappingModes.NoWrap;
                return Boot;
            }
            return label.transform.parent==view.transform.Find("pnlComms/pnlLog/Viewport/txt")
                ? Transcript : null;
        }

        // The boot animation appends dots and a coloured result to each line.
        // Match its own four stems even before all four rows have appeared.
        static readonly string[] Stems = { "Open incoming port", "Build routing table",
            "Load kernel driver", "Interface message Processor" };
        static readonly string[] Steps = { "打开入站端口", "建立路由表", "加载内核驱动", "接口消息处理器" };
        static string Status(string text)
        {
            string[] rows=text.Split('\n');
            for(int i=0;i<rows.Length;i++)
            {
                string row=rows[i];
                for(int n=0;n<Stems.Length;n++)
                {
                    if(!row.StartsWith(Stems[n],StringComparison.OrdinalIgnoreCase))continue;
                    string tail=row.Substring(Stems[n].Length).Replace("DONE","完成")
                        .Replace("OPERATIONAL","运行正常").Replace("operational","运行正常");
                    rows[i]=Steps[n]+tail;
                    break;
                }
            }
            // The boot screen is just 39 units tall. Keep its live progress
            // and colours, but share each line between a pair of completed steps.
            if(rows.Length>=3 && rows.Length<=5 && rows[0].StartsWith(Steps[0],StringComparison.Ordinal) &&
                rows[1].StartsWith(Steps[1],StringComparison.Ordinal) && (rows.Length<5 || rows[4].Length==0)){
                return rows[0]+"　　"+rows[1]+"\n"+rows[2]+(rows.Length>=4?"　　"+rows[3]:"");
            }
            return String.Join("\n",rows);
        }

        const string Connected="Connected with ", Service=" ARS 2000 - Automated Response Service";
        const string Of=" of the ", Listening="<align=\"center\">----------- Listening to ";
        const string PublicAtc=" public ATC channel -------------</align>";
        static string Connection(string contact)
        {
            int service=contact.IndexOf(Service,StringComparison.Ordinal);
            if(service>0)
            {
                string id=contact.Substring(0,service);
                string tail=contact.Substring(service+Service.Length);
                if(tail.StartsWith(Of,StringComparison.Ordinal))
                {
                    string vessel=tail.Substring(Of.Length);
                    return "已接通 "+Atlas.MapName(id,vessel)+"的自动应答服务（"+id+" ARS 2000）";
                }
                if(tail.Length==0)return "已接通 "+id+" ARS 2000 自动应答服务";
            }
            int of=contact.LastIndexOf(Of,StringComparison.Ordinal);
            if(of>0 && of+Of.Length<contact.Length)
            {
                string person=contact.Substring(0,of);
                return "已接通 "+contact.Substring(of+Of.Length)+" 的 "+(person=="Unknown"?"未知联系人":person);
            }
            return "已接通 "+(contact=="Unknown"?"未知联系人":contact);
        }

        static string Log(string text)
        {
            string[] lines=text.Split('\n');
            for(int i=0;i<lines.Length;i++)
            {
                string raw=lines[i],line=raw.Trim();
                if(line.StartsWith(Connected,StringComparison.Ordinal) && line.Length>Connected.Length)
                    line=Connection(line.Substring(Connected.Length));
                else if(line.StartsWith(Listening,StringComparison.Ordinal) && line.EndsWith(PublicAtc,StringComparison.Ordinal)
                    && line.Length>Listening.Length+PublicAtc.Length)
                    line="<align=\"center\">正在监听 "+line.Substring(Listening.Length,line.Length-Listening.Length-PublicAtc.Length)+" 的公共空管频道</align>";
                else if(line=="<align=\"center\">----------------------- Connection established -----------------------</align>")
                    line="<align=\"center\">———— 已建立连接 ————</align>";
                else if(line.StartsWith("ATC Regional Control - ",StringComparison.Ordinal) ||
                    line.StartsWith("OPEN CHANNEL TO ",StringComparison.Ordinal))
                    line=Legacy.Panel(line);
                else continue; // keep messages, timestamps, pilots and callsigns verbatim
                int first=raw.Length-raw.TrimStart().Length;
                lines[i]=raw.Substring(0,first)+line+raw.Substring(raw.TrimEnd().Length);
            }
            return String.Join("\n",lines);
        }

        static readonly Regex Options=new Regex(
            @"(?<=<color=#[A-Fa-f0-9]{8}>)(?:< *)?(?<option>[^<>\n]+?)(?: *>)?(?=</color>)");
        internal static string Display(Text owner,string text)
        {
            if(!owner.transform.parent || owner.transform.parent.name!="goATC")return text;
            if(owner.name=="txtLeft" || owner.name=="txtRight")
                return Options.Replace(text,delegate(Match m){
                    string action=m.Groups["option"].Value,zh;
                    switch(action)
                    {
                        case "申请脱离对接许可": case "Request undocking clearance":zh="申请离港";break;
                        case "申请对接许可": case "Request docking clearance":zh="申请对接";break;
                        case "Request Market data":zh="索取市场数据";break;
                        case "Request crew list":zh="索取船员名单";break;
                        case "SOS Out of fuel":zh="SOS 求救（燃料耗尽）";break;
                        case "SOS Threat Approaching":zh="SOS 求救（威胁逼近）";break;
                        default:return m.Value;
                    }
                    return m.Value.Replace(action,zh);
                });
            if(owner.name!="txtTitle")return text;
            const string title="已接通 - ";
            if(text.StartsWith(title,StringComparison.Ordinal))return "已接通　"+text.Substring(title.Length);
            return text;
        }

        static ManualLogSource log;
        internal static void Install(ManualLogSource logger)
        {
            log=logger;
            try
            {
                new Harmony("local.ostracn.comms").Patch(AccessTools.DeclaredMethod(typeof(GUIMFDDisplay),"Awake"),
                    postfix:new HarmonyMethod(typeof(CommsPanel),"Bind"));
            }
            catch(Exception ex){log.LogWarning("Comms screen layout unavailable: "+ex);}
        }

        static void Bind(GUIMFDDisplay __instance,Text ___txtLeft,Text ___txtRight,Text ___txtTitle)
        {
            var panel=__instance.transform.Find("goATC");
            if(!panel || !___txtLeft || !___txtRight || !___txtTitle ||
                ___txtLeft.transform.parent!=panel || ___txtRight.transform.parent!=panel ||
                ___txtTitle.transform.parent!=panel)return;
            SetUp(___txtLeft,___txtRight);
            SetUp(___txtRight,___txtLeft);
            SetUp(___txtTitle,null);
        }

        Text field,opposite;
        static bool notifying;
        static void SetUp(Text text,Text other)
        {
            if(text.GetComponent<CommsPanel>())return;
            // Keep one mesh row for each selector. The effect below fits the actual
            // glyphs, including fallback-font bearings and the luminous arrow.
            text.horizontalOverflow=HorizontalWrapMode.Overflow;
            text.verticalOverflow=VerticalWrapMode.Overflow;
            var fit=text.gameObject.AddComponent<CommsPanel>();
            fit.field=text;
            fit.opposite=other;
            if(other)text.RegisterDirtyVerticesCallback(fit.RefreshPeer);
            text.SetVerticesDirty();
        }

        void RefreshPeer()
        {
            if(notifying || !opposite || CanvasUpdateRegistry.IsRebuildingGraphics())return;
            try{notifying=true;opposite.SetVerticesDirty();}
            finally{notifying=false;}
        }

        protected override void OnDestroy()
        {
            if(field && opposite)field.UnregisterDirtyVerticesCallback(RefreshPeer);
            base.OnDestroy();
        }

        // Each selector has a small annotation and a large action. The serialized
        // fields have identical 485 x 453 rects. Blank cells own no horizontal space.
        static readonly Regex Tags=new Regex(@"</?(?:size|color|b|i)(?:=[^<>]+)?>",RegexOptions.IgnoreCase);
        static List<int> Filled(string value)
        {
            var slots=new List<int>();
            if(String.IsNullOrEmpty(value))return slots;
            var lines=Tags.Replace(value,"").Split('\n');
            for(int n=0;n<lines.Length;n++)
                if(lines[n].Trim().Length>0)slots.Add(n);
            return slots;
        }

        struct Row
        {
            public int start,end;
            public float x0,x1,y0,y1;
            public float Center {get{return (y0+y1)*.5f;}}
            public void Include(Row glyph)
            {
                x0=Math.Min(x0,glyph.x0);x1=Math.Max(x1,glyph.x1);
                y0=Math.Min(y0,glyph.y0);y1=Math.Max(y1,glyph.y1);
                end=glyph.end;
            }
        }

        // TextGenerator may omit whitespace quads. Measure the emitted glyphs
        // instead of treating string indices (including rich tags) as vertices.
        static List<Row> Measure(VertexHelper mesh,float step)
        {
            var rows=new List<Row>();
            var v=new UIVertex();
            for(int i=0;i+3<mesh.currentVertCount;i+=4)
            {
                mesh.PopulateUIVertex(ref v,i);
                Vector3 a=v.position;
                mesh.PopulateUIVertex(ref v,i+2);
                Vector3 b=v.position;
                if(Math.Abs(b.x-a.x)<.01f || Math.Abs(b.y-a.y)<.01f)continue;
                var glyph=new Row{start=i,end=i+4,x0=Math.Min(a.x,b.x),x1=Math.Max(a.x,b.x),
                    y0=Math.Min(a.y,b.y),y1=Math.Max(a.y,b.y)};
                int last=rows.Count-1;
                if(last<0 || rows[last].Center-glyph.Center>step*.58f)rows.Add(glyph);
                else
                {
                    Row row=rows[last];
                    row.Include(glyph);
                    rows[last]=row;
                }
            }
            return rows;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if(!IsActive() || !field || mesh.currentVertCount<4)return;
            Rect rect=field.rectTransform.rect;
            if(rect.width<20f || rect.height<10f)return;
            if(!opposite)
            {
                var header=Measure(mesh,float.MaxValue);
                if(header.Count==1)Place(mesh,header[0],rect.center.x,rect.center.y,rect.width-22f,rect.height-8f,0);
                return;
            }
            float step=rect.height/12f;
            var rows=Measure(mesh,step);
            var own=Filled(field.text);
            var peer=Filled(opposite.text);
            bool grid=rows.Count==own.Count && own.Count>0 && own[own.Count-1]<12;
            bool right=field.name=="txtRight";
            for(int i=0;i<rows.Count;i++)
            {
                int slot=grid?own[i]:-1;
                bool shared=!grid || peer.Contains(slot);
                float width=shared ? rect.width*.5f-12f : rect.width-8f;
                float y=grid ? rect.yMax-step*(slot+.4f) : rows[i].Center;
                float h=grid && slot%2==0 ? step*.71f : step*.87f;
                Place(mesh,rows[i],right?rect.xMax-2f:rect.xMin+2f,y,width,h,right?1:-1);
            }
        }

        static void Place(VertexHelper mesh,Row row,float x,float y,float width,float height,int anchor)
        {
            float k=Math.Min(1f,Math.Min(width/(row.x1-row.x0),height/(row.y1-row.y0)));
            float from=anchor<0 ? row.x0 : anchor>0 ? row.x1 : (row.x0+row.x1)*.5f;
            var v=new UIVertex();
            for(int i=row.start;i<row.end;i++)
            {
                mesh.PopulateUIVertex(ref v,i);
                var p=v.position;
                p.x=x+(p.x-from)*k;
                p.y=y+(p.y-row.Center)*k;
                v.position=p;
                mesh.SetUIVertex(v,i);
            }
        }
    }
}
