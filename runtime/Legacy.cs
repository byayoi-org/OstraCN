using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine.UI;

namespace OstraCN
{
    // Unity 6000.3 uses get_text in the mesh builder, but reads m_Text directly
    // in both size calculations. Transform only the argument held on the stack.
    internal static class Legacy
    {
        static Type mfd;
        static Type home;
        static bool enabled;
        static ManualLogSource log;
        internal static void Install(ManualLogSource logger)
        {
            log = logger;
            var ui = new Harmony("local.ostracn.preview.legacy");
            try
            {
                mfd = Type.GetType("Ostranauts.ShipGUIs.MFD.GUIMFDDisplay, Assembly-CSharp", false);
                home = Type.GetType("GUIChargenHomeworld, Assembly-CSharp", false);
                var rewrite = new HarmonyMethod(typeof(Legacy), "RenderArgument");
                ui.Patch(AccessTools.DeclaredMethod(typeof(Text), "OnPopulateMesh", new[] { typeof(VertexHelper) }),
                    transpiler: rewrite,postfix:new HarmonyMethod(typeof(LegacyLayout),"KeepInside"));
                foreach (var property in new[] { "preferredWidth", "preferredHeight" })
                    ui.Patch(AccessTools.PropertyGetter(typeof(Text), property), transpiler: rewrite);
                ui.Patch(AccessTools.DeclaredMethod(typeof(Text), "GetGenerationSettings"),
                    postfix: new HarmonyMethod(typeof(Legacy), "FitMenu"));
                enabled = true;
                log.LogInfo("Legacy text and layout ready");
            }
            catch (Exception ex)
            {
                enabled = false;
                log.LogWarning("Legacy text and layout disabled: " + ex);
                try { ui.UnpatchSelf(); } catch (Exception e) { log.LogWarning(e); }
            }
        }

        // Keep the tested menu sizes and fit other fixed Chinese labels only
        // in the temporary settings used to generate the rendered mesh.
        static void FitMenu(Text __instance, ref UnityEngine.TextGenerationSettings __result)
        {
            if (!enabled || !__instance || Language.English) return;
            if (!__result.resizeTextForBestFit && __result.fontSize>=40 && StockMenu(__instance,ref __result))return;
            LegacyLayout.Fit(__instance,ref __result);
        }

        static bool StockMenu(Text __instance,ref UnityEngine.TextGenerationSettings __result)
        {
            string text = __instance.text;
            int size;
            switch (text)
            {
                case "SHIP\nEDITOR": size = 40; break;
                case "<CONTINUE": case "<NEW GAME": case "OPTIONS>": case "TESTING>": case "SHIP EDITOR>": size = 30; break;
                case "MAIN MENU": case "LOADING...": size = 48; break;
                default: return false;
            }
            if (ForDisplay(text,__instance) == text) return false;
            var rect = __instance.rectTransform.rect;
            float height = size == 40 ? 128f : size == 30 ? 45.9f : 73.5f;
            float width = size == 40 ? 128f : size == 30 ? 244.8f : 512.7f;
            if (Math.Abs(rect.height-height) > 1 || Math.Abs(rect.width-width) > 1) return false;
            __result.fontSize = Math.Min(__result.fontSize,size);
            __result.lineSpacing = 1;
            return true;
        }

