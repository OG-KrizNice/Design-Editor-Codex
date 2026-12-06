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
            "onPrimary", "statusBar", "onStatusBar", "navigationBar", "onNavigationBar", "inactiveTab", "onInactiveTab"
        };
        internal static readonly string[] Palettes = { "light", "dark" };
        private static readonly string[] Modes = { "light", "dark", "system" };
        private static readonly Regex Hex = new Regex(@"\A#[0-9a-fA-F]{6}\z", RegexOptions.CultureInvariant);
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024, RecursionLimit = 32 };

        internal string Name;
        internal string Mode;
        internal string CatalogId;
        internal string PreviewApp;
        private static readonly Lazy<Dictionary<string, ThemeDocument>> References =
            new Lazy<Dictionary<string, ThemeDocument>>(() => LoadPresets("reference-palettes.json")
                .ToDictionary(theme => theme.Name, StringComparer.OrdinalIgnoreCase));
        internal readonly Dictionary<string, Dictionary<string, Color>> Colors =
            new Dictionary<string, Dictionary<string, Color>>(StringComparer.Ordinal);
        internal readonly Dictionary<string, HeaderGradient> Gradients =
            new Dictionary<string, HeaderGradient>(StringComparer.Ordinal);
        private ThemeDocument original;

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
            var theme = ReadObject(Json.DeserializeObject(json), palette, defaults, fallbackName);
            theme.original = theme.Copy(theme.Name);
            return theme;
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
                    result.Colors[palette]["statusBar"] = result.Colors[palette]["navigationBar"] =
                        result.Colors[palette]["inactiveTab"] = result.Colors[palette]["surface"];
                if (flat.ContainsKey("text"))
                    result.Colors[palette]["onStatusBar"] = result.Colors[palette]["onNavigationBar"] =
                        result.Colors[palette]["onInactiveTab"] = result.Colors[palette]["text"];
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
                var paletteColors = Keys.Take(14).ToDictionary(key => key, key => ReadColor(Property(colors, key)));
                paletteColors["inactiveTab"] = Equals(Property(colors, "inactiveTab"), "transparent") ||
                    (!colors.ContainsKey("inactiveTab") && name == "Radwetter" && kind == "dark")
                    ? Color.Transparent : colors.ContainsKey("inactiveTab")
                    ? ReadColor(colors["inactiveTab"]) : paletteColors["navigationBar"];
                paletteColors["onInactiveTab"] = colors.ContainsKey("onInactiveTab")
                    ? ReadColor(colors["onInactiveTab"]) : paletteColors["onNavigationBar"];
                theme.Colors.Add(kind, paletteColors);
                if (gradients != null && gradients.ContainsKey(kind))
                    theme.Gradients.Add(kind, ReadGradient(gradients[kind]));
            }
            return theme;
        }

        private Dictionary<string, object> ToObject(string exportPalette)
        {
            var data = new Dictionary<string, object> {
                { "version", 1 }, { "name", Name }, { "mode", Mode },
                { "palettes", Colors.ToDictionary(pair => pair.Key, pair => pair.Value
                    .Where(color => exportPalette == null || color.Key != "inactiveTab" || color.Value.A != 0)
                    .ToDictionary(color => color.Key, color => color.Value.A == 0 ? "transparent" : ColorHex(color.Value))) }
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
            foreach (string palette in Palettes) clone.CopyPalette(this, palette);
            return clone;
        }

        private void CopyPalette(ThemeDocument source, string palette)
        {
            Colors[palette] = new Dictionary<string, Color>(source.Colors[palette]);
            CopyGradient(source, palette);
        }

        private void CopyGradient(ThemeDocument source, string palette)
        {
            HeaderGradient existing;
            if (source.Gradients.TryGetValue(palette, out existing))
            {
                var gradient = new HeaderGradient { Angle = existing.Angle };
                gradient.Stops.AddRange(existing.Stops.Select(stop => new GradientStop { Position = stop.Position, Color = stop.Color }));
                Gradients[palette] = gradient;
            }
            else Gradients.Remove(palette);
        }

        internal ThemeDocument CreateCopy(string name)
        {
            var copy = Copy(name);
            copy.PreviewApp = PreviewApp ?? AppForName(Name);
            copy.original = copy.Copy(name);
            return copy;
        }

        internal void ResetPalette(string palette)
        {
            ThemeDocument reference;
            string key = Name == "Blurple Studio" ? "Discord" : Name == "Hell" || Name == "Dunkel" ? "System" : Name;
            if (CatalogId == null && References.Value.TryGetValue(key, out reference))
                CopyPalette(reference, palette);
            else if (original != null) CopyPalette(original, palette);
        }

        internal static string AppForName(string name)
        {
            if (name.StartsWith("Radwetter", StringComparison.OrdinalIgnoreCase)) return "radwetter";
            if (name.StartsWith("Weltblick", StringComparison.OrdinalIgnoreCase)) return "weltblick";
            if (name.StartsWith("Mein Kartenarchiv", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Kartenarchiv", StringComparison.OrdinalIgnoreCase)) return "kartenarchiv";
            return null;
        }

        internal static List<ThemeDocument> LoadEditorPresets()
        {
            var presets = LoadPresets();
            presets[0].Name = "Discord";
            foreach (var preset in presets)
                foreach (string palette in Palettes) preset.ResetPalette(palette);
            presets.AddRange(LoadCatalog());
            return presets;
        }

        private static List<ThemeDocument> LoadCatalog()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog.json"))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                return ((IList)Object(Json.DeserializeObject(reader.ReadToEnd()))["themes"]).Cast<object>()
                    .Select(item => {
                        var theme = ReadObject(item, null, null, "Theme");
                        theme.CatalogId = (string)Object(item)["id"];
                        theme.original = theme.Copy(theme.Name);
                        return theme;
                    }).ToList();
        }

        internal static List<ThemeDocument> LoadPresets(string resource = "presets.json")
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                return ((IList)Json.DeserializeObject(reader.ReadToEnd())).Cast<object>()
                    .Select(item => {
                        var theme = ReadObject(item, null, null, "Theme");
                        theme.original = theme.Copy(theme.Name);
                        return theme;
                    }).ToList();
        }

        internal static List<ThemeDocument> ReadLibrary(string text, out int selected)
        {
            var value = Object(Json.DeserializeObject(text));
            var entries = Property(value, "entries") as IList;
            if (entries == null) throw new FormatException("Die Theme-Sammlung ist ungültig.");
            selected = Property(value, "selected") is int ? (int)value["selected"] : 0;
            Dictionary<string, ThemeDocument> legacyPresets = null;
            var library = new List<ThemeDocument>(entries.Count);
            foreach (object item in entries)
            {
                var theme = ReadObject(item, null, null, "Theme");
                theme.CatalogId = Property(Object(item), "catalogId") as string;
                theme.PreviewApp = Property(Object(item), "previewApp") as string;
                object savedOriginal = Property(Object(item), "reset");
                if (savedOriginal != null)
                {
                    try { theme.original = ReadObject(savedOriginal, null, null, theme.Name); }
                    catch (FormatException) { }
                }
                if (theme.original == null)
                {
                    // Older libraries stored only the edited palette. Recover named presets from the embedded originals.
                    if (legacyPresets == null)
                        legacyPresets = LoadPresets().ToDictionary(entry => entry.Name, StringComparer.OrdinalIgnoreCase);
                    ThemeDocument preset;
                    if (legacyPresets.TryGetValue(theme.Name, out preset))
                    {
                        theme.original = preset.Copy(theme.Name);
                        legacyPresets.Remove(theme.Name);
                    }
                    else theme.original = theme.Copy(theme.Name);
                }
                library.Add(theme);
            }
            object revision = Property(value, "presetRevision");
            if (!(revision is int) || (int)revision < 1)
                UpgradeStoredPresets(library, ref selected);
            if (!(revision is int) || (int)revision < 2)
            {
                var radwetter = library.FirstOrDefault(entry => entry.Name == "Radwetter");
                if (radwetter != null)
                {
                    var preset = LoadPresets().Single(entry => entry.Name == "Radwetter");
                    foreach (string mode in Palettes)
                    {
                        var colors = radwetter.Colors[mode];
                        foreach (var pair in new[] { new[] { "inactiveTab", "navigationBar" }, new[] { "onInactiveTab", "onNavigationBar" } })
                            if (colors[pair[0]].ToArgb() == preset.Colors[mode][pair[1]].ToArgb())
                                colors[pair[0]] = preset.Colors[mode][pair[0]];
                    }
                    radwetter.original = preset.Copy(preset.Name);
                }
            }
            if (!(revision is int) || (int)revision < 3)
            {
                var discord = library.FirstOrDefault(entry => entry.Name == "Blurple Studio");
                if (discord != null) discord.Name = "Discord";
                library.AddRange(LoadCatalog());
            }
            string catalogId = Property(value, "selectedCatalogId") as string;
            if (catalogId != null)
                selected = library.FindIndex(theme => theme.CatalogId == catalogId);
            return library;
        }

        private static bool SameGradient(ThemeDocument first, ThemeDocument second, string palette)
        {
            HeaderGradient left, right;
            first.Gradients.TryGetValue(palette, out left);
            second.Gradients.TryGetValue(palette, out right);
            if (left == null || right == null) return left == right;
            return left.Angle == right.Angle && left.Stops.Count == right.Stops.Count &&
                left.Stops.Zip(right.Stops, (a, b) => a.Position == b.Position && a.Color.ToArgb() == b.Color.ToArgb())
                    .All(equal => equal);
        }

        private void ApplyPresetChanges(ThemeDocument previous, ThemeDocument next, string palette)
        {
            foreach (string key in Keys)
                if (Colors[palette][key].ToArgb() == previous.Colors[palette][key].ToArgb())
                    Colors[palette][key] = next.Colors[palette][key];
            if (SameGradient(this, previous, palette)) CopyGradient(next, palette);
            original = next.Copy(Name);
        }

        private static void UpgradeStoredPresets(List<ThemeDocument> library, ref int selected)
        {
            var presets = LoadPresets().ToDictionary(preset => preset.Name);
            foreach (string name in new[] { "Kontrast", "GTA", "Minecraft", "Diablo" })
            {
                var existing = library.FirstOrDefault(theme => theme.Name == name);
                if (existing != null) existing.ApplyPresetChanges(presets["System"], presets[name], "light");
            }

            var web = library.FirstOrDefault(theme => theme.Name == "Weltblick Web");
            var android = library.FirstOrDefault(theme => theme.Name == "Weltblick Android");
            var unified = android ?? web;
            if (unified == null) return;
            var active = selected >= 0 && selected < library.Count ? library[selected] : null;
            var former = LoadPresets("weltblick-presets-before-unification.json").ToDictionary(preset => preset.Name);
            var previous = former[unified.Name];
            var next = presets["Weltblick"];
            unified.Name = next.Name;
            foreach (string palette in Palettes) unified.ApplyPresetChanges(previous, next, palette);
            if (unified.Mode == previous.Mode) unified.Mode = next.Mode;

            if (web != null && android != null)
            {
                var oldWeb = former["Weltblick Web"];
                bool edited = Palettes.Any(palette => !SameGradient(web, oldWeb, palette) ||
                    Keys.Any(key => web.Colors[palette][key].ToArgb() != oldWeb.Colors[palette][key].ToArgb()));
                if (edited) web.Name = "Weltblick – eigene Kopie";
                else
                {
                    if (ReferenceEquals(active, web))
                    {
                        if (web.Mode != oldWeb.Mode) unified.Mode = web.Mode;
                        active = unified;
                    }
                    library.Remove(web);
                }
            }
            selected = active == null ? -1 : library.IndexOf(active);
        }

        internal static string WriteLibrary(List<ThemeDocument> entries, int selected)
        {
            var values = entries.Select(theme => {
                var entry = theme.ToObject(null);
                entry["reset"] = (theme.original ?? theme).ToObject(null);
                if (theme.CatalogId != null) entry["catalogId"] = theme.CatalogId;
                if (theme.PreviewApp != null) entry["previewApp"] = theme.PreviewApp;
                return entry;
            });
            string selectedCatalogId = selected >= 0 && selected < entries.Count ? entries[selected].CatalogId : null;
            return Json.Serialize(new { presetRevision = 3, selected = selected, selectedCatalogId = selectedCatalogId, entries = values.ToArray() });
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
