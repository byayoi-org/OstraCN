using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using HarmonyLib;

namespace OstraCN
{
    internal static class EnglishText
    {
        // Loading this table is unnecessary unless the player chooses English.
        sealed class ReferenceComparer : IEqualityComparer<string>
        {
            public bool Equals(string a,string b) { return ReferenceEquals(a,b); }
            public int GetHashCode(string s) { return RuntimeHelpers.GetHashCode(s); }
        }

        static class Original
        {
            internal static readonly Dictionary<string,string> Pairs = new Dictionary<string,string>(StringComparer.Ordinal);
            internal static readonly Dictionary<string,string> Variants = new Dictionary<string,string>(StringComparer.Ordinal);
            static readonly List<string[]> Ambiguous = new List<string[]>();
            static readonly Dictionary<string,string> ByReference = new Dictionary<string,string>(new ReferenceComparer());
            static object bound;
            internal static readonly MethodInfo Prepare = AccessTools.Method(typeof(DataHandler),
                "PrepareInflectedString",new[]{typeof(object),typeof(string)});

            static Original()
            {
                using (var input = new MemoryStream(Convert.FromBase64String(Table.EnglishPairs())))
                using (var stream = new DeflateStream(input, CompressionMode.Decompress))
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    foreach (string row in reader.ReadToEnd().Split('\x1e'))
                    {
                        string[] a = row.Split('\x1f');
                        if (a[0].Length == 0) Pairs[a[1]] = a[2];
                        else
                        {
                            string[] owner = a[0].Split('\t');
                            if (owner[0] == "dictInteractions") Variants[owner[1] + "\x1f" + a[1]] = a[2];
                            Ambiguous.Add(new[]{owner[0],owner[1],owner[2],a[1],a[2]});
                        }
                    }
                }
            }
            // Json records retain their own string objects. A copied or
            // decorated label falls back to a complete-field match.
            internal static bool Find(string source, out string en)
            {
                if (!Pairs.TryGetValue(source,out en)) return false;
                if (DataHandler.bLoaded && !ReferenceEquals(bound,DataHandler.dictInteractions))
                {
                    bound = DataHandler.dictInteractions;
                    ByReference.Clear();
                    foreach (var a in Ambiguous)
                    {
                        var table = typeof(DataHandler).GetField(a[0],BindingFlags.Public | BindingFlags.Static);
                        var rows = table == null ? null : table.GetValue(null) as IDictionary;
                        if (rows == null) continue;
                        object value = rows[a[1]];
                        if (value == null) continue;
                        if (a[2].Length != 0)
                        {
                            var property = value.GetType().GetProperty(a[2]);
                            if (property == null || property.PropertyType != typeof(string)) continue;
                            value = property.GetValue(value,null);
                        }
                        var text = value as string;
                        if (text == a[3]) ByReference[text] = a[4];
                    }
                }
                string exact;
                if (ByReference.TryGetValue(source,out exact)) en = exact;
                return true;
            }
        }

        static bool ContainsChinese(string text)
        {
            if (text != null)
                foreach (char c in text) if (c >= '\u3400' && c <= '\u9fff') return true;
            return false;
        }

        // Match complete authored fields or whole lines inside formatting.
        // Substring replacement could turn a character or ship name into a label.
        static string Line(string text)
        {
            string en;
            if (Original.Find(text, out en)) return en;
            int left = 0, right = text.Length;
            while (left < right)
            {
                if (Char.IsWhiteSpace(text[left])) { left++; continue; }
                if (text[left] != '<') break;
                int end = text.IndexOf('>', left);
                if (end < 0 || end >= right) break;
                left = end + 1;
            }
            while (right > left)
            {
                if (Char.IsWhiteSpace(text[right-1])) { right--; continue; }
                if (text[right-1] != '>') break;
                int start = text.LastIndexOf('<', right-1);
                if (start < left) break;
                right = start;
            }
            if (right <= left || (left == 0 && right == text.Length)) return text;
            return Original.Pairs.TryGetValue(text.Substring(left, right-left), out en)
                ? text.Substring(0,left) + en + text.Substring(right) : text;
        }

        internal static string Show(string text)
        {
            if (!ContainsChinese(text)) return text;
            string result = Line(text);
            if (result != text || text.IndexOf('\n') < 0) return result;
            string[] lines = text.Split('\n');
            for (int i=0; i<lines.Length; i++) lines[i] = Line(lines[i]);
            return String.Join("\n",lines);
        }

        // Let the original grammar engine expand the English subject, verb
        // and pronoun tokens. Never change the interaction template in place.
        internal static void BeforeFormat(ref string __0, object __1)
        {
            if (!Language.English || !ContainsChinese(__0)) return;
            var ia = __1 as Interaction;
            string en;
            if (ia == null || Original.Variants.Count == 0 ||
                !Original.Variants.TryGetValue(ia.strName + "\x1f" + __0, out en))
            {
                if (!Original.Find(__0, out en))
                {
                    if (!Delivery.IsFeed(__0,ia)) return;
                    const string prefix = "[us]准备向[them]运送";
                    en = "[us] [is] going to deliver parts to [them]: " +
                        __0.Substring(prefix.Length,__0.Length-prefix.Length-1);
                }
            }
            if (GrammarUtils.inflectedStrings == null) return;
            if (!GrammarUtils.inflectedStrings.ContainsKey(en))
            {
                if (Original.Prepare == null) return;
                try { Original.Prepare.Invoke(null,new object[]{null,en}); }
                catch (Exception) { return; }
            }
            if (GrammarUtils.inflectedStrings.ContainsKey(en)) __0 = en;
        }
    }
}