        static IEnumerable<CodeInstruction> RenderArgument(IEnumerable<CodeInstruction> instructions)
        {
            int edits = 0;
            var getter = AccessTools.PropertyGetter(typeof(Text), "text");
            var field = AccessTools.Field(typeof(Text), "m_Text");
            var display = AccessTools.DeclaredMethod(typeof(Legacy), "ForDisplay");
            foreach (var code in instructions)
            {
                yield return code;
                if ((code.opcode == OpCodes.Ldfld && field.Equals(code.operand)) ||
                    ((code.opcode == OpCodes.Call || code.opcode == OpCodes.Callvirt) && getter.Equals(code.operand)))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, display);
                    edits++;
                }
            }
            if (edits != 1) throw new InvalidOperationException("Unexpected Unity text reads: " + edits);
        }

        internal static string ForDisplay(string text, Text owner)
        {
            if (!enabled || String.IsNullOrEmpty(text) || text.Length > 4096 || !owner) return text;
            try
            {
                if (owner.GetComponentInParent<InputField>(true) || owner.GetComponentInParent<TMP_InputField>(true)) return text;
                if (Language.English) return EnglishText.Show(text);
                if (text==Table.AtcLeft) return text.Replace("<ATC UPLINK","<空管上行链路").Replace("<STATUS","<状态").Replace("<EMERG","<紧急呼叫");
                if (text==Table.AtcRight) return text.Replace("NAV IDENT>","导航识别>").Replace("MESSAGE LOG>","消息日志>");
                var start=StartPanels.Select(owner);
                if (start!=null) return start.PreprocessText(text);
                if (mfd != null && owner.GetComponentInParent(mfd, true) != null) return CommsPanel.Display(owner,Panel(text));
                string compact=LegacyLayout.Caption(owner,text);
                if(compact!=null)return compact;
                if (text == "PREPAY" && home != null && owner.GetComponentInParent(home, true) != null) return "预付";
                if (text.StartsWith("Skills: \n  ",StringComparison.Ordinal))
                {
                    string[] skills = text.Split('\n');
                    skills[0] = "技能： ";
                    for (int i=1; i<skills.Length; i++)
                    {
                        if (!skills[i].StartsWith("  ",StringComparison.Ordinal)) return text;
                        skills[i] = Labels.Instance.PreprocessText(skills[i]);
                    }
                    return String.Join("\n",skills);
                }
                return Labels.Instance.PreprocessText(text);
            }
            catch (Exception ex)
            {
                enabled = false;
                log.LogWarning("Legacy text processing disabled: " + ex);
                return text;
            }
        }

        // MFD renders each row in an outer colour, alternating small and full size.
        // Strip a matching outer wrapper only. The inner '<' can be a selector arrow.
        static readonly Regex Row = new Regex(
            @"\A(?<left> *)(?<size><size=30>)?(?<color><color=#[0-9A-Fa-f]{8}>)(?<body>.*)</color>(?(size)</size>)(?<right> *\r?)\z");
        static readonly Regex WeaponStatus = new Regex(@"\A(<color=#[0-9A-Fa-f]{6}(?:[0-9A-Fa-f]{2})?>)(JAMMED|OFF|READY|RELOADING: [0-9,]+s)(</color>)\z");
        static readonly string[] Switches = { ": <color=green>ON</color>", ": <color=red>OFF</color>" };
        internal static string Panel(string text)
        {
            if (String.IsNullOrEmpty(text) || text.Length > 4096) return text;
            string[] rows = text.Split('\n');
            bool changed = false;
            for (int i = 0; i < rows.Length; i++)
            {
                string row = rows[i];
                if (row.Length == 0 || row.Length > 512) continue;
                string direct = PanelLabel(row);
                if (direct != row) {rows[i]=direct; changed=true; continue;}
                Match match = Row.Match(row);
                if (!match.Success) continue;
                Group body = match.Groups["body"];
                string original = body.Value;
                string translated = PanelLabel(original);
                if (translated == original) continue;
                rows[i] = row.Substring(0, body.Index) + translated + row.Substring(body.Index + body.Length);
                changed = true;
            }
            return changed ? String.Join("\n", rows) : text;
        }

        static string PanelLabel(string text)
        {
            string port=GateNames.Panel(text);
            if(port!=text)return port;
            string result;
            if (Table.MfdLine.TryGetValue(text, out result)) return result;
            foreach (var part in Table.MfdPrefix)
            {
                if (!text.StartsWith(part.Key, StringComparison.Ordinal)) continue;
                string value = text.Substring(part.Key.Length);
                if (part.Key.Contains("<STATUS:"))
                {
                    Match status = WeaponStatus.Match(value);
                    if (status.Success)
                        value = status.Groups[1].Value + status.Groups[2].Value.Replace("JAMMED","卡弹")
                            .Replace("OFF","关闭").Replace("READY","就绪").Replace("RELOADING: ","装填中：") + status.Groups[3].Value;
                }
                if (part.Key.Contains("<FIRING MODE:") || part.Key.Contains("<TARGET SELECT:"))
                {
                    bool firing = part.Key.Contains("<FIRING MODE:");
                    if ((firing && (value == " MANUAL" || value == " AUTOMATIC")) ||
                        (!firing && (value == " SHIPS" || value == " MISSILES + METEOROIDS" || value == " ALL")))
                        value = Table.MfdSuffix[value];
                }
                return part.Value + value;
            }
            foreach (string status in Switches)
                if (text.Length > status.Length && text.EndsWith(status, StringComparison.Ordinal))
                    return text.Substring(0, text.Length - status.Length) + Table.MfdSuffix[status];
            // Never interpret a pilot name, channel, callsign or sensor value as an item.
            switch (text.ToUpperInvariant())
            {
                case "ERROR": case "MAIN MENU": case "NONE": case "BACK":
                    return Labels.Instance.PreprocessText(text);
            }
            return text;
        }
    }
}
