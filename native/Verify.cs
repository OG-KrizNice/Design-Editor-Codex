using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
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
            Directory.CreateDirectory(args[0]);
            string directory = args[0];
            string libraryPath = Path.Combine(directory, "test-library.json");
            string exported = Path.Combine(directory, "app-theme.json");
            var presets = ThemeDocument.LoadPresets();
            Require(presets.Count >= 13 && presets[0].Name == "Blurple Studio", "Die mitgelieferten Designs fehlen.");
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
        }
    }
}
