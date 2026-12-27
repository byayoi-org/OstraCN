using System;
using System.Text.RegularExpressions;

namespace OstraCN
{
    internal static class Transit
    {
        const string Kiosk = " Faction Kiosk";
        const string Region = "-Region";
        const string Registration = @"[A-Za-z0-9][A-Za-z0-9_.|-]{0,47}";
        static readonly Regex FerryRow = new Regex(
            @"\A(?<station>[^<>\r\n]+)<color=#FFFFFF66> \((?<id>" + Registration + @")\)</color> " +
            @"(?:<color=white>(?:[0-9]+y )?(?:[0-9]+d )?(?:[0-9]+h )?(?:[0-9]+m )?</color>)?\z");
        static readonly Regex Fare = new Regex(
            @"\APASS Tender Service from (?<origin>" + Registration + @") to (?<destination>" + Registration + @")\.\z");
        static readonly Regex Cancellation = new Regex(
            @"\ACANCELLATION FEE: PASS Tender Service to (?<destination>" + Registration + @")\.\z");
        static readonly Regex Reputation = new Regex(
            @"\A(?:\+(?<amount>[0-9]{1,10}) Rep |Reputation increased by \+(?<amount>[0-9]{1,10}) for )(?<faction>[^<>\r\n]+)\z");
        static readonly Regex Person = new Regex(
            @"\A(?<kind>Bounty for: |Ferry arrived for )(?<name>[\p{L}\p{N}][\p{L}\p{M}\p{N} .’'_-]{0,79})\z");

        internal static string Display(string text)
        {
            if (String.IsNullOrEmpty(text)) return null;
            switch (text)
            {
                case "Bounty Reward Payout": return "赏金发放";
                case "Ferry service has arrived!": return "渡船已抵达！";
                case "Ferry ready": return "渡船已就绪";
            }

            string value;
            Match match;
            if (text.EndsWith(Kiosk, StringComparison.Ordinal))
                return Table.Factions.TryGetValue(text.Substring(0, text.Length - Kiosk.Length), out value)
                    ? "阵营终端（" + value + "）" : null;
            if (text.Length == 4 + Region.Length && text.EndsWith(Region, StringComparison.Ordinal))
            {
                string id = text.Substring(0, 4);
                return Table.StationNames.ContainsKey(id) ? id + " 区域" : null;
            }
            if (text[0] == '+' || text.StartsWith("Reputation increased by +", StringComparison.Ordinal))
            {
                match = Reputation.Match(text);
                if (match.Success && Table.Factions.TryGetValue(match.Groups["faction"].Value, out value))
                    return value + " 声望 +" + match.Groups["amount"].Value;
                return null;
            }
            if (text.StartsWith("PASS Tender Service from ", StringComparison.Ordinal))
            {
                match = Fare.Match(text);
                return match.Success ? "PASS 渡船服务：" + match.Groups["origin"].Value + " 至 " +
                    match.Groups["destination"].Value + "。" : null;
            }
            if (text.StartsWith("CANCELLATION FEE: PASS Tender Service to ", StringComparison.Ordinal))
            {
                match = Cancellation.Match(text);
                return match.Success ? "PASS 渡船取消费：前往 " + match.Groups["destination"].Value + "。" : null;
            }
            if (text.StartsWith("Bounty for: ", StringComparison.Ordinal) ||
                text.StartsWith("Ferry arrived for ", StringComparison.Ordinal))
            {
                match = Person.Match(text);
                if (!match.Success) return null;
                string name = match.Groups["name"].Value;
                return match.Groups["kind"].Value == "Bounty for: " ? "悬赏目标：" + name : "接送 " + name + " 的渡船已抵达";
            }
            // GUIPDAFerryRow.SetData appends a space after the ID and may add a timed trip.
            // Preserve the original tags, duration and whitespace, including an empty white tag.
            if (text.IndexOf("<color=#FFFFFF66> (", StringComparison.Ordinal) < 0) return null;
            match = FerryRow.Match(text);
            string station;
            if (!match.Success || !Table.StationNames.TryGetValue(match.Groups["id"].Value, out station) ||
                station != match.Groups["station"].Value || !Table.Stations.TryGetValue(station, out value) ||
                station == value) return null;
            return value + text.Substring(station.Length);
        }
    }
}
