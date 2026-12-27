using System;
using System.Collections.Generic;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OstraCN
{
    // GUIOneSheet binds its first image before the enclosing layout group
    // assigns a width. Update the font sizes when that geometry becomes ready.
    internal sealed class ReaderFit : MonoBehaviour
    {
        float lastWidth;
        RawImage owner;
        Texture page;
        internal void Bind(RawImage image)
        {
            owner=image;
            page=image?image.texture:null;
            ApplyLanguage();
        }
        internal void ApplyLanguage()
        {
            // Hide the entire overlay, including its pointer target. Keep the
            // user's choice of illustration or text for the current page.
            gameObject.SetActive(!Language.English && owner && page && owner.texture==page);
        }
        void OnEnable(){Refresh();}
        void OnRectTransformDimensionsChange(){if(isActiveAndEnabled)Refresh();}
        void Refresh()
        {
            float width=((RectTransform)transform).rect.width;
            if(width<1 || Mathf.Abs(width-lastWidth)<.1f)return;
            lastWidth=width;
            ManualReader.Resize(transform,width);
        }
    }

    // One view per existing page image. The source texture, stock zoom and scroll
    // controls stay intact. Only the small switch consumes pointer input.
    internal static class ManualReader
    {
        static ManualLogSource log;
        static readonly Color Ink=new Color32(27,48,57,255);
        static readonly Color Teal=new Color32(14,87,90,255);
        static readonly Color Paper=new Color32(248,244,231,255);
        static readonly Color Accent=new Color32(206,93,41,255);
        internal static void Install(ManualLogSource logger)
        {
            log=logger;
            var patcher=new Harmony("local.ostracn.manual");
            try
            {
                patcher.Patch(AccessTools.DeclaredMethod(typeof(GUIManual),"SetPage",new[]{typeof(int)}),
                    postfix:new HarmonyMethod(typeof(ManualReader),"Spread"));
                patcher.Patch(AccessTools.DeclaredMethod(typeof(GUIManual),"SetZoomPage",new[]{typeof(int)}),
                    postfix:new HarmonyMethod(typeof(ManualReader),"Zoom"));
                patcher.Patch(AccessTools.DeclaredMethod(typeof(GUIOneSheet),"SetUI"),
                    postfix:new HarmonyMethod(typeof(ManualReader),"Single"));
            }
            catch(Exception ex){patcher.UnpatchSelf();log.LogError("Manual reader unavailable: "+ex);}
        }
        static void Spread(List<string> ___aPages,int ___nIndex,RawImage ___bmpPageL,RawImage ___bmpPageR)
        {
            Bind(___bmpPageL,___aPages,___nIndex);
            Bind(___bmpPageR,___aPages,___nIndex+1);
        }
        static void Zoom(List<string> ___aPages,int ___nIndexZoom,RawImage ___bmpPageZoomed)
        {
            Bind(___bmpPageZoomed,___aPages,___nIndexZoom);
        }
        static void Single(GUIOneSheet __instance)
        {
            var target=__instance.transform.Find("Viewport/RawImage");
            if(!target)return;
            var props=__instance.GetPropMap();
            string path;
            BindPath(target.GetComponent<RawImage>(),props!=null && props.TryGetValue("strPNG",out path)?path:null,true);
        }
        static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
        {
            var box=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            box.SetParent(parent,false);
            box.anchorMin=new Vector2(x,y);
            box.anchorMax=new Vector2(x+w,y+h);
            box.offsetMin=box.offsetMax=Vector2.zero;
            return box;
        }
        static Image Fill(RectTransform rect,Color color)
        {
            var img=rect.gameObject.AddComponent<Image>();
            img.color=color;
            img.raycastTarget=false;
            return img;
        }
        static void Label(RectTransform rect,Color color,TextAlignmentOptions align)
        {
            var t=rect.gameObject.AddComponent<TextMeshProUGUI>();
            t.raycastTarget=false;
            t.color=color;
            t.richText=false;
            t.textWrappingMode=TextWrappingModes.Normal;
            t.alignment=align;
            t.enableAutoSizing=true;
            t.overflowMode=TextOverflowModes.Truncate;
        }
        static RectTransform Create(RawImage image)
        {
            var root=Box(image.transform,"OstraCNManual",0,0,1,1);
            root.gameObject.SetActive(false);
            var sheet=Box(root,"Sheet",0,0,1,1);
            Fill(sheet,Paper);
            Fill(Box(sheet,"Stripe",0,.985f,1,.015f),Teal);
            Fill(Box(sheet,"Index",.06f,.915f,.012f,.033f),Accent);
            Label(Box(sheet,"Section",.091f,.907f,.54f,.05f),Teal,TextAlignmentOptions.MidlineLeft);
            Label(Box(sheet,"Heading",.06f,.805f,.88f,.092f),Ink,TextAlignmentOptions.MidlineLeft);
            Fill(Box(sheet,"Rule",.06f,.79f,.88f,.0025f),Teal);
            Label(Box(sheet,"Body",.06f,.082f,.88f,.68f),Ink,TextAlignmentOptions.TopLeft);
            Fill(Box(sheet,"Base",.06f,.069f,.88f,.0018f),Teal);
            Label(Box(sheet,"Footer",.06f,.012f,.47f,.049f),Teal,TextAlignmentOptions.MidlineLeft);
            Label(Box(sheet,"Number",.62f,.012f,.32f,.049f),Ink,TextAlignmentOptions.MidlineRight);
            var tab=Box(root,"Switch",.685f,.906f,.255f,.054f);
            var bg=Fill(tab,Teal);
            bg.raycastTarget=true;
            var button=tab.gameObject.AddComponent<Button>();
            button.targetGraphic=bg;
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            var title=Box(tab,"Caption",.04f,.05f,.92f,.9f);
            Label(title,Color.white,TextAlignmentOptions.Center);
            button.onClick.AddListener(delegate {
                if(Language.English)return;
                bool chinese=!sheet.gameObject.activeSelf;
                sheet.gameObject.SetActive(chinese);
                title.GetComponent<TMP_Text>().text=chinese?"查看原图":"阅读中文";
            });
            root.gameObject.AddComponent<ReaderFit>();
            return root;
        }
        static void Size(Transform root,string field,float max)
        {
            var t=root.Find(field).GetComponent<TMP_Text>();
            t.fontSizeMin=max*.43f;
            t.fontSize=t.fontSizeMax=max;
        }
        internal static void Resize(Transform root,float unit)
        {
            var sheet=root.Find("Sheet");
            Size(sheet,"Section",unit*.031f);
            Size(sheet,"Heading",unit*.05f);
            Size(sheet,"Body",unit*.033f);
            Size(sheet,"Footer",unit*.022f);
            Size(sheet,"Number",unit*.027f);
            Size(root,"Switch/Caption",unit*.032f);
        }
        static void Bind(RawImage image,List<string> pages,int ix)
        {
            BindPath(image,pages!=null && ix>=0 && ix<pages.Count?pages[ix]:null,false);
        }
        static void BindPath(RawImage image,string path,bool scene)
        {
            if(!image)return;
            var root=image.transform.Find("OstraCNManual");
            try
            {
                string[] page;
                if(path==null || !image.texture || (!Table.Manuals.TryGetValue(path,out page) &&
                    (!scene || !Table.Artwork.TryGetValue(path,out page))))
                {
                    if(root)root.GetComponent<ReaderFit>().Bind(null);
                    return;
                }
                if(!root)root=Create(image);
                var sheet=root.Find("Sheet");
                float width=image.rectTransform.rect.width;
                Resize(root,width<1f?791f:width);
                sheet.Find("Section").GetComponent<TMP_Text>().text=page[0];
                sheet.Find("Heading").GetComponent<TMP_Text>().text=page[2];
                sheet.Find("Body").GetComponent<TMP_Text>().text=page[3];
                sheet.Find("Footer").GetComponent<TMP_Text>().text=scene?"图文资料   /   简体中文":"船员手册   /   简体中文";
                sheet.Find("Number").GetComponent<TMP_Text>().text=page[1];
                root.Find("Switch/Caption").GetComponent<TMP_Text>().text="查看原图";
                sheet.gameObject.SetActive(true);
                root.GetComponent<ReaderFit>().Bind(image);
            }
            catch(Exception ex)
            {
                if(root){
                    var fit=root.GetComponent<ReaderFit>();
                    if(fit)fit.Bind(null);
                    else root.gameObject.SetActive(false);
                }
                log.LogError("Could not bind image "+path+": "+ex);
            }
        }
    }
}
