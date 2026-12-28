using System;
using System.Text.RegularExpressions;
using TMPro;

namespace OstraCN
{
    // CondElement appends a single GUIStatus sprite to a condition name.
    // GUICondRuleStat and GUICondRuleStat2 draw the sprite in a separate field.
    internal sealed class Status : ITextPreprocessor
    {
        internal static readonly Status Instance = new Status();
        internal static readonly Status Tooltip = new Status();
        static readonly Regex Arrow = new Regex(
            @"<sprite=""FontSprites"" index=[23] color=""#[0-9a-fA-F]{8}"">\z");

        static string Condition(string text)
        {
            // The only condition named Broken is DcWoundBlunt04. Elsewhere
            // Broken describes equipment, so this reading stays in this view.
            if (text=="Broken") return "骨折";
            string zh;
            if (DisplayIds.StatusField(text,out zh) || Table.ContactStatus.TryGetValue(text,out zh)) return zh;
            if ((Table.Conditions.Contains(text) || text=="PDA Cartridge") &&
                Table.Labels.TryGetValue(text,out zh)) return zh;
            return null;
        }

        // The crew bar's combined indicator is always satiety / nutrition.
        // GUITooltip2 also handles ordinary item titles and unrelated headings.
        static string Pair(string text)
        {
            if (text=="Satiety / Nourishment") return "饱腹度 / 营养";
            int split=text.IndexOf(" / ",StringComparison.Ordinal);
            if (split<=0) return null;
            string left=text.Substring(0,split), right=text.Substring(split+3);
            switch (left)
            {
                case "Hungry": case "Sated": case "Stuffed": case "Sick Stomach":
                    left=Condition(left); break;
                case "Unknown": case "未知": left="未知"; break;
                default: return null;
            }
            switch (right)
            {
                case "Well-fed": case "Sustained": case "Malnourished": case "Wasting": case "Starved":
                    right=Condition(right); break;
                case "Unknown": case "未知": right="未知"; break;
                default: return null;
            }
            return left!=null && right!=null ? left+" / "+right : null;
        }

        public string PreprocessText(string text)
        {
            if (Language.English) return EnglishText.Show(text);
            if (String.IsNullOrEmpty(text) || text.Length>512) return text;
            if (this==Tooltip) return Pair(text) ?? Labels.Instance.PreprocessText(text);
            if (text.EndsWith(": ?",StringComparison.Ordinal))
            {
                string unknown=Condition(text.Substring(0,text.Length-3));
                return unknown==null ? text : unknown+"：？";
            }
            if (text[text.Length-1]=='>')
            {
                Match arrow=Arrow.Match(text);
                if (!arrow.Success || arrow.Index==0) return text;
                string title=Condition(text.Substring(0,arrow.Index));
                return title==null ? text : title+arrow.Value;
            }
            return Condition(text) ?? text;
        }
    }
}
