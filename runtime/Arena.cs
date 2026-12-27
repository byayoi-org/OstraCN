using System;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;

namespace OstraCN
{
    // Only attached to combat loadouts, wave number and the final score.
    // Ship names and designations have separate handlers.
    internal sealed class Arena : ITextPreprocessor
    {
        internal static readonly Arena Instance = new Arena();
        static readonly Regex Wave = new Regex(@"\AWave [0-9]{1,10} : [0-9]{1,10}\z");
        static readonly Regex Points = new Regex(
            @"\A[+-]?(?:[0-9]{1,39}|[0-9]{1,3}(?<sep>[.,' \u00a0\u202f])[0-9]{3}(?:\k<sep>[0-9]{3}){0,11}) pts\z");
        static readonly Regex Count = new Regex(@"\A[0-9]{1,10}\z");
        static readonly string[] Joiner = {" + "};
        // Keep the three equipment lists in the same order as SelectShip.
        static readonly string[] Terms = {
            "PDCs", "Decoys", "Cladding", "Missiles", "Railguns",
            "Optical", "IR", "EM", "Lidar", "Radar"
        };
        static readonly string[] Chinese = {
            "点防御炮", "诱饵弹", "覆层", "导弹", "轨道炮",
            "光学", "红外", "电磁", "激光雷达", "雷达"
        };

        public string PreprocessText(string text)
        {
            if (Language.English) return EnglishText.Show(text);
            if (String.IsNullOrEmpty(text) || text.Length>128) return text;
            if (text=="True") return "有";
            if (text=="False") return "无";
            if (Wave.IsMatch(text)) return "波次 "+text.Substring(5);
            if (Points.IsMatch(text)) return text.Substring(0,text.Length-4)+" 分";
            if (text[0]<'0' || text[0]>'9') return text;

            string[] parts=text.Split(Joiner,StringSplitOptions.None);
            if (parts.Length>5) return text;
            var output=new StringBuilder();
            int last=-1,limit=-1;
            foreach (string part in parts)
            {
                // SelectShip inserts separators before testing for decoys,
                // cladding or railguns. Suppress only those empty slots.
                if (part.Length==0 && (last==0 || last==1 || last==3))
                {
                    last++;
                    continue;
                }
                int space=part.IndexOf(' ');
                if (space<=0) return text;
                string digits=part.Substring(0,space);
                int term=Array.IndexOf(Terms,part.Substring(space+1));
                if (term<=last || !Count.IsMatch(digits)) return text;
                if (last<0) limit=term<=2 ? 2 : term<=4 ? 4 : 9;
                if (term>limit) return text;
                if (output.Length>0) output.Append(Joiner[0]);
                output.Append(digits).Append(' ').Append(Chinese[term]);
                last=term;
            }
            return output.ToString();
        }
    }
}
