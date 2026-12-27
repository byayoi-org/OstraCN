using System;

namespace OstraCN
{
    // These names belong to Rename.strName on shipped docking and transit
    // components. Keep raw names, dock IDs and editable fields unchanged.
    internal static class GateNames
    {
        internal static string Label(string name)
        {
            if(String.IsNullOrEmpty(name) || name.Length>20)return name;
            switch(name){
                case "Gate A Airlock":return "A 号气闸";
                case "Gate B Airlock":return "B 号气闸";
                case "Gate C Airlock":return "C 号气闸";
                case "Gate A1":case "Gate B1":case "Gate B2":
                case "Gate D-1":case "Gate D-2":case "Gate D-3":
                case "Gate D-4":case "Gate D-5":return name.Substring(5)+" 号登船口";
                case "Primary Airlock":return "主气闸舱";
                case "Primary Port":return "主对接口";
                case "Maintainance Port":case "Maintenance Port":return "检修对接口";
                case "East Cargo Lock":return "东侧货运气闸";
                case "West Cargo Lock":return "西侧货运气闸";
                case "GS Lock":return "GS 气闸";
                case "Transit Entry":return "交通站入口";
                case "Launch Pad A":case "Launch Pad B":case "Launch Pad C":return name.Substring(11)+" 号发射台";
                case "Aux A":case "Aux B":return "辅助对接口 "+name.Substring(4);
                default:return name;
            }
        }

        // Unqualified names such as "Main" and "East" may be user labels.
        // Only expand them on the port menu when accompanied by a dock ID.
        static string Row(string name)
        {
            switch(name){
                case "Main":case "Primary":return "主对接口";
                case "Inner":return "内侧对接口";
                case "West":return "西侧对接口";
                case "East":return "东侧对接口";
                case "South":return "南侧对接口";
                default:return Label(name);
            }
        }

        // MFDComms appends the first three characters of the dock UUID.
        // Keep both that suffix and the left/right selector exactly as drawn.
        internal static string Panel(string text)
        {
            if(String.IsNullOrEmpty(text) || text.Length>100)return text;
            int a=0,b=text.Length;
            while(a<b && text[a]==' ')a++;
            if(a<b && text[a]=='<')a++;
            while(b>a && text[b-1]==' ')b--;
            if(b>a && text[b-1]=='>')b--;
            while(a<b && text[a]==' ')a++;
            while(b>a && text[b-1]==' ')b--;
            if(a>=b)return text;
            string key=text.Substring(a,b-a);
            const string caption="当前对接口：";
            if(key.StartsWith(caption,StringComparison.Ordinal)){
                a+=caption.Length;
                while(a<b && text[a]==' ')a++;
                key=text.Substring(a,b-a);
            }
            // The current-port caption puts the ID first. The stock getter
            // shortens names over fifteen letters to twelve plus ellipsis.
            bool prefix=key.Length>=5 && key[3]==' ' && Hex(key,0);
            bool suffix=key.Length>=5 && key[key.Length-4]==' ' && Hex(key,key.Length-3);
            if(prefix){a+=4;key=key.Substring(4);}
            else if(suffix)key=key.Substring(0,key.Length-4).TrimEnd(' ');
            string zh=prefix || suffix?Row(key):Label(key);
            if(prefix && key=="Maintainance...")zh="检修对接口";
            if(suffix && key=="Primary Dock ID:")zh="主对接口编号：";
            if(suffix && key=="Aux Dock ID:")zh="辅助对接口编号：";
            if(key==zh)return text;
            return text.Substring(0,a)+zh+text.Substring(a+key.Length);
        }
        static bool Hex(string key,int start)
        {
            for(int i=start;i<start+3;i++){
                char c=key[i];
                if(!(c>='0' && c<='9' || c>='A' && c<='F' || c>='a' && c<='f'))return false;
            }
            return true;
        }
    }
}
