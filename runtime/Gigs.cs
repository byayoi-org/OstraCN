using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;

namespace OstraCN
{
    // Only attached to the job terminal and the two PDA gig views.
    internal sealed class Gigs : ITextPreprocessor
    {
        internal static readonly Gigs Instance = new Gigs();
        static readonly string[] Lockers = {
            "<b>取货柜： </b>", "<b>交货柜： </b>", "<b>交货地点： </b>",
            "<b>Pick-up Locker: </b>", "<b>Drop-off Locker: </b>", "<b>Drop-Off Location: </b>"
        };
        static readonly string[] Details = { "<b>零工： </b>", "<b>Gig: </b>" };
        static readonly string[] Location = { "<b>位置： </b>", "<b>Location: </b>" };
        static readonly string[] Items = { "<b>物品： </b>", "<b>Items: </b>" };
        // GUIJobs.GetShipName prefixes ordinary ships with the localized article.
        // Only translate unprefixed, known station names, leaving ranges intact.
        static readonly Regex Italics = new Regex(@"(?<!the )(?<!飞船 )<i>([^<>\r\n]{1,160})</i>");
        const string MissingZh = "<align=\"center\">无法交差： 储物柜内缺少以下物品：";
        const string MissingEn = "<align=\"center\">Cannot Turn-In: Locker is missing following items:";
        static readonly Regex MissingItem = new Regex(@"^\{([^{}\r\n]+)\}( x[0-9]{1,6})?$");
        static readonly Dictionary<string,string> Requirements = new Dictionary<string,string>(StringComparer.Ordinal);

        // CondTrigger.get_RulesInfo retains English conjunctions even with the
        // native Chinese simple conditions. Restrict these phrases to the exact
        // delivery checks in jobitems.json, not all condition or tooltip text.
        static Gigs()
        {
            Rule("Is Bismertnaya, Container, and Brittle.", "Is 不朽, 容器, and 易碎.", "“不朽”易碎酒瓶");
            Rule("Is Bismertnaya, and Liquor.", "Is 不朽, and 烈酒.", "“不朽”烈酒");
            Rule("Is AI Cargo. Is NOT Installed, Off, and Damaged.", "Is AI 货物. Is NOT 已安装, 已关闭, and 损坏.",
                "AI 货物（未安装、已开机且完好）");
            Rule("Is Ubiq, Handheld, Hacked, and Telecom Relay.", "Is Ubiq, 手持式, 遭到入侵, and 通信中继器.",
                "已遭入侵的手持式 Ubiq 通信中继器");
            Rule("Is PowerBox. Is NOT Installed, and Damaged.", "Is PowerBox. Is NOT 已安装, and 损坏.", "配电箱（未安装且完好）");
            Rule("Is Structure Cutter, Handheld, Soldering Tool, Welding Tool, and Wire Cutter.",
                "Is 结构切割器, 手持式, 锡焊工具, 焊接工具, and 剪线钳.", "手持式结构切割器（可锡焊、焊接和剪线）");
            Rule("Is RCS Regulator, and Miura. Is NOT Installed, and Damaged.",
                "Is 姿控调节器, and 三浦. Is NOT 已安装, and 损坏.", "三浦姿控调节器（未安装且完好）");
            Rule("Is Mariner's Curse, and Jumpsuit.", "Is 水手的诅咒, and 连体服.", "带有“水手的诅咒”的连体服");
            Rule("Is Hull Patch.", "Is 船体补片.", "船体补片");
            Rule("Is Screen.", "Is 屏幕.", "屏幕");
            Rule("Is NOT Dirty. Is Scrap, Absorbent, Flexible, and Sheet. Is NOT Dirty.",
                "Is NOT 肮脏. Is 废料, 可吸水, 柔韧, and 板片. Is NOT 肮脏.", "干净的片状废料（柔韧、吸水）");
            Rule("Is Power Switch. Is NOT Installed, and Damaged.", "Is 电源开关. Is NOT 已安装, and 损坏.",
                "电源开关（未安装且完好）");
            Rule("Is OKLG Salvage License, and Used.", "Is OKLG 回收许可证, and 用过的.", "用过的 OKLG 回收许可证");
        }

        static void Rule(string en, string mixed, string zh)
        {
            Requirements.Add(en,zh);
            Requirements.Add(mixed,zh);
        }

        static int Prefix(string row, string[] choices)
        {
            foreach (string key in choices)
                if (row.StartsWith(key,StringComparison.Ordinal)) return key.Length;
            return 0;
        }

        static string Station(Match match)
        {
            string name;
            return Table.Stations.TryGetValue(match.Groups[1].Value,out name) ? "<i>"+name+"</i>" : match.Value;
        }

        static string Missing(string[] rows, string newline)
        {
            if (rows.Length<3 || rows[rows.Length-1]!="</align>") return null;
            rows[0]=MissingZh;
            for (int i=1;i<rows.Length-1;i++)
            {
                Match part=MissingItem.Match(rows[i]);
                string item;
                if (!part.Success || !Requirements.TryGetValue(part.Groups[1].Value,out item)) return null;
                rows[i]="{"+item+"}"+part.Groups[2].Value;
            }
            return String.Join(newline,rows);
        }

        public string PreprocessText(string text)
        {
            if (Language.English) return EnglishText.Show(text);
            if (String.IsNullOrEmpty(text) || text.Length>8192 || text[0]!='<')
                return Labels.Instance.PreprocessText(text);
            string newline=text.Contains("\r\n") ? "\r\n" : "\n";
            string[] rows=text.Split(new[]{newline},StringSplitOptions.None);
            if (rows[0]==MissingZh || rows[0]==MissingEn)
                return Missing(rows,newline) ?? Labels.Instance.PreprocessText(text);

            bool body=false, handled=false;
            for (int i=0;i<rows.Length;i++)
            {
                string row=rows[i], zh;
                int offset=Prefix(row,Lockers);
                if (offset>0)
                {
                    handled=true;
                    if (Table.Stations.TryGetValue(row.Substring(offset),out zh))
                        rows[i]=row.Substring(0,offset)+zh;
                    continue;
                }
                offset=Prefix(row,Items);
                if (offset>0)
                {
                    handled=true;
                    string item=row.Substring(offset);
                    if (Table.Items.Contains(item) && Table.Labels.TryGetValue(item,out zh))
                        rows[i]=row.Substring(0,offset)+zh;
                    continue;
                }
                if (Prefix(row,Details)>0) body=true;
                if (body || Prefix(row,Location)>0)
                {
                    handled=true;
                    rows[i]=Italics.Replace(row,Station);
                }
            }
            return handled ? String.Join(newline,rows) : Labels.Instance.PreprocessText(text);
        }
    }
}
