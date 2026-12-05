using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace DesignEditor
{
    internal static class Verify
    {
        private static void Require(bool expected, string message)
        {
            if (!expected) throw new InvalidOperationException(message);
        }

        private static IEnumerable<Control> Descendants(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                yield return child;
                foreach (Control next in Descendants(child)) yield return next;
            }
        }

        private static T ControlNamed<T>(EditorForm form, string name) where T : Control
        {
            return Descendants(form).OfType<T>().Single(control => control.AccessibleName == name);
        }

        private static void Capture(EditorForm form, string path)
        {
            form.Update();
            using (var picture = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(picture, new Rectangle(0, 0, picture.Width, picture.Height));
                picture.Save(path, ImageFormat.Png);
            }
        }

        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--website")
            {
                VerifyWebsite(args[1]);
                return;
            }
            if (args.Length == 2 && args[0] == "--website-smoke")
            {
                Uri url;
                Require(WebsiteImporter.TryReadAddress(args[1], out url), "Die Website-Adresse wurde abgelehnt.");
                var defaults = ThemeDocument.LoadPresets().First(item => item.Name == "System");
                var theme = WebsiteImporter.ReadAsync(url, defaults, CancellationToken.None).GetAwaiter().GetResult();
                Console.WriteLine("OK: " + theme.Name + " · Hell " + ThemeDocument.ColorHex(theme.Colors["light"]["background"])
                    + " · Akzent " + ThemeDocument.ColorHex(theme.Colors["light"]["primary"]));
                return;
            }
            Directory.CreateDirectory(args[0]);
            string directory = args[0];
            string libraryPath = Path.Combine(directory, "test-library.json");
            string exported = Path.Combine(directory, "app-theme.json");
            var presets = ThemeDocument.LoadPresets();
            Require(presets.Count >= 12 && presets[0].Name == "Blurple Studio", "Die mitgelieferten Designs fehlen.");
            var baseline = presets.First(theme => theme.Name == "System");
            var legacy = ThemeDocument.Read("{\"background\":\"#331155\"}", "dark", baseline, "Alt");
            Require(ThemeDocument.ColorHex(legacy.Colors["dark"]["background"]) == "#331155", "Altes JSON wurde falsch gelesen.");
            try
            {
                ThemeDocument.Read("{\"version\":2}", "dark", baseline, "Test");
                throw new InvalidOperationException("Eine fremde Theme-Version wurde angenommen.");
            }
            catch (FormatException) { }
            Require(PreviewSurface.Contrast(Color.Black, Color.White) == 21, "Kontrastwert weicht ab.");

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new EditorForm(libraryPath))
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-16000, -16000);
                form.Show();
                Application.DoEvents();
                var mode = ControlNamed<OptionPicker>(form, "Darstellungsmodus");
                var device = ControlNamed<OptionPicker>(form, "Vorschauplattform");
                var angle = ControlNamed<NumericUpDown>(form, "Verlaufswinkel in Grad");
                mode.SelectedIndex = 0;
                Capture(form, Path.Combine(directory, "00-vorlage.png"));
                mode.SelectedIndex = 1;
                angle.Value = 240;
                Descendants(form).OfType<Button>().Single(button => button.Text == "+ Farbstopp").PerformClick();
                ControlNamed<TextBox>(form, "Hex-Hintergrund").Text = "#2D3142";
                ControlNamed<TextBox>(form, "Hex-Verlaufsfarbe 2").Text = "B48572";
                ControlNamed<TextBox>(form, "Hex-Hintergrund").Text = "#XX3142";
                Capture(form, Path.Combine(directory, "01-verlauf.png"));
                device.SelectedIndex = 1;
                Capture(form, Path.Combine(directory, "02-android.png"));
                Descendants(form).OfType<Button>().Single(button => button.Text == "Theme hinzufügen").PerformClick();
                form.ExportFile(exported);
                Capture(form, Path.Combine(directory, "03-export.png"));
                var roundTrip = ThemeDocument.Read(File.ReadAllText(exported), "dark", baseline, "Test");
                Require(roundTrip.Name == "Eigenes Theme" && roundTrip.Mode == "dark" &&
                    roundTrip.Gradients["dark"].Angle == 240 && roundTrip.Gradients["dark"].Stops.Count == 4,
                    "Die bearbeitete Palette wurde nicht verlustfrei exportiert.");
                Require(ThemeDocument.ColorHex(roundTrip.Colors["dark"]["background"]) == "#2d3142" &&
                    ThemeDocument.ColorHex(roundTrip.Gradients["dark"].Stops[1].Color) == "#b48572",
                    "Manuelle Hexwerte wurden nicht angewendet oder eine ungültige Eingabe hat die Palette überschrieben.");
                Require(File.ReadAllText(exported).Contains("\"statusBar\""), "Statusleistenfarben fehlen.");
                form.ImportFile(exported);
                ControlNamed<Button>(form, "Ausgewähltes Theme entfernen").PerformClick();
                int active;
                List<ThemeDocument> entries = ThemeDocument.ReadLibrary(File.ReadAllText(libraryPath), out active);
                Require(entries.Count == presets.Count + 1 && entries[active].Name == "Eigenes Theme",
                    "Import, Entfernen oder aktive Auswahl wurde nicht gespeichert.");
                form.Close();
            }
            using (var restarted = new EditorForm(libraryPath))
                Require(ControlNamed<ListBox>(restarted, "Meine Themes").SelectedItem.ToString() == "Eigenes Theme",
                    "Die Sammlung wurde beim Neustart nicht wiederhergestellt.");
            Console.WriteLine("OK: Vorlagen, Legacy-Import, Modus, Verlauf, Export, App-Neustart und native Vorschau.");
            VerifyPaletteReset(directory, presets);
            VerifyPresetUpgrade(presets);
        }

        private static void VerifyPresetUpgrade(List<ThemeDocument> presets)
        {
            var gta = presets.First(theme => theme.Name == "GTA").Copy("GTA");
            gta.Colors["light"] = new Dictionary<string, Color>(presets.First(theme => theme.Name == "System").Colors["light"]);
            gta.Colors["light"]["focus"] = ColorTranslator.FromHtml("#113355");
            gta.Gradients.Remove("light");
            var oldWeltblick = ThemeDocument.LoadPresets("weltblick-presets-before-unification.json");
            var web = oldWeltblick.First(theme => theme.Name == "Weltblick Web");
            var android = oldWeltblick.First(theme => theme.Name == "Weltblick Android");
            var json = new JavaScriptSerializer();
            Func<ThemeDocument[], string> legacy = themes => json.Serialize(new {
                selected = 1, entries = themes.Select(theme => json.DeserializeObject(theme.Export(null))).ToArray()
            });
            int selected;
            var migrated = ThemeDocument.ReadLibrary(legacy(new[] { gta, web, android }), out selected);
            Require(migrated.Count == 2 && migrated[selected].Name == "Weltblick" &&
                ThemeDocument.ColorHex(migrated[selected].Colors["light"]["primary"]) == "#225942" &&
                ThemeDocument.ColorHex(migrated[selected].Colors["dark"]["primary"]) == "#a2dfb6",
                "Weltblick-Vorlagen oder ihre Auswahl wurden nicht korrekt zusammengeführt.");
            Require(ThemeDocument.ColorHex(migrated[0].Colors["light"]["background"]) == "#f6edf7" &&
                ThemeDocument.ColorHex(migrated[0].Colors["light"]["focus"]) == "#113355" &&
                migrated[0].Gradients.ContainsKey("light"), "Die Migration muss die Hellvorlage ergänzen und eigene Werte erhalten.");
            migrated[0].ResetPalette("light");
            Require(ThemeDocument.ColorHex(migrated[0].Colors["light"]["focus"]) == "#006b62",
                "GTA-Hell muss auf seine neue Vorlage zurückgesetzt werden.");
            web.Mode = "dark";
            migrated = ThemeDocument.ReadLibrary(legacy(new[] { gta, web, android }), out selected);
            Require(migrated[selected].Name == "Weltblick" && migrated[selected].Mode == "dark",
                "Der bisherige Darstellungsmodus von Weltblick wurde beim Zusammenführen verloren.");
            web.Colors["light"]["primary"] = ColorTranslator.FromHtml("#aa3355");
            migrated = ThemeDocument.ReadLibrary(legacy(new[] { gta, web, android }), out selected);
            Require(migrated[selected].Name == "Weltblick – eigene Kopie" &&
                ThemeDocument.ColorHex(migrated[selected].Colors["light"]["primary"]) == "#aa3355" &&
                migrated.Count(theme => theme.Name == "Weltblick") == 1, "Ein manuell angepasstes Weltblick-Theme ging verloren.");
            Console.WriteLine("OK: Neue Hellvorlagen, gemeinsame Weltblick-Palette und Übernahme älterer Sammlungen.");
        }

        private static void VerifyPaletteReset(string directory, List<ThemeDocument> presets)
        {
            string libraryPath = Path.Combine(directory, "palette-reset-library.json");
            string exported = Path.Combine(directory, "palette-reset-result.json");
            var baseline = presets.First(item => item.Name == "System");
            var assistant = presets.First(item => item.Name == "Sprachassistent");
            var affected = assistant.Copy(assistant.Name);
            affected.Mode = "dark";
            affected.Colors["dark"] = new Dictionary<string, Color>(baseline.Colors["dark"]);
            affected.Colors["light"]["background"] = ColorTranslator.FromHtml("#aabbcc");

            var json = new JavaScriptSerializer();
            ThemeDocument.Save(libraryPath, json.Serialize(new {
                selected = 0, entries = new[] { json.DeserializeObject(affected.Export(null)) }
            }));
            ResetThroughEditor(libraryPath, exported);
            var repaired = ThemeDocument.Read(File.ReadAllText(exported), "dark", baseline, "Test");
            Require(ThemeDocument.ColorHex(repaired.Colors["dark"]["background"]) == "#131713" &&
                ThemeDocument.ColorHex(repaired.Colors["dark"]["primary"]) == "#cbf975",
                "Sprachassistent muss sein eigenes Dunkelgrün wiederherstellen.");
            Require(ThemeDocument.ColorHex(repaired.Colors["light"]["background"]) == "#aabbcc" &&
                repaired.Mode == "dark", "Beim Zurücksetzen wurden die andere Palette oder der Modus verändert.");

            var imported = presets[0].Copy("Importiertes Design");
            imported.Mode = "dark";
            imported.Colors["dark"]["primary"] = ColorTranslator.FromHtml("#b182ce");
            imported.Gradients["dark"].Angle = 174;
            string importPath = Path.Combine(directory, "palette-reset-import.json");
            ThemeDocument.Save(importPath, imported.Export("dark"));
            using (var form = new EditorForm(libraryPath)) form.ImportFile(importPath);

            int selected;
            var entries = ThemeDocument.ReadLibrary(File.ReadAllText(libraryPath), out selected);
            entries[selected].Colors["dark"]["primary"] = Color.Black;
            entries[selected].Gradients.Remove("dark");
            ThemeDocument.Save(libraryPath, ThemeDocument.WriteLibrary(entries, selected));
            ResetThroughEditor(libraryPath, exported);
            string result = File.ReadAllText(exported);
            var restored = ThemeDocument.Read(result, "dark", baseline, "Test");
            Require(ThemeDocument.ColorHex(restored.Colors["dark"]["primary"]) == "#b182ce" &&
                restored.Gradients["dark"].Angle == 174 && !result.Contains("\"reset\""),
                "Ein importiertes Theme hat nach dem Neustart seine Originalfarben oder seinen Verlauf verloren.");
            Console.WriteLine("OK: Altes Sprachassistent-Dunkel repariert, Hell erhalten und Import mit Originalverlauf zurückgesetzt.");
        }

        private static void ResetThroughEditor(string libraryPath, string destination)
        {
            using (var form = new EditorForm(libraryPath))
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-16000, -16000);
                form.Show();
                Application.DoEvents();
                var button = Descendants(form).OfType<Button>().Single(item => item.Text == "Palette zurücksetzen");
                ((ScrollableControl)button.Parent).ScrollControlIntoView(button);
                button.PerformClick();
                form.ExportFile(destination);
                form.Close();
            }
        }

        private static void VerifyWebsite(string address)
        {
            Uri url, rejected;
            Require(WebsiteImporter.TryReadAddress(address, out url), "Die Website-Adresse wurde abgelehnt.");
            Require(!WebsiteImporter.TryReadAddress("file:///C:/Windows/win.ini", out rejected) &&
                !WebsiteImporter.TryReadAddress("https://name:secret@example.com", out rejected),
                "Datei-URLs oder Adressen mit Zugangsdaten wurden angenommen.");
            var baseline = ThemeDocument.LoadPresets().First(item => item.Name == "System");
            string directory = Path.Combine(Path.GetTempPath(), "DesignEditor-WebsiteUI-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "library.json");
            string exported = Path.Combine(directory, "website.json");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            ThemeDocument theme;
            using (var form = new EditorForm(path))
            using (var timer = new System.Windows.Forms.Timer { Interval = 60 })
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-16000, -16000);
                form.Show();
                Application.DoEvents();
                var starter = Descendants(form).OfType<Button>().Single(button => button.Text == "Website importieren");
                var list = ControlNamed<ListBox>(form, "Meine Themes");
                int before = list.Items.Count;
                bool submitted = false;
                timer.Tick += delegate {
                    var dialog = Application.OpenForms.Cast<Form>().FirstOrDefault(candidate =>
                        candidate.Text == "Website als Theme importieren");
                    if (dialog == null) return;
                    timer.Stop();
                    Descendants(dialog).OfType<TextBox>().Single().Text = url.AbsoluteUri;
                    dialog.AcceptButton.PerformClick();
                    submitted = true;
                };
                timer.Start();
                starter.PerformClick();
                Require(submitted, "Die URL wurde nicht im Eingabedialog übernommen.");
                var watch = Stopwatch.StartNew();
                while (starter.Text == "Import abbrechen" && watch.Elapsed < TimeSpan.FromSeconds(37))
                {
                    Application.DoEvents();
                    Thread.Sleep(35);
                }
                Require(list.Items.Count == before + 1,
                    "Der Import hat keinen Eintrag in der Sammlung angelegt. " +
                    String.Join(" ", Descendants(form).OfType<Label>().Select(label => label.Text)
                        .Where(text => text.StartsWith("Website-Import"))));
                form.ExportFile(exported);
                theme = ThemeDocument.Read(File.ReadAllText(exported), "dark", baseline, "Test");
                form.Close();
            }
            Require(theme.Name == "Design-Editor Farbtest" && theme.Mode == "system", "Titel oder Modus fehlt.");
            Require(ThemeDocument.ColorHex(theme.Colors["light"]["background"]) == "#faf0e6" &&
                ThemeDocument.ColorHex(theme.Colors["dark"]["background"]) == "#111e27", "Beide Webseitenpaletten fehlen.");
            Require(ThemeDocument.ColorHex(theme.Colors["light"]["primary"]) == "#824632" &&
                ThemeDocument.ColorHex(theme.Colors["dark"]["primary"]) == "#83bbc2", "Akzentfarbe weicht ab.");
            Require(theme.Gradients["light"].Angle == 90 && theme.Gradients["light"].Stops.Count == 3,
                "Der sichtbare Kopfzeilenverlauf fehlt.");
            var reopened = ThemeDocument.Read(theme.Export("dark"), "dark", baseline, "Test");
            Require(reopened.Gradients["light"].Stops[1].Position == 60 &&
                ThemeDocument.ColorHex(reopened.Colors["dark"]["statusBar"]) == "#18323c",
                "Der Website-Import ist nach JSON-Export unvollständig.");
            Console.WriteLine("OK: URL-Dialog, Theme-Sammlung, Website-Titel, Hell/Dunkel, Akzent, Verlauf und JSON-Export.");
        }
    }
}
