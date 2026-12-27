using System;
using System.IO;
using System.Collections.Generic;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace OstraCN
{
    // Station signs live on the albedo and light quads, not on a UI canvas.
    // Only override what is drawn by the individual Renderer. In particular,
    // Item.SetData must still see the stock texture dimensions to size its mesh.
    internal static class StationSigns
    {
        sealed class Board
        {
            internal readonly string words;
            internal readonly Color32 ink, paper;
            internal readonly int left,right;
            internal readonly bool light;
            internal Texture2D source;
            internal Texture2D[] faces=new Texture2D[4];
            internal Board(string words,uint fg,uint bg,int left=1,int right=1,bool light=false)
            {
                this.words=words;ink=Tint(fg);paper=Tint(bg);
                this.left=left;this.right=right;this.light=light;
            }
            static Color32 Tint(uint c){return new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);}
        }

        // Exact keys only. Exclude the already bilingual airlock and loading
        // decals, brands, normal maps, damage layers and general-purpose artwork.
        static readonly Dictionary<string,Board> signs=new Dictionary<string,Board>(StringComparer.Ordinal){
            {"ItmKioskSupplies02",new Board("收购废料",0xa8f2ff,0x142c38,1,2)},
            {"ItmLitKiosk02",new Board("收购废料",0x84eaff,0,1,2,true)},
            {"ItmKioskSupplies03",new Board("持证交易",0xffe6a3,0x342a20)},
            {"ItmLitKioskSupplies03",new Board("持证交易",0xffde75,0,1,1,true)},
            {"ItmKioskScrap01VORB",new Board("收购废料",0xa8f2ff,0x142c38,1,2)},
            {"ItmLitKioskScrap01VORB",new Board("收购废料",0x84eaff,0,1,2,true)},
            {"ItmKioskScrap02",new Board("收购废料",0xa8f2ff,0x142c38,1,2)},
            {"ItmKioskJobs03",new Board("零工中心",0x0b2106,0x93c93b)},
            {"ItmKioskJobs02",new Board("零工",0x0b2106,0x93c93b)},
            {"ItmKioskJobs01",new Board("职业履历",0x2a1800,0xe5ae23,1,18)},
            {"ItmKioskVote01",new Board("投票",0xf5fdff,0x204167)},
            {"ItmKioskCargo02",new Board("货物交易",0x201606,0xe7b74a,1,18)},
            {"ItmKioskFurnishings01",new Board("杂货",0x391d16,0xe9b79e,1,18)},
            {"ItmKioskHealth01",new Board("个人护理",0xfff9ef,0x972521,1,18)},
            {"ItmKioskSupplies01",new Board("物资补给",0xf5fdff,0x264972,1,18)}
        };
        static TMP_FontAsset face;
        static Color32[] atlas;
        static ManualLogSource log;
        internal static void Install(ManualLogSource logger)
        {
            log=logger;
            try{
                new Harmony("local.ostracn.station-signs").Patch(
                    AccessTools.DeclaredMethod(typeof(DataHandler),"GetMaterial"),
                    postfix:new HarmonyMethod(typeof(StationSigns),"Bind"));
            }catch(Exception e){log.LogError("Station signs unavailable: "+e);}
        }

        static bool Vanilla(string key)
        {
            string file=Path.Combine("images",key+".png");
            foreach(string root in DataHandler.aModPaths){
                var path=Path.Combine(root,file);
                if(File.Exists(path))
                    return String.Equals(Path.GetFullPath(path),Path.GetFullPath(Path.Combine(Application.streamingAssetsPath,file)),StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        static void Bind(Renderer __0,string __1,Material __result)
        {
            Board b;
            if(__1==null || !signs.TryGetValue(__1,out b) || !__0 || !__result)return;
            try{
                var src=__result.GetTexture("_MainTex") as Texture2D;
                if(!src || src.name!=__1+".png" || !src.isReadable ||
                    !((src.width==80 && src.height==16) || (src.width==32 && src.height==32)))return;
                if(b.source!=src){
                    if(!Vanilla(__1))return;
                    foreach(var old in b.faces)if(old)UnityEngine.Object.Destroy(old);
                    Array.Clear(b.faces,0,b.faces.Length);
                    b.source=src;
                }
                var view=__0.GetComponent<StationSignView>();
                if(!view)view=__0.gameObject.AddComponent<StationSignView>();
                view.Bind(__0,__result,__1);
            }catch(Exception e){log.LogWarning("Station sign "+__1+": "+e);}
        }

        static void LoadFace()
        {
            if(face && atlas!=null)return;
            string dir=Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            string file=Path.Combine(dir,"msyhbd.ttc");
            if(!File.Exists(file))file=Path.Combine(dir,"msyh.ttc");
            face=TMP_FontAsset.CreateFontAsset(file,0,35,2,GlyphRenderMode.SMOOTH,512,512);
            var chars=new HashSet<char>();
            foreach(var b in signs.Values)foreach(char c in b.words)chars.Add(c);
            string missing;
            if(!face || !face.TryAddCharacters(new string(new List<char>(chars).ToArray()),out missing,false))
                throw new InvalidOperationException("Missing signage glyphs");
            face.hideFlags=HideFlags.HideAndDontSave;
            atlas=face.atlasTexture.GetPixels32();
        }

        // Render the station's own colours and border around live Chinese type.
        // Work in texture coordinates, accounting for rotation of the actual
        // kiosk, so sideways plates read top to bottom and inverted plates upright.
        internal static Texture2D Label(string key,int turn)
        {
            var b=signs[key];
            if(b.faces[turn])return b.faces[turn];
            LoadFace();
            var src=b.source;
            const int scale=3;
            int w=src.width*scale,h=src.height*scale;
            var original=src.GetPixels32();
            var pixels=new Color32[w*h];
            int lo=scale*b.left,hi=w-scale*b.right;
            if(!b.light)for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                Color32 pixel=original[(y/scale)*src.width+x/scale];
                if(x>=lo && x<hi){
                    byte alpha=pixel.a;
                    int shade=5-(10*y/h)+((x/scale+7*(y/scale))%3-1);
                    if(y<scale || y>=h-scale)shade-=25;
                    pixel=b.paper;pixel.a=alpha;
                    int depth=(y<scale || y>=h-scale)?2:1;
                    pixel.r=(byte)Mathf.Clamp((pixel.r+shade)/depth,0,255);
                    pixel.g=(byte)Mathf.Clamp((pixel.g+shade)/depth,0,255);
                    pixel.b=(byte)Mathf.Clamp((pixel.b+shade)/depth,0,255);
                }
                pixels[y*w+x]=pixel;
            }
            int n=b.words.Length;
            int step=Math.Min(44,(hi-lo-3)/n);
            int direction=(turn==1 || turn==2)?-1:1;
            for(int j=0;j<n;j++){
                var rect=face.characterLookupTable[b.words[j]].glyph.glyphRect;
                int cx=(lo+hi)/2+direction*((2*j+1-n)*step)/2,cy=h/2;
                for(int v=0;v<rect.height;v++)for(int u=0;u<rect.width;u++){
                    int dx=u-rect.width/2,dy=v-rect.height/2;
                    int x=cx+(turn==0?dx:turn==1?dy:turn==2?-dx:-dy);
                    int y=cy+(turn==0?dy:turn==1?-dx:turn==2?-dy:dx);
                    if(x<lo||x>=hi||y<2||y>=h-2)throw new InvalidOperationException("Sign letter bounds "+key);
                    byte a=atlas[(rect.y+v)*face.atlasTexture.width+rect.x+u].a;
                    if(a==0)continue;
                    if(b.light){
                        var c=b.ink;c.a=a; pixels[y*w+x]=c;
                    }else pixels[y*w+x]=Color32.Lerp(pixels[y*w+x],b.ink,a/255f);
                }
            }
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false);
            t.name="OstraCN "+key+" "+turn;t.hideFlags=HideFlags.HideAndDontSave;
            t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
            t.SetPixels32(pixels);t.Apply(false,false);
            b.faces[turn]=t;
            return t;
        }
        internal static void Warning(Exception e){log.LogWarning("Station sign rendering: "+e);}
    }

    internal sealed class StationSignView:MonoBehaviour
    {
        static readonly int main=Shader.PropertyToID("_MainTex");
        Renderer target;
        Material stock;
        Texture previous;
        string key;
        MaterialPropertyBlock block;
        internal void Bind(Renderer renderer,Material material,string name)
        {
            target=renderer;stock=material;key=name;enabled=true;
        }
        void LateUpdate(){ApplyLanguage();}
        internal void ApplyLanguage()
        {
            if(!target || (Language.English ? !previous : !target.enabled))return;
            try{
                if(block==null)block=new MaterialPropertyBlock();
                target.GetPropertyBlock(block);
                var current=block.GetTexture(main);
                if(target.sharedMaterial!=stock){
                    if(current && current==previous && target.sharedMaterial){
                        var tex=target.sharedMaterial.GetTexture(main);
                        if(tex){block.SetTexture(main,tex);target.SetPropertyBlock(block);}
                    }
                    enabled=false;return;
                }
                if(Language.English){
                    // Restore this renderer's original texture only if our
                    // label is still installed. Preserve other block entries.
                    if(current==previous && stock){
                        var original=stock.GetTexture(main);
                        if(original){block.SetTexture(main,original);target.SetPropertyBlock(block);}
                    }
                    previous=null;
                    return;
                }
                if(current && current!=previous && current!=stock.GetTexture(main))return;
                int turn=Mathf.RoundToInt(target.transform.eulerAngles.z/90f)&3;
                var face=StationSigns.Label(key,turn);
                if(current!=face){
                    block.SetTexture(main,face);
                    target.SetPropertyBlock(block);
                }
                previous=face;
            }catch(Exception e){enabled=false;StationSigns.Warning(e);}
        }
    }
}
