using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace OstraCN
{
    // These six controls are meshes with their captions baked into the texture.
    // Build independent illuminated caps from the local font. No game art is
    // embedded, edited on disk or changed in the game's shared image cache.
    internal static class MenuButtons
    {
        const int Scale=3;
        static readonly string[] Keys={"Continue","New","Options","Mods","Wiki","Credits"};
        static readonly string[] Titles={"继续","新游戏","选项","模组","百科","制作组"};
        static readonly Color[] Lights={
            new Color(.48f,.96f,.35f),new Color(1f,.35f,.48f),new Color(.99f,.82f,.53f),
            new Color(.20f,.84f,.95f),new Color(.20f,.84f,.95f),new Color(.20f,.84f,.95f)};
        static readonly Texture2D[] caps=new Texture2D[12];
        static readonly Texture2D[] original=new Texture2D[12];
        static ManualLogSource log;
        static TMP_FontAsset font;
        static Color32[] pixels;
        static bool unavailable;

        internal static void Install(ManualLogSource logger)
        {
            log=logger;
            try
            {
                new Harmony("local.ostracn.preview.menu").Patch(
                    AccessTools.DeclaredMethod(typeof(MainMenu),"GetTexture",new[]{typeof(string)}),
                    postfix:new HarmonyMethod(typeof(MenuButtons),"Caption"));
            }
            catch (Exception ex) {log.LogWarning("Main menu captions unavailable: "+ex);}
        }

        static void Caption(string __0,ref Texture2D __result)
        {
            if (unavailable || !__result || String.IsNullOrEmpty(__0)) return;
            for(int i=0;i<Keys.Length;i++)
            {
                string id="GUIBtn"+Keys[i];
                bool down=String.Equals(__0,id+"In.png",StringComparison.OrdinalIgnoreCase);
                if(!down && !String.Equals(__0,id+".png",StringComparison.OrdinalIgnoreCase)) continue;
                int w=i<3?85:i==3?94:84, h=i<3?64:i==3?45:42;
                if(__result.width!=w || __result.height!=h) return;
                int slot=i*2+(down?1:0);
                original[slot]=__result;
                if(!Language.English)__result=Chinese(slot);
                return;
            }
        }

        static Texture2D Chinese(int slot)
        {
            if(caps[slot])return caps[slot];
            var source=original[slot];
            if(!source || unavailable)return source;
            try {return caps[slot]=Draw(slot/2,(slot&1)!=0,source.width,source.height);}
            catch(Exception ex){
                unavailable=true;
                log.LogWarning("Using original menu images: "+ex);
                return source;
            }
        }

        static Texture2D Swap(Texture current)
        {
            if(!current)return null;
            var from=Language.English?caps:original;
            for(int i=0;i<from.Length;i++)
                if(current==from[i])return Language.English?original[i]:Chinese(i);
            return null;
        }

        internal static void Refresh(MainMenu menu)
        {
            // The model caches both button states. Keep the exact up/down
            // slots and refresh visible meshes without synthesizing input.
            var map=AccessTools.Field(typeof(MainMenu),"dictTextures").GetValue(menu) as System.Collections.IDictionary;
            if(map==null)return;
            foreach(var key in Keys){
                var pair=map["btn"+key] as Texture2D[];
                if(pair==null)continue;
                for(int i=0;i<pair.Length;i++){
                    var replacement=Swap(pair[i]);
                    if(replacement)pair[i]=replacement;
                }
            }
            var block=new MaterialPropertyBlock();
            int main=Shader.PropertyToID("_MainTex");
            foreach(var r in ImagesLanguage.Views<Renderer>()){
                if(!r || r.gameObject.scene!=menu.gameObject.scene)continue;
                if(r.HasPropertyBlock()){
                    r.GetPropertyBlock(block);
                    var overrideTex=Swap(block.GetTexture(main));
                    if(overrideTex){
                        block.SetTexture(main,overrideTex);
                        r.SetPropertyBlock(block);
                    }
                }
                var m=r.sharedMaterial;
                if(!m || !m.HasProperty(main))continue;
                var tex=Swap(m.GetTexture(main));
                if(tex)m.SetTexture(main,tex);
            }
        }

        static void Prepare()
        {
            if(font && pixels!=null)return;
            string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"msyh.ttc");
            font=TMP_FontAsset.CreateFontAsset(file,0,60,3,GlyphRenderMode.SMOOTH,512,512);
            if(!font || !font.TryAddCharacters(String.Join("",Titles),false))
                throw new InvalidOperationException("Chinese menu glyphs unavailable");
            font.hideFlags=HideFlags.HideAndDontSave;
            font.atlasTexture.hideFlags=HideFlags.HideAndDontSave;
            pixels=font.atlasTexture.GetPixels32();
        }

        static Texture2D Draw(int i,bool down,int w,int h)
        {
            Prepare();
            int width=w*Scale,height=h*Scale;
            var data=new Color32[width*height];
            bool small=i>=3;
            float halfW=w*.45f,halfH=small?h*.32f:h*.34f;
            string title=Titles[i];
            float em=small?17.5f:21f;
            float advance=em*(title.Length==2?1.22f:1.01f);
            Color light=Lights[i], border=new Color(.085f,.106f,.12f),ink=new Color(.024f,.05f,.08f);
            int inkCount=0;
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                float u=(x+.5f)/Scale-w*.5f,v=(y+.5f)/Scale-h*.5f;
                v+=u*(small?.065f:.12f);
                if(small) u-=v*.15f;
                float dx=halfW-Math.Abs(u),dy=halfH-Math.Abs(v);
                float d=Math.Min(Math.Min(dx,dy),(dx+dy-2f)*.7071f);
                if(d<-3) continue;
                Color color=border;
                if(d<-2) color=border*.6f;
                else if(d<-1) color=v>0 ? new Color(.59f,.55f,.46f):new Color(.24f,.23f,.21f);
                else if(d>=0)
                {
                    float glow=1f-Math.Abs(v)/halfH;
                    color=Color.Lerp(light,Color.white,(down?.49f:.19f)+.21f*glow);
                    color*=Mathf.Lerp(.48f,1f,Mathf.Clamp01(d/4));
                    if(v>halfH-1.4f)color=Color.Lerp(light,Color.white,.56f);
                    if(v< -halfH+1f)color=light;
                    int n=(int)Math.Floor(u/advance+title.Length*.5f);
                    if(n>=0 && n<title.Length)
                    {
                        var glyph=font.characterLookupTable[title[n]].glyph;
                        var rect=glyph.glyphRect;
                        float cx=u-(n-(title.Length-1)*.5f)*advance;
                        int px=(int)Math.Floor(cx*60/em+rect.width*.5f);
                        int py=(int)Math.Floor((v+(down?1:0))*60/em+rect.height*.5f);
                        if(px>=0 && py>=0 && px<rect.width && py<rect.height)
                        {
                            int k=(rect.y+py)*font.atlasWidth+rect.x+px;
                            int a=Math.Max(pixels[k].a,pixels[k+1].a);
                            color=Color.Lerp(color,ink,a/255f);
                            if(a>127)inkCount++;
                        }
                    }
                }
                color.a=1;
                data[y*width+x]=color;
            }
            if(inkCount<320 || inkCount>7500)throw new InvalidOperationException("Invalid font raster");
            var cap=new Texture2D(width,height,TextureFormat.RGBA32,true);
            cap.name="OstraCN "+title+(down?" In":"");
            cap.hideFlags=HideFlags.HideAndDontSave;
            cap.wrapMode=TextureWrapMode.Clamp;
            cap.filterMode=FilterMode.Trilinear;
            cap.SetPixels32(data);
            cap.Apply(true,false);
            return cap;
        }
    }
}
