using System;
using System.Text.RegularExpressions;

namespace OstraCN
{
    internal static class Delivery
    {
        // WorkManager copies the [us] and [them] offsets and removes the last
        // token for both construction parts and battery replacement tasks.
        const string Feed="[us]准备向[them]运送";
        const string Haul="[us]正在把[object]搬到储物区。";
        const string ObjectTag="[object]";

        internal static bool IsFeed(string template,Interaction ia)
        {
            return ia!=null && template!=null && template.StartsWith(Feed,StringComparison.Ordinal) &&
                template.EndsWith("。",StringComparison.Ordinal) && ia.strName!=null &&
                ia.strName.StartsWith("ACTFeedItem",StringComparison.Ordinal);
        }

        static string Material(string name)
        {
            if(String.IsNullOrWhiteSpace(name) || name==ObjectTag)return "物资";
            return LogMessages.RequiredItem(name) ?? name;
        }

        // Work on the finished description. Do not write to the template, its
        // parser cache, the action, the carried item or a character's name.
        internal static void AfterFormat(string __0,object __1,ref string __result)
        {
            var ia=__1 as Interaction;
            if(ia==null || String.IsNullOrEmpty(__result))return;
            if(__0==Haul && ia.strName=="ACTHaulItem"){
                // Unlike delivery, AssignHaulZone never fills in [object].
                const string tail=ObjectTag+"搬到储物区。";
                if(!__result.EndsWith(tail,StringComparison.Ordinal))return;
                var what=ia.objThem;
                string name=what ? what.ShortName : null;
                string label=String.IsNullOrEmpty(name) ? "物品" : Material(name);
                __result=__result.Substring(0,__result.Length-tail.Length)+label+"搬到储物区。";
                return;
            }
            if(!IsFeed(__0,ia))return;
            string raw=__0.Substring(Feed.Length,__0.Length-Feed.Length-1);
            string suffix="运送"+raw+"。";
            if(!__result.EndsWith(suffix,StringComparison.Ordinal))return;
            string head=__result.Substring(0,__result.Length-suffix.Length);
            var target=ia.objThem;
            if(target && (target.HasCond("IsPlaceholder") ||
                (target.strNameShort=="Placeholder" && target.strName!=null &&
                target.strName.EndsWith("_Placeholder",StringComparison.Ordinal)))){
                int at=head.LastIndexOf("准备向",StringComparison.Ordinal);
                if(at>=0)head=head.Substring(0,at)+"准备向施工点";
            }
            __result=head+"运送"+Material(raw)+"。";
        }

        // Old saves may already contain a damaged description. The item name
        // was discarded by the old offsets and cannot be inferred from it.
        static readonly Regex Legacy=new Regex(
            @"\A(?<who>[^<>\[\]\r\n]{1,90}?)(?:(?<feed>准备把零件\[object\]送?到\[them\]。)|正在把\[object\]搬到储物区。)(?<count>[ \t]*(?:\([xX][0-9]{1,6}\))?)\z");
        internal static string DisplayHistory(string text)
        {
            if(String.IsNullOrEmpty(text) || text.Length>180 || text.IndexOf(ObjectTag,StringComparison.Ordinal)<0)return text;
            var match=Legacy.Match(text);
            if(!match.Success)return text;
            string who=match.Groups["who"].Value;
            return (who=="You" ? "你" : who)+(match.Groups["feed"].Success ?
                "准备运送零件。" : "正在把物品搬到储物区。")+match.Groups["count"].Value;
        }
    }
}
