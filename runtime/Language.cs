using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OstraCN
{
    // Only change the presentation. The game keeps its own IDs, source
    // strings, listeners, input fields and save data in both languages.
    internal static class Language
    {
        internal static bool English { get; private set; }
        static ConfigEntry<bool> preference;
        static ManualLogSource log;
        static bool held;
        static float noticeUntil;
        static GUIStyle style;

        internal static void Initialize(ConfigFile config, ManualLogSource logger)
        {
            log = logger;
            preference = config.Bind<bool>("Display", "English", false,
                "Show English text and artwork. Press Shift+F10 in game to switch languages.");
            English = preference.Value;
        }

        internal static void Poll()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.f10Key.isPressed) { held = false; return; }
            if (held) return;
            held = true;
            if (!kb.f10Key.wasPressedThisFrame || (!kb.leftShiftKey.isPressed && !kb.rightShiftKey.isPressed)
                || kb.altKey.isPressed || kb.ctrlKey.isPressed || (!Application.isBatchMode && !Application.isFocused)) return;

            English = !English;
            try { preference.Value = English; }
            catch (Exception e) { log.LogWarning("Could not remember language: " + e.Message); }
            noticeUntil = Time.realtimeSinceStartup + 1.8f;
            log.LogInfo("Display language: " + (English ? "English" : "zh-CN"));
            ImagesLanguage.Refresh();
            foreach (var label in ImagesLanguage.Views<TMP_Text>())
            {
                if (!label || label.textPreprocessor == null ||
                    label.textPreprocessor.GetType().Assembly != typeof(Language).Assembly) continue;
                try
                {
                    label.havePropertiesChanged = true;
                    if (!label.isActiveAndEnabled) continue;
                    label.SetLayoutDirty();
                    label.SetVerticesDirty();
                    label.ForceMeshUpdate(false, true);
                }
                catch (Exception e) { log.LogWarning("TMP refresh " + label.name + ": " + e.Message); }
            }
            foreach (var label in ImagesLanguage.Views<Text>())
            {
                if (!label || label.GetComponentInParent<InputField>(true) || label.GetComponentInParent<TMP_InputField>(true)) continue;
                try
                {
                    if (label.isActiveAndEnabled) Preview.LegacyChanged(label);
                    label.cachedTextGenerator.Invalidate();
                    label.cachedTextGeneratorForLayout.Invalidate();
                    label.SetAllDirty();
                }
                catch (Exception e) { log.LogWarning("Text refresh " + label.name + ": " + e.Message); }
            }
        }

        internal static void Notice()
        {
            if (Time.realtimeSinceStartup >= noticeUntil || Event.current.type != EventType.Repaint) return;
            if (style == null || !style.font)
            {
                style = new GUIStyle(GUI.skin.label);
                style.alignment = TextAnchor.MiddleCenter;
                style.normal.textColor = Color.white;
                style.font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 20);
                if (style.font) style.font.hideFlags = HideFlags.HideAndDontSave;
            }
            style.fontSize = Mathf.Clamp(Screen.height / 54, 16, 34);
            float size = style.fontSize;
            var box = new Rect((Screen.width - size * 13) / 2, size * 2, size * 13, size * 2);
            GUI.Box(box, GUIContent.none);
            GUI.Label(box, (English ? "English" : "简体中文") + "   ·   Shift + F10", style);
        }
    }
}
