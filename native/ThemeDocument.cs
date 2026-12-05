using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace DesignEditor
{
    internal sealed class GradientStop
    {
        internal int Position;
        internal Color Color;
    }

    internal sealed class HeaderGradient
    {
        internal int Angle = 115;
        internal readonly List<GradientStop> Stops = new List<GradientStop>();
    }

    internal sealed class ThemeDocument
    {
        internal static readonly string[] Keys = {
            "background", "surface", "raised", "line", "primary", "text", "muted", "focus", "error",
            "onPrimary", "statusBar", "onStatusBar", "navigationBar", "onNavigationBar"
        };
        internal static readonly string[] Palettes = { "light", "dark" };
        private static readonly string[] Modes = { "light", "dark", "system" };
        private static readonly Regex Hex = new Regex(@"\A#[0-9a-fA-F]{6}\z", RegexOptions.CultureInvariant);
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024, RecursionLimit = 32 };

        internal string Name;
        internal string Mode;
        internal readonly Dictionary<string, Dictionary<string, Color>> Colors =
            new Dictionary<string, Dictionary<string, Color>>(StringComparer.Ordinal);
        internal readonly Dictionary<string, HeaderGradient> Gradients =
            new Dictionary<string, HeaderGradient>(StringComparer.Ordinal);

        internal static string ColorHex(Color color)
        {
            return String.Format(CultureInfo.InvariantCulture, "#{0:x2}{1:x2}{2:x2}", color.R, color.G, color.B);
        }

        private static Color ReadColor(object value)
        {
            string text = value as string;
            if (text == null || !Hex.IsMatch(text)) throw new FormatException("Farben brauchen das Format #RRGGBB.");
            return ColorTranslator.FromHtml(text);
        }

        private static Dictionary<string, object> Object(object value)
        {
            var result = value as Dictionary<string, object>;
            if (result == null) throw new FormatException("Die Datei enthält kein gültiges JSON-Objekt.");
            return result;
        }

        private static object Property(Dictionary<string, object> value, string key)
        {
            object result;
            return value.TryGetValue(key, out result) ? result : null;
        }

        internal static string DisplayName(string value, string fallback)
        {
            string name = (value ?? "").Trim();
            if (name.Length == 0) name = fallback;
            return name.Length <= 60 ? name : name.Substring(0, 60);
        }

        private static HeaderGradient ReadGradient(object value)
        {
            var data = Object(value);
            object angle = Property(data, "angle");
            var stops = Property(data, "stops") as IList;
            if (!(angle is int) || (int)angle < 0 || (int)angle >= 360 || stops == null ||
                stops.Count < 2 || stops.Count > 5)
                throw new FormatException("Ein Verlauf braucht 0–359 Grad und zwei bis fünf Farbstopps.");
            var result = new HeaderGradient { Angle = (int)angle };
            int previous = -1;
            foreach (object item in stops)
            {
                var stop = Object(item);
                object position = Property(stop, "at");
                if (!(position is int) || (int)position <= previous || (int)position > 100)
                    throw new FormatException("Die Verlaufspositionen müssen strikt ansteigen.");
                previous = (int)position;
                result.Stops.Add(new GradientStop { Position = previous, Color = ReadColor(Property(stop, "color")) });
            }
            if (result.Stops[0].Position != 0 || previous != 100)
                throw new FormatException("Ein Verlauf beginnt bei 0 und endet bei 100 Prozent.");
            return result;
        }

        internal static ThemeDocument Read(string json, string palette, ThemeDocument defaults, string fallbackName)
        {
            return ReadObject(Json.DeserializeObject(json), palette, defaults, fallbackName);
        }

        private static ThemeDocument ReadObject(object value, string palette, ThemeDocument defaults, string fallbackName)
        {
            var source = Object(value);
            string name = DisplayName(Property(source, "name") as string, fallbackName);
            if (!source.ContainsKey("version"))
            {
                if (defaults == null) throw new FormatException("Die Theme-Version fehlt.");
                var result = defaults.Copy(name);
                result.Mode = palette;
                var flat = source.ContainsKey("EigeneFarben") ? Object(source["EigeneFarben"]) : source;
                int count = 0;
                foreach (string key in Keys.Take(9))
                {
                    if (!flat.ContainsKey(key)) continue;
                    result.Colors[palette][key] = ReadColor(flat[key]);
                    count++;
                }
                if (count == 0) throw new FormatException("Die Datei enthält keine unterstützten Farbwerte.");
                if (flat.ContainsKey("surface"))
                    result.Colors[palette]["statusBar"] = result.Colors[palette]["navigationBar"] = result.Colors[palette]["surface"];
                if (flat.ContainsKey("text"))
                    result.Colors[palette]["onStatusBar"] = result.Colors[palette]["onNavigationBar"] = result.Colors[palette]["text"];
                result.Gradients.Remove(palette);
                return result;
            }
            if (!(source["version"] is int) || (int)source["version"] != 1)
                throw new FormatException("Diese Theme-Version wird nicht unterstützt.");
            string mode = Property(source, "mode") as string;
            if (!Modes.Contains(mode)) throw new FormatException("Der Darstellungsmodus ist ungültig.");
            var theme = new ThemeDocument { Name = name, Mode = mode };
            var palettes = Object(Property(source, "palettes"));
            var gradients = source.ContainsKey("gradients") ? Object(source["gradients"]) : null;
            foreach (string kind in Palettes)
            {
                var colors = Object(Property(palettes, kind));
                theme.Colors.Add(kind, Keys.ToDictionary(key => key, key => ReadColor(Property(colors, key))));
                if (gradients != null && gradients.ContainsKey(kind))
                    theme.Gradients.Add(kind, ReadGradient(gradients[kind]));
            }
            return theme;
        }

        private Dictionary<string, object> ToObject(string exportPalette)
        {
            var data = new Dictionary<string, object> {
                { "version", 1 }, { "name", Name }, { "mode", Mode },
                { "palettes", Colors.ToDictionary(pair => pair.Key,
                    pair => pair.Value.ToDictionary(color => color.Key, color => ColorHex(color.Value))) }
            };
            if (Gradients.Count > 0)
                data["gradients"] = Gradients.ToDictionary(pair => pair.Key, pair => new {
                    angle = pair.Value.Angle,
                    stops = pair.Value.Stops.Select(stop => new { at = stop.Position, color = ColorHex(stop.Color) }).ToArray()
                });
            if (exportPalette != null)
                foreach (string key in Keys.Take(9)) data[key] = ColorHex(Colors[exportPalette][key]);
            return data;
        }

        internal string Export(string palette)
        {
            return Json.Serialize(ToObject(palette));
        }

        internal ThemeDocument Copy(string name)
        {
            var clone = new ThemeDocument { Name = name, Mode = Mode };
            foreach (var palette in Colors)
                clone.Colors.Add(palette.Key, new Dictionary<string, Color>(palette.Value));
            foreach (var pair in Gradients)
            {
                var gradient = new HeaderGradient { Angle = pair.Value.Angle };
                gradient.Stops.AddRange(pair.Value.Stops.Select(stop => new GradientStop { Position = stop.Position, Color = stop.Color }));
                clone.Gradients.Add(pair.Key, gradient);
            }
            return clone;
        }

        internal static List<ThemeDocument> LoadPresets()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("presets.json"))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                return ((IList)Json.DeserializeObject(reader.ReadToEnd())).Cast<object>()
                    .Select(item => ReadObject(item, null, null, "Theme")).ToList();
        }

        internal static List<ThemeDocument> ReadLibrary(string text, out int selected)
        {
            var value = Object(Json.DeserializeObject(text));
            var entries = Property(value, "entries") as IList;
            if (entries == null) throw new FormatException("Die Theme-Sammlung ist ungültig.");
            selected = Property(value, "selected") is int ? (int)value["selected"] : 0;
            return entries.Cast<object>().Select(item => ReadObject(item, null, null, "Theme")).ToList();
        }

        internal static string WriteLibrary(List<ThemeDocument> entries, int selected)
        {
            return Json.Serialize(new { selected = selected, entries = entries.Select(theme => theme.ToObject(null)).ToArray() });
        }

        internal static void Save(string path, string content)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(directory);
            string temporary = Path.Combine(directory, "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporary, content + Environment.NewLine, new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
