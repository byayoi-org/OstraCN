using System;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OstraCN
{
    // A caption baked into the HUD sprite. The original CanvasGroup continues
    // to handle pause flashes. Do not touch the time bar or its input targets.
    internal static class PauseLabel
    {
        static ManualLogSource log;
        internal static void Install(ManualLogSource logger)
        {
            log=logger;
            SceneManager.sceneLoaded+=OnLoad;
        }

        static void OnLoad(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="CrewSim")return;
            GameObject root=null;
            try{
                var sim=UnityEngine.Object.FindFirstObjectByType<CrewSim>();
                if(!sim)return;
                var group=AccessTools.Field(typeof(CrewSim),"cgPause").GetValue(sim) as CanvasGroup;
                if(!group || group.name!="bmpPause" || !group.transform.parent ||
                    group.transform.parent.name!="Canvas PopUp" || group.transform.Find("OstraCNPause"))return;
                var source=group.GetComponent<Image>();
                if(!source || !source.enabled || !source.overrideSprite ||
                    source.overrideSprite.name!="GUIPlaybackIconPAUSE")return;
                var tint=source.color;
                root=new GameObject("OstraCNPause",typeof(RectTransform));
                var frame=(RectTransform)root.transform;
                frame.SetParent(group.transform,false);
                frame.anchorMin=Vector2.zero;frame.anchorMax=Vector2.one;
                frame.offsetMin=frame.offsetMax=Vector2.zero;
                // The popup is a wide strip with a centered, aspect-fitted
                // sprite. Keep the two glyphs and bars together as it resizes.
                var aspect=root.AddComponent<AspectRatioFitter>();
                aspect.aspectRatio=3.2f;
                aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
                var label=Child(frame,"Caption",.09f,.71f,0f).gameObject.AddComponent<TextMeshProUGUI>();
                if(!Preview.ChineseFont)throw new InvalidOperationException("Pause font unavailable");
                label.raycastTarget=false;label.font=Preview.ChineseFont;
                label.text="暂停";label.color=tint;label.alignment=TextAlignmentOptions.Center;
                label.textWrappingMode=TextWrappingModes.NoWrap;
                label.fontSizeMin=4;label.fontSize=label.fontSizeMax=128;label.enableAutoSizing=true;
                for(int i=0;i<2;i++){
                    var bar=Child(frame,"Bar"+i,.71f+i*.087f,.768f+i*.087f,.21f).gameObject.AddComponent<Image>();
                    bar.color=tint;bar.raycastTarget=false;
                }
                source.color=new Color(tint.r,tint.g,tint.b,0f);
            }catch(Exception ex){
                if(root)UnityEngine.Object.Destroy(root);
                log.LogWarning("Pause indicator unavailable: "+ex.Message);
            }
        }

        static RectTransform Child(RectTransform parent,string name,float left,float right,float inset)
        {
            var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            rect.anchorMin=new Vector2(left,inset);rect.anchorMax=new Vector2(right,1f-inset);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            return rect;
        }
    }
}
