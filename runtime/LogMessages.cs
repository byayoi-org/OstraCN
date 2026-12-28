using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace OstraCN
{
    // The work list uses its own status field, separate from the message log.
    // Never pass the crew name through the general-purpose item dictionary.
    internal sealed class TaskStatus : TMPro.ITextPreprocessor
    {
        internal static readonly TaskStatus Instance=new TaskStatus();
        public string PreprocessText(string text)
        {
            if (Language.English) return EnglishText.Show(text);
            if(String.IsNullOrEmpty(text) || text.Length>8192)return text;
            const string claimed="Claimed by ", attempted="Last attempt by ";
            if(text=="Unclaimed")return "无人接手";
            if(text=="Claimed (batch)")return "已批量接手";
            if(text.StartsWith(claimed,StringComparison.Ordinal) && text.Length>claimed.Length)
                return "执行人："+text.Substring(claimed.Length);
            if(text.StartsWith(attempted,StringComparison.Ordinal) && text.Length>attempted.Length){
                int at=text.IndexOf('\n');
                return "上次尝试："+(at<0?text.Substring(attempted.Length):
                    text.Substring(attempted.Length,at-attempted.Length+1)+LogMessages.Display(text.Substring(at+1)));
            }
            return DisplayIds.Job(text) ?? LogMessages.Display(text);
        }
    }

    // These messages are assembled at runtime from personal names, raw
    // inventory strings and ObjectiveDescComplete. Never edit the stored log.
    internal static partial class LogMessages
    {
        static readonly Regex Tags=new Regex(
            @"</?(?:sprite|link|align|alpha|color|size|b|i|u|s|mark|font|voffset|space|nobr)\b[^<>\r\n]{0,256}>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex Objective=new Regex(
            @"\A[ \t]*(?:Objective Complete|目标达成)[:：][ \t]*",RegexOptions.CultureInvariant);
        static readonly Regex Change=new Regex(@"[ \t]+(gains|loses|gain|lose|gives|takes|give|take)[ \t]+");
        internal const string HaulFailure=" could not find a zone with matching category or free space for ";
        const string QueueHaul="Items required first. Adding tasks now.";
        static readonly Regex TaskReason=new Regex(
            @"(?<!\S)(?:(?<queue>"+Regex.Escape(QueueHaul)+@")|Missing item(?: x(?<n>[0-9]{1,6}))?: |(?<short>Item present but, (?:(?<n>[0-9]{1,6}) x )?Not Enough: ))");
        static readonly Regex Count=new Regex(
            @"\A(?:([0-9]{1,6} *[xX×] +)(.+)|(.+?)(?: *\([xX][0-9]{1,6}\)| +[xX×] *[0-9]{1,6}))\z");
        static readonly Regex Repeated=new Regex(@"[ \t]*\([xX][0-9]{1,6}\)[ \t\r]*\z");
        // ERROR_STUNNED comes from the localized strings table. The following
        // CondTrigger reason and optional Interaction.FailReasons roles do not.
        static readonly Regex Reason=new Regex(
            @"(?:(?<move>[ \t]*(?:目前无法移动。|is unable to move right now\.)[ \t]*)|(?<role>We are|Target is|Room is|3rd party is) |(?<!\S))(?<kind>Forbidden|Lacking):[ \t]+");
        static readonly char[] Separators={',','，','、'};
        static readonly HashSet<string> ChineseNames=ItemNames();
        static readonly HashSet<string> ConditionTitles=new HashSet<string>(Table.ConditionDisplayById.Values,StringComparer.Ordinal);

        // Ship.BreakIn and the range check use an actor, Powered uses an item.
        // Only the latter is allowed to look up and change the subject.
        static readonly string[][] ActorEvents={
            new[]{" is suddenly more aware of their own meat and bone.","突然清晰地感觉到了自己的血肉和骨骼。"},
            new[]{" has a meaty lump in their throat.","感觉喉咙里像是卡了块肉。"},
            new[]{" feels like a meaty smell lingers.","总觉得空气里还飘着一股肉味。"},
            new[]{" is craving something meaty.","突然很想吃点肉。"},
            new[]{" out of range.","已超出范围。"}
        };
        static readonly string[][] DeviceEvents={
            new[]{" is low on power.","电量不足。"},
            new[]{" powers off.","已关机。"},
            new[]{" no longer has power!","已断电！"}
        };
        static readonly string[][] Membership={
            new[]{" is now a member of ","加入了","。"},
            new[]{" remains a member of ","仍是","的成员。"},
            new[]{" no longer a member of ","离开了","。"}
        };
        const string RemoteScan="Remote ship scan activity detected.";
        const string AuthorityScan=" Local Authority ship scan activity detected.";
        const string Firmware="PDA Firmware update, resetting preset to default!";

        static HashSet<string> ItemNames()
        {
            var values=new HashSet<string>(StringComparer.Ordinal);
            foreach(string item in Table.Items) {
                string name;
                if(Table.Labels.TryGetValue(item,out name)) values.Add(name);
            }
            values.UnionWith(Table.FallbackNames.Values);
            values.UnionWith(Table.ItemIds.Values);
            return values;
        }

        // Visible character offsets exclude TMP controls. Keep tags, links,
        // repeat counters, sprite IDs and player names exactly where they were.
        sealed class Line
        {
            internal readonly string Plain;
            readonly string raw;
            internal bool Styled { get {return offsets!=null;} }
            readonly int[] offsets;
            readonly string[] edits;

            internal Line(string text)
            {
                raw=text;
                if(text.IndexOf('<')<0) Plain=text;
                else {
                    offsets=new int[text.Length];
                    var plain=new StringBuilder(text.Length);
                    int p=0;
                    foreach(Match tag in Tags.Matches(text)) {
                        while(p<tag.Index) { offsets[plain.Length]=p; plain.Append(text[p++]); }
                        p+=tag.Length;
                    }
                    while(p<text.Length) { offsets[plain.Length]=p; plain.Append(text[p++]); }
                    Plain=plain.ToString();
                }
                edits=new string[Plain.Length];
            }

            internal void Set(int start,int end,string value)
            {
                // Anchor a translated verb at the word, inside its original styling.
                int at=start;
                while(at+1<end && Char.IsWhiteSpace(Plain[at])) at++;
                for(int i=start;i<end;i++) edits[i]=i==at ? value : "";
            }

            internal string Result()
            {
                var output=new StringBuilder(raw.Length);
                int next=0;
                for(int i=0;i<edits.Length;i++) if(edits[i]!=null) {
                    int at=offsets==null ? i : offsets[i];
                    output.Append(raw,next,at-next);
                    output.Append(edits[i]);
                    next=at+1;
                }
                return output.Append(raw,next,raw.Length-next).ToString();
            }
        }

        static bool Name(string key,out string zh)
        {
            if(Labels.TryItem(key,out zh)) return true;
            zh=key;
            return ChineseNames.Contains(key);
        }

        static bool EventCandidate(string text)
        {
            return text.Contains(" member of ") || text.Contains(" meat") || text.Contains(" power") ||
                text.Contains(" out of range.") || text.Contains("ship scan activity detected.") ||
                text.Contains(Firmware);
        }

        static bool EventSubject(string subject)
        {
            return subject.Length>0 && subject.Length<=128 && subject==subject.Trim() &&
                subject.IndexOfAny(new[]{'。','！','？','!','?','<','>','\r','\n'})<0 &&
                !subject.Contains(". ") && !subject.Contains(" member of ");
        }

        // Require the entire event (except for the engine repeat counter).
        // Keep owner, item and organization spans separate for links and color.
        static bool EventMessage(Line line,int end)
        {
            string text=line.Plain.Substring(0,end);
            if(text==RemoteScan || text==Firmware){
                line.Set(0,end,text==RemoteScan?"侦测到远程飞船扫描。":"PDA 固件已更新，预设已恢复默认值。");
                return true;
            }
            if(text.EndsWith(AuthorityScan,StringComparison.Ordinal)){
                int pos=end-AuthorityScan.Length;
                string id=text.Substring(0,pos);
                if(!Regex.IsMatch(id,@"\A[A-Z][A-Z0-9_-]{1,23}\z"))return false;
                line.Set(0,pos,"检测到 "+id);
                line.Set(pos,end," 当局正在扫描飞船。");
                return true;
            }
            if(text.Contains(" member of ") && text.EndsWith(".",StringComparison.Ordinal)){
                foreach(string[] pair in Membership){
                    int at=text.IndexOf(pair[0],StringComparison.Ordinal);
                    if(at<=0 || !EventSubject(text.Substring(0,at)))continue;
                    int start=at+pair[0].Length;
                    string faction=text.Substring(start,end-1-start), zh;
                    if(Table.Factions.TryGetValue(faction,out zh))line.Set(start,end-1,zh);
                    else if(!Table.Factions.ContainsValue(faction))return false;
                    line.Set(at,start,pair[1]);
                    line.Set(end-1,end,pair[2]);
                    return true;
                }
            }
            bool device=text.EndsWith(" power.",StringComparison.Ordinal) || text.EndsWith(" power!",StringComparison.Ordinal)
                || text.EndsWith(" powers off.",StringComparison.Ordinal);
            foreach(string[] pair in device?DeviceEvents:ActorEvents){
                if(!text.EndsWith(pair[0],StringComparison.Ordinal))continue;
                int at=end-pair[0].Length;
                string subject=text.Substring(0,at), zh;
                if(!EventSubject(subject))return false;
                if(device && Name(subject,out zh))line.Set(0,at,zh);
                line.Set(at,end,pair[1]);
                return true;
            }
            return false;
        }

        static bool Item(Line line,int start,int end)
        {
            string key=line.Plain.Substring(start,end-start), zh;
            // "4x Switch" is one item. Only split quantities after an exact miss.
            if(!Name(key,out zh)) {
                Match count=Count.Match(key);
                if(!count.Success) return false;
                Group body=count.Groups[2].Success ? count.Groups[2] : count.Groups[3];
                if(!Name(body.Value,out zh)) return false;
                start+=body.Index;
                end=start+body.Length;
            }
            line.Set(start,end,zh);
            return true;
        }

        static bool Inventory(Line line,int start,int end)
        {
            // Check longest complete names first. Commas and Chinese list marks
            // can be part of a single name such as Air Pump (Damaged, Loose).
            string text=line.Plain;
            while(start<end) {
                int stop=Math.Min(start+128,end);
                if(stop<end) stop=text.LastIndexOfAny(Separators,stop,stop-start+1);
                while(stop>start && !Item(line,start,stop))
                    stop=text.LastIndexOfAny(Separators,stop-1,stop-start);
                if(stop<=start) return false;
                if(stop==end) return true;
                start=stop+1;
                while(start<end && (text[start]==' ' || text[start]=='\t')) start++;
                line.Set(stop,start,"、");
            }
            return false;
        }

        internal static string ItemList(string text)
        {
            if(String.IsNullOrEmpty(text) || text.Length>4096)return null;
            var line=new Line(text);
            return Inventory(line,0,line.Plain.Length)?line.Result():null;
        }

        // ACTFeedItem either receives an item name or the same CondTrigger
        // rules as the missing-item reason. Preserve custom string values.
        internal static string RequiredItem(string name)
        {
            string list=ItemList(name);
            if(list!=null || String.IsNullOrEmpty(name) || name.Length>1024 ||
               !name.StartsWith("Is ",StringComparison.Ordinal) || !name.EndsWith(".",StringComparison.Ordinal))return list;
            string[] clauses=Choices.SplitClauses(name);
            string item=null;
            var exclude=new List<string>();
            foreach(string clause in clauses){
                if(!clause.StartsWith("Is ",StringComparison.Ordinal))return null;
                bool forbid=clause.StartsWith("Is NOT ",StringComparison.Ordinal);
                string value=clause.Substring(forbid?7:3);
                string[] parts=value.Split(new[]{", and ",", or ",", "},StringSplitOptions.None);
                for(int i=0;i<parts.Length;i++){
                    string term=parts[i],zh;
                    if(term=="Power Conduit" || term=="电力导管")zh="电缆";
                    else if(term=="Installed")zh="已安装";
                    else if(term=="Damaged" || term=="已损坏")zh="损坏";
                    else if(!Name(term,out zh)){
                        zh=ConditionName(term) ?? Choices.QualityName(term);
                        if(zh==null && Regex.IsMatch(term,@"\A[^<>{}\r\n]*[\u3400-\u9fff][^<>{}\r\n]*\z"))zh=term;
                    }
                    if(String.IsNullOrEmpty(zh))return null;
                    parts[i]=zh;
                }
                string description=String.Join(value.Contains(", or ")?"或":"和",parts);
                if(forbid){
                    if(description=="已安装和损坏")description="未安装且未损坏";
                    else if(description=="已安装")description="未安装";
                    else if(description=="损坏")description="未损坏";
                    else description="排除"+description;
                    exclude.Add(description);
                }else item=item==null?description:item+"、"+description;
            }
            if(item==null)return null;
            return exclude.Count==0?item:item+"（"+String.Join("、",exclude.ToArray())+"）";
        }

        // Interaction.ApplyEffects uses a comma-separated list of item short
        // names between two character names. The receiver may be a work site.
        static bool Transfer(Line line,Match verb,int end,bool giving)
        {
            string text=line.Plain, join=giving?" to ":" from ";
            if(text[end-1]!='.' && text[end-1]!='。')return false;
            end--;
            int start=verb.Index+verb.Length;
            int split=text.LastIndexOf(join,end,StringComparison.Ordinal);
            if(split<=start || split+join.Length>=end || !Inventory(line,start,split))return false;
            int who=split+join.Length;
            string person=text.Substring(who,end-who);
            if(String.IsNullOrWhiteSpace(person) || person.Contains(". ") || person.Contains("。"))return false;
            bool site=person=="Placeholder";
            // Reorder plain text in Chinese. For decorated names, keep the
            // original sequence so the correct tags remain on each name.
            if(!giving && !line.Styled){
                string source=site?"施工点":person=="you"?"你":person;
                line.Set(verb.Index,start,"从"+source+(site?"":"那里")+"拿走了");
                line.Set(split,end+1,"。");
                return true;
            }
            if(site)line.Set(who,end,"施工点");
            else if(person=="you")line.Set(who,end,"你");
            line.Set(verb.Index,start,giving?"把":"拿走了");
            line.Set(split,who,giving?(site?"送到了":"交给了"):"（来自");
            line.Set(end,end+1,giving?"。":"）。");
            return true;
        }

        static bool Haul(Line line,int end)
        {
            string text=line.Plain;
            int at=text.IndexOf(HaulFailure,StringComparison.Ordinal);
            if(at<=0 || end<=at+HaulFailure.Length+1 || text[end-1]!='.')return false;
            int start=at+HaulFailure.Length;
            string item=text.Substring(start,end-start-1), zh;
            if(Name(item,out zh))line.Set(start,end-1,zh);
            // An unknown item may be a renamed container. Retain its name.
            line.Set(at,start,"找不到类别相符且空间足够的储物区来存放");
            line.Set(end-1,end,"。");
            return true;
        }

        // Interaction.FailReasons emits the main message, optional character
        // restrictions and then the missing or insufficient item groups.
        static bool TaskFailure(Line line,int end)
        {
            string text=line.Plain;
            Match m=TaskReason.Match(text);
            if(!m.Success)return false;
            int first=0;
            while(first<m.Index && Char.IsWhiteSpace(text[first]))first++;
            int stop=m.Index;
            while(stop>first && Char.IsWhiteSpace(text[stop-1]))stop--;
            string head=text.Substring(first,stop-first);
            if(head=="无法照办。" || head=="Unable to comply.")line.Set(first,m.Index,"无法照办。");
            else if(head.Length>0 && !Blocked(line,stop))return false;
            while(m.Success){
                Match next=m.NextMatch();
                int start=m.Index+m.Length;
                stop=next.Success ? next.Index : end;
                while(stop>start && Char.IsWhiteSpace(text[stop-1]))stop--;
                if(m.Groups["queue"].Success){
                    if(stop!=start)return false;
                    line.Set(m.Index,start,"需要先备齐材料，已添加搬运任务。");
                }else{
                    if(stop<=start)return false;
                    string raw=text.Substring(start,stop-start),zh;
                    bool insufficient=m.Groups["short"].Success;
                    string n=m.Groups["n"].Value;
                    string label=insufficient?"数量不足":"缺少物品";
                    if(n.Length>0)label+=" ×"+n;
                    zh=RequiredItem(raw);
                    bool known=zh!=null;
                    if(!known && raw.StartsWith("Can't reach ",StringComparison.Ordinal)){
                        string name=raw.Substring("Can't reach ".Length);
                        if(name.Length==0)return false;
                        Name(name,out zh);label="无法到达";known=true;
                    }
                    if(!known && head.Length==0)return false;
                    line.Set(m.Index,start,label+"：");
                    if(known)line.Set(start,stop,zh);
                }
                m=next;
            }
            return true;
        }

        static string ConditionName(string key)
        {
            switch(key){
                case "IsDead":return "死亡";
                case "IsHuman":return "人类";
                case "Broken":return "骨折";
            }
            string zh;
            if(DisplayIds.Condition(key,out zh))return zh;
            if(ConditionTitles.Contains(key))return key;
            if(Table.ContactStatus.TryGetValue(key,out zh))return zh;
            return Table.Conditions.Contains(key) && Table.Labels.TryGetValue(key,out zh) ? zh : null;
        }

        // CondTrigger emits OR-groups as "(Id1 Id2 )". Titles may themselves
        // contain spaces and parentheses, so never split a display title.
        static string Alternatives(string key)
        {
            if(key.Length<3 || key[0]!='(' || key[key.Length-1]!=')')return null;
            int end=key.Length-1;
            if(key[end-1]==' ')end--;
            string[] ids=key.Substring(1,end-1).Split(' ');
            // The original SharedScar social gambit checks 81 alternatives.
            if(ids.Length>128)return null;
            for(int i=0;i<ids.Length;i++){
                string translated;
                if(ids[i].Length==0 || !DisplayIds.Condition(ids[i],out translated))return null;
                ids[i]=translated;
            }
            return String.Join("或",ids);
        }

        static string Movement(string key)
        {
            switch(key){
                case "Prone":case "俯卧":return "处于俯卧状态，无法移动。";
                case "Stunned":case "眩晕":return "陷入眩晕，暂时无法移动。";
                case "Recovering":case "恢复中":return "正在恢复，暂时无法移动。";
                case "Unconscious":case "失去意识":return "已失去意识，无法移动。";
                case "Dead":case "IsDead":case "死亡":return "已经死亡，无法移动。";
                default:return null;
            }
        }

        static bool Blocked(Line line,int end)
        {
            string text=line.Plain;
            Match m=Reason.Match(text,0,end);
            if(!m.Success)return false;
            // A bare condition must be the entire message. Leave dialogue,
            // unrecognized mod conditions and embedded names alone.
            if(!m.Groups["move"].Success && !m.Groups["role"].Success &&
               !String.IsNullOrWhiteSpace(text.Substring(0,m.Index)))return false;
            while(m.Success) {
                Match next=m.NextMatch();
                int start=m.Index+m.Length, stop=next.Success?next.Index:end;
                while(stop>start && Char.IsWhiteSpace(text[stop-1]))stop--;
                if(stop<=start)return false;
                bool move=m.Groups["move"].Success, forbidden=m.Groups["kind"].Value=="Forbidden";
                if(move && (next.Success || m.Index==0))return false;
                if(next.Success && !next.Groups["role"].Success)return false;
                string key=text.Substring(start,stop-start), action=move && forbidden?Movement(key):null;
                string zh=action ?? ConditionName(key);
                if(zh==null && !forbidden)zh=Alternatives(key);
                if(zh==null)return false;
                string prefix="";
                if(action==null){
                    switch(m.Groups["role"].Value){
                        case "We are":prefix="行动者";break;
                        case "Target is":prefix="目标";break;
                        case "Room is":prefix="舱室";break;
                        case "3rd party is":prefix="第三方";break;
                    }
                    if(move)prefix="目前无法移动。";
                    prefix+=forbidden?"受限状态：":"所需条件：";
                }
                line.Set(m.Index,start,prefix);
                line.Set(start,stop,zh);
                m=next;
            }
            return true;
        }

        static string TranslateLine(string raw)
        {
            if(raw.Length>4096 || !Candidate(raw)) return raw;
            var line=new Line(raw);
            string text=line.Plain;
            Match repeated=Repeated.Match(text);
            int end=repeated.Success ? repeated.Index : text.Length;
            while(end>0 && Char.IsWhiteSpace(text[end-1])) end--;
            if(EventCandidate(text) && EventMessage(line,end))return line.Result();
            if(text.Contains(" considers ")){
                string value=Contacts.RelationshipChange(text.Substring(0,end),line.Set);
                return value==null ? raw : line.Result();
            }
            if(text.Contains(HaulFailure))return Haul(line,end)?line.Result():raw;
            if(text.Contains(QueueHaul) || text.Contains("Missing item") || text.Contains("Item present but,"))
                return TaskFailure(line,end)?line.Result():raw;
            if(text.Contains("Triggers Lacking:") || text.Contains("Chance:"))
                return TriggerMessage(line,end)?line.Result():raw;
            if(text.IndexOf("Forbidden:",StringComparison.Ordinal)>=0 || text.IndexOf("Lacking:",StringComparison.Ordinal)>=0)
                return Blocked(line,end)?line.Result():raw;
            Match prefix=Objective.Match(text);
            if(prefix.Success && end>prefix.Length) {
                string key=text.Substring(prefix.Length,end-prefix.Length), zh;
                if(!DisplayIds.Goal(key,out zh)) {
                    if(!Table.Objectives.ContainsValue(key)) return raw;
                    zh=key;
                }
                int first=0;
                while(first<prefix.Length && Char.IsWhiteSpace(text[first])) first++;
                line.Set(first,prefix.Length,"目标达成：");
                line.Set(prefix.Length,end,zh);
                return line.Result();
            }
            Match verb=Change.Match(text);
            if(!verb.Success || verb.Index==0 || verb.NextMatch().Success || end<=verb.Index+verb.Length) return raw;
            string action=verb.Groups[1].Value;
            bool second=action=="gain" || action=="lose" || action=="give" || action=="take";
            if(second && text.Substring(0,verb.Index)!="You") return raw;
            if(second)line.Set(0,verb.Index,"你");
            if(action=="gives" || action=="takes" || action=="give" || action=="take")
                return Transfer(line,verb,end,action[0]=='g')?line.Result():raw;
            if(text[end-1]=='.' || text[end-1]=='。') {
                end--;
                line.Set(end,end+1,"。");
            }
            if(!Inventory(line,verb.Index+verb.Length,end)) return raw;
            line.Set(verb.Index,verb.Index+verb.Length,action[0]=='g' ? "获得了" : "失去了");
            return line.Result();
        }

        static bool Candidate(string s)
        {
            return s.IndexOf("Forbidden:",StringComparison.Ordinal)>=0 || s.IndexOf("Lacking:",StringComparison.Ordinal)>=0 || s.Contains("Chance:") ||
                s.Contains(" considers ") || s.Contains("give") || s.Contains("take") || s.Contains("Items required first.") ||
                s.Contains("Missing item") || s.Contains("Item present but,") || s.Contains(HaulFailure) ||
                s.IndexOf("gain",StringComparison.Ordinal)>=0 || s.IndexOf("lose",StringComparison.Ordinal)>=0 ||
                s.IndexOf("目标达成",StringComparison.Ordinal)>=0 || s.IndexOf("Objective Complete",StringComparison.Ordinal)>=0 ||
                EventCandidate(s);
        }

        internal static string Display(string text)
        {
            if(String.IsNullOrEmpty(text) || text.Length>32768) return text;
            string caption;
            if(DisplayIds.Caption(text,out caption))return caption;
            if(!Candidate(text))return text;
            if(text.IndexOf('\n')<0) return TranslateLine(text);
            string[] lines=text.Split('\n');
            bool changed=false;
            for(int i=0;i<lines.Length;i++) {
                string result=TranslateLine(lines[i]);
                if(result==lines[i]) continue;
                lines[i]=result;
                changed=true;
            }
            return changed ? String.Join("\n",lines) : text;
        }
    }
}
