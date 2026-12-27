using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace OstraCN
{
    internal static partial class LogMessages
    {
        // A failed OR group can contain both a parenthesized ID list and the
        // failure strings of other groups. The game concatenates them without
        // a delimiter. Parse only an entire known reason; never replace IDs
        // in free text. Bound the recursion even for third-party messages.
        static readonly Regex Cause25=new Regex(@"\G(?:(We are|Target is|Room is|3rd party is) )?(Triggers Lacking|Lacking|Forbidden|Chance):[ \t]+");
        const string Decimal25=@"(?:0(?:[.,]\d+)?|1(?:[.,]0+)?|[1-9](?:[.,]\d+)?[Ee]-\d{1,3})";
        static readonly Regex Roll25=new Regex(@"\G("+Decimal25+@") / ("+Decimal25+@")");
        static readonly Regex CauseBoundary25=new Regex(@"(?:[ \t]+(?:(?:We are|Target is|Room is|3rd party is) )?(?:Lacking|Forbidden|Chance):|[ \t]*Triggers Lacking:)");
        static bool TriggerMessage(Line line,int end)
        {
            string raw=line.Plain.Substring(0,end);
            int pos=0;
            string shown=TriggerGroup(raw,ref pos,0);
            if(shown==null || pos!=end)return false;
            line.Set(0,end,shown);
            return true;
        }
        static string TriggerGroup(string s,ref int pos,int depth)
        {
            if(depth>6)return null;
            var parts=new List<string>();
            while(pos<s.Length){
                var match=Cause25.Match(s,pos);
                if(!match.Success)return null;
                string who=match.Groups[1].Value,kind=match.Groups[2].Value;
                string prefix=who=="We are"?"行动者":who=="Target is"?"目标":who=="Room is"?"舱室":who=="3rd party is"?"第三方":"";
                pos+=match.Length;
                string value;
                if(kind=="Triggers Lacking"){
                    if(pos>=s.Length || s[pos++]!='(')return null;
                    string sub=TriggerGroup(s,ref pos,depth+1);
                    if(sub==null)return null;
                    value="未满足的条件（"+sub+"）";
                }else if(kind=="Chance"){
                    var pair=Roll25.Match(s,pos);
                    if(!pair.Success)return null;
                    value="随机值 "+pair.Groups[1].Value+"，判定阈值 "+pair.Groups[2].Value;
                    pos+=pair.Length;
                }else{
                    int start=pos,nesting=0;
                    var boundary=CauseBoundary25.Match(s,pos);
                    int limit=boundary.Success?boundary.Index:s.Length;
                    for(;pos<limit;pos++){
                        if(s[pos]=='(')nesting++;
                        if(s[pos]==')'){
                            if(nesting==0)break;
                            nesting--;
                        }
                    }
                    if(nesting!=0 || pos==start)return null;
                    string key=s.Substring(start,pos-start).TrimEnd();
                    string name=ConditionName(key);
                    if(name==null && kind=="Lacking")name=Alternatives(key);
                    if(name==null)return null;
                    value=(kind=="Forbidden"?"受限状态：":"所需条件：")+name;
                }
                parts.Add(prefix+value);
                if(parts.Count>128)return null;
                while(pos<s.Length && (s[pos]==' '||s[pos]=='\t'))pos++;
                if(depth>0 && pos<s.Length&&s[pos]==')'){
                    pos++;
                    return String.Join("，",parts.ToArray());
                }
            }
            return depth==0&&parts.Count>0?String.Join("，",parts.ToArray()):null;
        }
    }
}