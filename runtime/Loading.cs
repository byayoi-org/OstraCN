using System;
using TMPro;

namespace OstraCN
{
    internal sealed class Loading : ITextPreprocessor
    {
        internal static readonly Loading Instance=new Loading();
        static readonly string[] Prefixes={"Spawning Station: ","Spawning Ship: ","Finished reading "};

        public string PreprocessText(string text)
        {
            if (Language.English) return EnglishText.Show(text);
            if (String.IsNullOrEmpty(text) || text.Length>512) return text;
            if (text=="Loading...")return "正在加载…";
            string translated;
            if (Table.Loading.TryGetValue(text,out translated)) return translated;
            foreach (string prefix in Prefixes)
                if (text.StartsWith(prefix,StringComparison.Ordinal))
                    return Table.Loading[prefix]+text.Substring(prefix.Length);
            return text;
        }
    }
}
