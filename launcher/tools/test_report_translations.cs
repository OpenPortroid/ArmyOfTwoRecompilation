using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace AO2Launcher
{
    static class TranslationTest
    {
        static int Main(string[] languages)
        {
            string[] keys = {
                "Report a problem", "REPORT A PROBLEM", "REPORT", "Send a problem report with recent logs and optional crash dumps.",
                "The game closed unexpectedly", "Problem type:", "Other problem", "Crash", "Freeze", "Network", "Graphics", "Audio", "Installation",
                "Describe what happened (optional). Recent game and launcher logs will be collected automatically.",
                "Include this crash dump, if available", "Include the latest crash or freeze dump, if available",
                "Logs and dumps may contain personal information. Dumps can contain fragments of memory. Review your message and send only if you agree. Active reports are kept for 90 days; backups may be retained longer.",
                "Send report", "Close report", "Collecting logs and sending…", "Report sent: {0}", "Report sent. ID: {0}",
                "Some large or unreadable files were skipped or shortened: {0}", "Could not send. Check your connection and try again.",
                "The collected diagnostics exceed the upload limit. Try without the dump."
            };
            var table = (Dictionary<string, string[]>)typeof(L).GetField("Table", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            var ptField = typeof(L).GetField("PtTable", BindingFlags.NonPublic | BindingFlags.Static);
            foreach (string language in languages)
            {
                L.Set(language);
                if (L.Code != language) throw new Exception("Unsupported language " + language);
                foreach (string key in keys)
                {
                    string result = L.T(key);
                    if (string.IsNullOrWhiteSpace(result)) throw new Exception(language + ": empty " + key);
                    if (language == "pt")
                    {
                        if (ptField == null || !((Dictionary<string, string>)ptField.GetValue(null)).ContainsKey(key)) throw new Exception("Missing Portuguese: " + key);
                    }
                    else if (language != "en" && !table.ContainsKey(key)) throw new Exception(language + ": missing " + key);
                    foreach (Match placeholder in Regex.Matches(key, @"\{\d+\}"))
                        if (!result.Contains(placeholder.Value)) throw new Exception(language + ": missing placeholder " + key);
                }
                CheckHeight(language, "Describe what happened (optional). Recent game and launcher logs will be collected automatically.", 564, 50);
                CheckHeight(language, "Include this crash dump, if available", 540, 40);
                CheckHeight(language, "Include the latest crash or freeze dump, if available", 540, 40);
                CheckHeight(language, "Logs and dumps may contain personal information. Dumps can contain fragments of memory. Review your message and send only if you agree. Active reports are kept for 90 days; backups may be retained longer.", 564, 105);
                CheckHeight(language, "The collected diagnostics exceed the upload limit. Try without the dump.", 564, 35);
                CheckWidth(language, "Send report", 140);
                CheckWidth(language, "Close report", 140);
            }
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            L.Set("auto");
            if (L.Code != "fr") throw new Exception("Automatic language selection failed");
            Console.WriteLine("translations, placeholders, automatic language and dialog text sizes passed: " + string.Join(", ", languages));
            return 0;
        }
        static void CheckHeight(string language, string key, int width, int height)
        {
            Size size = TextRenderer.MeasureText(L.T(key), SystemFonts.DefaultFont, new Size(width, 1000), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            if (size.Height > height) throw new Exception(language + ": text exceeds height " + size.Height + "/" + height + " " + key);
        }
        static void CheckWidth(string language, string key, int width)
        {
            int actual = TextRenderer.MeasureText(L.T(key), SystemFonts.DefaultFont).Width;
            if (actual > width) throw new Exception(language + ": button exceeds width " + actual + "/" + width + " " + key);
        }
    }
}
