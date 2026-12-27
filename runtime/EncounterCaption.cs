using System;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine.UI;

namespace OstraCN
{
    // Keep captions out of the event model, history, choices and repeat visits.
    // DataHandler.LoadPNG names a texture after the original relative PNG path.
    internal sealed class EncounterCaption : ITextPreprocessor
    {
        readonly ITextPreprocessor previous;
        readonly RawImage view;
        readonly string source,path,caption;
        static ManualLogSource log;
        EncounterCaption(ITextPreprocessor prior,RawImage image,string original,string file,string details)
        {
            previous=prior;view=image;source=original;path=file;caption=details;
        }
        internal static void Install(ManualLogSource logger)
        {
            log=logger;
            var hooks=new Harmony("local.ostracn.captions");
            try{
                hooks.Patch(AccessTools.DeclaredMethod(typeof(GUISocialCombat2),"SetData"),
                    postfix:new HarmonyMethod(typeof(EncounterCaption),"Encounter"));
                hooks.Patch(AccessTools.DeclaredMethod(typeof(GUIComputer2),"RunFile"),
                    postfix:new HarmonyMethod(typeof(EncounterCaption),"Terminal"));
            }
            catch(Exception e){hooks.UnpatchSelf();log.LogError("Encounter captions unavailable: "+e);}
        }
        static void Encounter(TMP_Text ___txtEncDesc,RawImage ___bmpEnc){Bind(___txtEncDesc,___bmpEnc);}
        static void Terminal(TMP_Text ___txtDetail,RawImage ___bmpDetail){Bind(___txtDetail,___bmpDetail);}
        internal static void Bind(TMP_Text label,RawImage image)
        {
            if(!label)return;
            try{
                var prior=label.textPreprocessor;
                var old=prior as EncounterCaption;
                if(old!=null)prior=old.previous;
                string key=image && image.texture?image.texture.name:null;
                string details;
                if(!String.IsNullOrEmpty(key) && !String.IsNullOrEmpty(label.text) &&
                    Table.EncounterCaptions.TryGetValue(key,out details))
                    label.textPreprocessor=new EncounterCaption(prior,image,label.text,key,details);
                else if(old!=null)label.textPreprocessor=prior;
                else return;
                label.SetVerticesDirty();
                label.SetLayoutDirty();
            }catch(Exception e){log.LogWarning("Image caption unavailable: "+e.Message);}
        }
        public string PreprocessText(string text)
        {
            if(Language.English)return EnglishText.Show(text);
            string original=previous==null?text:previous.PreprocessText(text);
            if(text!=source || !view || !view.texture || view.texture.name!=path)return original;
            return original+"\n\n"+caption;
        }
    }
}
