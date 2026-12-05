using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Design-Editor")]
[assembly: AssemblyProduct("Design-Editor")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]

namespace DesignEditor
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Design-Editor", "themes.json");
            Application.Run(new EditorForm(path));
        }
    }

    internal sealed class EditorForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        private const string Releases = "https://github.com/OG-KrizNice/Design-Editor-Codex/releases";
        private static readonly Color Canvas = Color.FromArgb(27, 29, 39);
        private static readonly Color Panel = Color.FromArgb(36, 38, 51);
        private static readonly Color ControlColor = Color.FromArgb(48, 51, 71);
        private static readonly Color Foreground = Color.FromArgb(241, 242, 248);
        private static readonly Color Accent = Color.FromArgb(137, 147, 255);
        private static readonly string[] Names = {
            "Hintergrund", "Flächen", "Eingaben und Karten", "Umrandung", "Akzent", "Text", "Sekundärtext",
            "Tastaturfokus", "Fehlertext", "Text auf Akzent", "Android-Statusleiste", "Symbole in der Statusleiste",
            "Android-Systemnavigation", "Symbole in der Systemnavigation"
        };
        private static readonly string[] ModeIds = { "light", "dark", "system" };
        private static readonly string[] ViewIds = { "desktop", "android", "browser" };

        private readonly string libraryPath;
        private readonly ThemeDocument baseline;
        private List<ThemeDocument> entries;
        private ThemeDocument theme;
        private int selected;
        private string palette;
        private bool updating;
        private readonly ListBox library = new ListBox();
        private readonly TextBox nameBox = new TextBox();
        private readonly Button remove;
        private readonly OptionPicker mode;
        private readonly OptionPicker editPalette;
        private readonly OptionPicker device;
        private readonly CheckBox gradientEnabled = new CheckBox();
        private readonly NumericUpDown angle = new NumericUpDown();
        private readonly FlowLayoutPanel stops = new FlowLayoutPanel();
        private readonly Button addStop;
        private readonly Dictionary<string, Button> swatches = new Dictionary<string, Button>();
        private readonly Label status = new Label();
        private readonly Label contrastText = new Label();
        private readonly PreviewSurface preview = new PreviewSurface();
        private readonly Timer timer = new Timer { Interval = 1200 };

        internal EditorForm(string path)
        {
            libraryPath = path;
            entries = ThemeDocument.LoadPresets();
            baseline = entries.First(theme => theme.Name == "System").Copy("Neues Theme");
            Text = "Design-Editor";
            ClientSize = new Size(1160, 770);
            MinimumSize = new Size(920, 600);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Canvas;
            ForeColor = Foreground;
            Font = new Font("Segoe UI", 10);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

            var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(18) };
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            Controls.Add(shell);
            var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var brand = Heading("Design-Editor", 24);
            brand.Dock = DockStyle.Fill;
            top.Controls.Add(brand, 0, 0);
            var actions = Row();
            actions.AutoSize = true;
            actions.Anchor = AnchorStyles.Right;
            actions.Controls.Add(Button("Updates prüfen", CheckForUpdate));
            actions.Controls.Add(Button("JSON öffnen", ImportTheme));
            actions.Controls.Add(Button("Theme exportieren", ExportTheme, true));
            top.Controls.Add(actions, 1, 0);
            shell.Controls.Add(top, 0, 0);

            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 238));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 308));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            shell.Controls.Add(content, 0, 1);
            var sidebar = Column();
            content.Controls.Add(sidebar, 0, 0);
            sidebar.Controls.Add(Heading("Meine Themes", 14));
            library.Size = new Size(204, 322);
            library.BackColor = ControlColor;
            library.ForeColor = Foreground;
            library.IntegralHeight = false;
            library.AccessibleName = "Meine Themes";
            library.SelectedIndexChanged += delegate {
                if (!updating && library.SelectedIndex >= 0) SelectTheme(library.SelectedIndex, true);
            };
            sidebar.Controls.Add(library);
            var removeRow = Row();
            remove = Button("×", RemoveTheme);
            remove.AccessibleName = "Ausgewähltes Theme entfernen";
            remove.AutoSize = false;
            remove.Width = 36;
            removeRow.Controls.Add(remove);
            removeRow.Controls.Add(Heading("Theme entfernen", 9));
            sidebar.Controls.Add(removeRow);
            sidebar.Controls.Add(Heading("Kopie benennen", 10));
            nameBox.MaxLength = 60;
            nameBox.Width = 204;
            nameBox.AccessibleName = "Name des neuen Themes";
            nameBox.BackColor = ControlColor;
            nameBox.ForeColor = Foreground;
            sidebar.Controls.Add(nameBox);
            sidebar.Controls.Add(Button("Theme hinzufügen", AddTheme, true));

            var controls = Column();
            content.Controls.Add(controls, 1, 0);
            controls.Controls.Add(Heading("Palette bearbeiten", 14));
            editPalette = Choice("Palette bearbeiten", "Hell", "Dunkel");
            editPalette.SelectedIndexChanged += delegate {
                if (updating || editPalette.SelectedIndex < 0) return;
                string value = ThemeDocument.Palettes[editPalette.SelectedIndex];
                if (Resolve() != value) theme.Mode = value;
                RefreshControls();
                Persist();
            };
            controls.Controls.Add(editPalette);
            gradientEnabled.Text = "Kopfzeilenverlauf";
            gradientEnabled.AutoSize = true;
            gradientEnabled.CheckedChanged += delegate { if (!updating) ToggleGradient(); };
            controls.Controls.Add(gradientEnabled);
            var gradientRow = Row();
            gradientRow.Controls.Add(Heading("Winkel", 9));
            angle.Maximum = 359;
            angle.Width = 61;
            angle.AccessibleName = "Verlaufswinkel in Grad";
            angle.ValueChanged += delegate {
                if (updating) return;
                HeaderGradient gradient;
                if (theme.Gradients.TryGetValue(palette, out gradient))
                {
                    gradient.Angle = (int)angle.Value;
                    Render();
                    Persist();
                }
            };
            gradientRow.Controls.Add(angle);
            addStop = Button("+ Farbstopp", AddStop);
            gradientRow.Controls.Add(addStop);
            controls.Controls.Add(gradientRow);
            stops.FlowDirection = FlowDirection.TopDown;
            stops.WrapContents = false;
            stops.AutoSize = true;
            stops.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            controls.Controls.Add(stops);
            for (int i = 0; i < ThemeDocument.Keys.Length; i++)
            {
                string key = ThemeDocument.Keys[i];
                var row = Row();
                var caption = new Label { Text = Names[i], Width = 172, Height = 28, TextAlign = ContentAlignment.MiddleLeft };
                row.Controls.Add(caption);
                var swatch = Button("", delegate { EditColor(key); });
                swatch.Width = 75;
                swatch.AutoSize = false;
                swatch.AccessibleName = Names[i];
                row.Controls.Add(swatch);
                swatches.Add(key, swatch);
                controls.Controls.Add(row);
            }
            controls.Controls.Add(Button("Palette zurücksetzen", ResetPalette));

            var stage = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
                Padding = new Padding(12), BackColor = Panel };
            stage.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            stage.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            stage.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            stage.RowStyles.Add(new RowStyle(SizeType.Absolute, 77));
            content.Controls.Add(stage, 2, 0);
            stage.Controls.Add(Heading("Live-Vorschau", 14), 0, 0);
            var options = Row();
            mode = Choice("Darstellungsmodus", "Hell", "Dunkel", "System");
            device = Choice("Vorschauplattform", "Desktop", "Android", "Browser");
            mode.Width = 100;
            device.Width = 120;
            options.Controls.Add(Heading("Modus", 9));
            options.Controls.Add(mode);
            options.Controls.Add(Heading("Ansicht", 9));
            options.Controls.Add(device);
            stage.Controls.Add(options, 0, 1);
            device.SelectedIndex = 0;
            device.SelectedIndexChanged += delegate { if (!updating) Render(); };
            mode.SelectedIndexChanged += delegate {
                if (updating || mode.SelectedIndex < 0) return;
                theme.Mode = ModeIds[mode.SelectedIndex];
                RefreshControls();
                Persist();
            };
            preview.Dock = DockStyle.Fill;
            preview.AccessibleName = "Beispielansicht für das gewählte Theme";
            stage.Controls.Add(preview, 0, 2);
            contrastText.Dock = DockStyle.Fill;
            contrastText.Padding = new Padding(1, 8, 1, 0);
            stage.Controls.Add(contrastText, 0, 3);
            status.Dock = DockStyle.Fill;
            status.TextAlign = ContentAlignment.MiddleLeft;
            shell.Controls.Add(status, 0, 2);

            LoadLibrary();
            SelectTheme(selected, false);
            timer.Tick += delegate { if (theme.Mode == "system" && Resolve() != palette) RefreshControls(); };
            timer.Start();
            FormClosed += delegate { timer.Dispose(); };
        }

        private static FlowLayoutPanel Column()
        {
            return new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12),
                Margin = new Padding(0, 0, 8, 0), FlowDirection = FlowDirection.TopDown,
                WrapContents = false, BackColor = Panel };
        }

        private static FlowLayoutPanel Row()
        {
            return new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false,
                Margin = new Padding(0, 2, 0, 2) };
        }

        private static Label Heading(string text, int size)
        {
            return new Label { Text = text, AutoSize = true, Font = new Font("Segoe UI", size, FontStyle.Bold),
                Margin = new Padding(0, 5, 6, 6), ForeColor = Foreground };
        }

        private static Button Button(string title, Action action, bool primary = false)
        {
            var button = new Button { AutoSize = true, Height = 30, MinimumSize = new Size(32, 30),
                Text = title, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false,
                BackColor = primary ? Accent : ControlColor, ForeColor = primary ? Canvas : Foreground };
            button.FlatAppearance.BorderColor = primary ? Accent : Color.FromArgb(105, 112, 145);
            button.Click += delegate { action(); };
            return button;
        }

        private static OptionPicker Choice(string label, params string[] choices)
        {
            return new OptionPicker(label, choices, ControlColor, Foreground);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int enabled = 1;
            if (DwmSetWindowAttribute(Handle, 20, ref enabled, sizeof(int)) != 0)
                DwmSetWindowAttribute(Handle, 19, ref enabled, sizeof(int));
        }

        private string Resolve()
        {
            if (theme.Mode != "system") return theme.Mode;
            object value = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1);
            return value is int && (int)value == 0 ? "dark" : "light";
        }

        private void LoadLibrary()
        {
            try
            {
                if (File.Exists(libraryPath))
                    entries = ThemeDocument.ReadLibrary(File.ReadAllText(libraryPath), out selected);
            }
            catch (Exception ex)
            {
                if (!FileError(ex)) throw;
                status.Text = "Die gespeicherte Sammlung konnte nicht gelesen werden.";
            }
        }

        private static bool FileError(Exception error)
        {
            return error is IOException || error is UnauthorizedAccessException || error is ArgumentException ||
                error is InvalidOperationException || error is FormatException;
        }

        private void Persist()
        {
            try { ThemeDocument.Save(libraryPath, ThemeDocument.WriteLibrary(entries, selected)); }
            catch (IOException ex) { status.Text = "Speichern fehlgeschlagen: " + ex.Message; }
            catch (UnauthorizedAccessException ex) { status.Text = "Speichern fehlgeschlagen: " + ex.Message; }
        }

        internal void SelectTheme(int index, bool persist)
        {
            selected = entries.Count == 0 ? -1 : Math.Max(0, Math.Min(index, entries.Count - 1));
            theme = selected < 0 ? baseline.Copy("Neues Theme") : entries[selected];
            updating = true;
            try
            {
                library.Items.Clear();
                library.Items.AddRange(entries.Select(entry => entry.Name).ToArray());
                library.SelectedIndex = selected;
                remove.Enabled = selected >= 0;
            }
            finally { updating = false; }
            RefreshControls();
            if (persist) Persist();
        }

        private void RefreshControls()
        {
            updating = true;
            try
            {
                palette = Resolve();
                editPalette.SelectedIndex = Array.IndexOf(ThemeDocument.Palettes, palette);
                mode.SelectedIndex = Array.IndexOf(ModeIds, theme.Mode);
                foreach (var pair in swatches) PaintSwatch(pair.Value, theme.Colors[palette][pair.Key]);
                RefreshGradient();
            }
            finally { updating = false; }
            Render();
        }

        private static void PaintSwatch(Button button, Color color)
        {
            button.Text = ThemeDocument.ColorHex(color);
            button.BackColor = color;
            button.ForeColor = PreviewSurface.Contrast(color, Color.White) >= 4.5 ? Color.White : Color.Black;
        }

        private void RefreshGradient()
        {
            foreach (Control control in stops.Controls.Cast<Control>().ToArray()) control.Dispose();
            HeaderGradient gradient;
            bool enabled = theme.Gradients.TryGetValue(palette, out gradient);
            gradientEnabled.Checked = enabled;
            angle.Enabled = enabled;
            addStop.Enabled = enabled && gradient.Stops.Count < 5;
            if (!enabled) return;
            angle.Value = gradient.Angle;
            for (int i = 0; i < gradient.Stops.Count; i++)
            {
                int index = i;
                var stop = gradient.Stops[index];
                bool inner = index > 0 && index < gradient.Stops.Count - 1;
                var row = Row();
                var swatch = Button("", delegate {
                    Color color;
                    if (!PickColor(stop.Color, out color)) return;
                    stop.Color = color;
                    RefreshControls();
                    Persist();
                });
                swatch.AccessibleName = "Verlaufsfarbe " + (index + 1);
                PaintSwatch(swatch, stop.Color);
                row.Controls.Add(swatch);
                var position = new NumericUpDown { Width = 64, Minimum = 0, Maximum = 100, Value = stop.Position, Enabled = inner };
                position.AccessibleName = "Prozentposition für Farbstopp " + (index + 1);
                position.ValueChanged += delegate {
                    if (updating || !inner) return;
                    int value = (int)position.Value;
                    if (value <= gradient.Stops[index - 1].Position || value >= gradient.Stops[index + 1].Position) return;
                    stop.Position = value;
                    Render();
                    Persist();
                };
                position.Validated += delegate { if (position.Value != stop.Position) position.Value = stop.Position; };
                row.Controls.Add(position);
                var delete = Button("×", delegate {
                    gradient.Stops.RemoveAt(index);
                    RefreshControls();
                    Persist();
                });
                delete.AutoSize = false;
                delete.Width = 35;
                delete.Enabled = inner;
                delete.AccessibleName = "Farbstopp " + (index + 1) + " entfernen";
                row.Controls.Add(delete);
                stops.Controls.Add(row);
            }
        }

        private void ToggleGradient()
        {
            if (gradientEnabled.Checked)
            {
                var colors = theme.Colors[palette];
                var gradient = new HeaderGradient();
                gradient.Stops.Add(new GradientStop { Position = 0, Color = colors["surface"] });
                gradient.Stops.Add(new GradientStop { Position = 100, Color = colors["primary"] });
                theme.Gradients[palette] = gradient;
            }
            else theme.Gradients.Remove(palette);
            RefreshControls();
            Persist();
        }

        private void AddStop()
        {
            var gradient = theme.Gradients[palette];
            if (gradient.Stops.Count >= 5) return;
            int largest = 0, index = 0;
            for (int i = 1; i < gradient.Stops.Count; i++)
            {
                int gap = gradient.Stops[i].Position - gradient.Stops[i - 1].Position;
                if (gap > largest) { largest = gap; index = i; }
            }
            if (largest < 2) return;
            var previous = gradient.Stops[index - 1];
            gradient.Stops.Insert(index, new GradientStop { Position = previous.Position + largest / 2, Color = previous.Color });
            RefreshControls();
            Persist();
        }

        private bool PickColor(Color original, out Color chosen)
        {
            using (var dialog = new ColorDialog { FullOpen = true, Color = original })
            {
                bool accepted = dialog.ShowDialog(this) == DialogResult.OK;
                chosen = dialog.Color;
                return accepted;
            }
        }

        private void EditColor(string key)
        {
            Color color;
            if (!PickColor(theme.Colors[palette][key], out color)) return;
            theme.Colors[palette][key] = color;
            PaintSwatch(swatches[key], color);
            Render();
            Persist();
        }

        private void ResetPalette()
        {
            theme.Colors[palette] = new Dictionary<string, Color>(baseline.Colors[palette]);
            theme.Gradients.Remove(palette);
            status.Text = "Palette zurückgesetzt.";
            RefreshControls();
            Persist();
        }

        private void AddTheme()
        {
            string name = ThemeDocument.DisplayName(nameBox.Text, "Eigenes Theme");
            entries.Add(theme.Copy(name));
            nameBox.Clear();
            status.Text = name + " hinzugefügt.";
            SelectTheme(entries.Count - 1, true);
        }

        private void RemoveTheme()
        {
            if (selected < 0) return;
            status.Text = entries[selected].Name + " entfernt.";
            entries.RemoveAt(selected);
            SelectTheme(selected, true);
        }

        internal void ImportFile(string path)
        {
            if (new FileInfo(path).Length > 64 * 1024) throw new FormatException("Die Datei darf höchstens 64 KB groß sein.");
            var item = ThemeDocument.Read(File.ReadAllText(path), palette, baseline, Path.GetFileNameWithoutExtension(path));
            entries.Add(item);
            status.Text = item.Name + " hinzugefügt.";
            SelectTheme(entries.Count - 1, true);
        }

        private void ImportTheme()
        {
            using (var dialog = new OpenFileDialog { Filter = "Theme-JSON (*.json)|*.json", CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { ImportFile(dialog.FileName); }
                catch (Exception ex)
                {
                    if (!FileError(ex)) throw;
                    MessageBox.Show(this, ex.Message, "Theme konnte nicht geladen werden", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        internal void ExportFile(string path)
        {
            ThemeDocument.Save(path, theme.Export(Resolve()));
            status.Text = Path.GetFileName(path) + " gespeichert.";
        }

        private void ExportTheme()
        {
            using (var dialog = new SaveFileDialog { Filter = "Theme-JSON (*.json)|*.json", FileName = "app-theme.json",
                AddExtension = true, DefaultExt = "json", OverwritePrompt = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { ExportFile(dialog.FileName); }
                catch (IOException ex) { MessageBox.Show(this, ex.Message, "Theme-Export", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                catch (UnauthorizedAccessException ex) { MessageBox.Show(this, ex.Message, "Theme-Export", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        private async void CheckForUpdate()
        {
            status.Text = "GitHub wird nach einem Update gefragt …";
            try
            {
                using (var client = new WebClient())
                {
                    client.Headers[HttpRequestHeader.UserAgent] = "Design-Editor";
                    var json = await client.DownloadStringTaskAsync(
                        "https://api.github.com/repos/OG-KrizNice/Design-Editor-Codex/releases/latest");
                    if (IsDisposed) return;
                    var release = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                    object tag;
                    Version newest;
                    if (!release.TryGetValue("tag_name", out tag) || !Version.TryParse(Convert.ToString(tag).TrimStart('v'), out newest))
                        throw new FormatException("GitHub hat keine gültige Version geliefert.");
                    var running = typeof(Program).Assembly.GetName().Version;
                    var current = new Version(running.Major, running.Minor, running.Build);
                    if (newest <= current) { status.Text = "Du verwendest die aktuelle Version."; return; }
                    status.Text = "Version " + newest + " ist verfügbar.";
                    if (MessageBox.Show(this, "GitHub-Release öffnen?", status.Text,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        Process.Start(Releases + "/latest");
                }
            }
            catch (Exception ex)
            {
                if (!(ex is WebException || ex is FormatException || ex is ArgumentException ||
                    ex is System.ComponentModel.Win32Exception)) throw;
                if (!IsDisposed) status.Text = "Update-Prüfung derzeit nicht verfügbar.";
            }
        }

        private void Render()
        {
            var colors = theme.Colors[palette];
            HeaderGradient gradient;
            theme.Gradients.TryGetValue(palette, out gradient);
            preview.ShowTheme(colors, gradient, ViewIds[Math.Max(0, device.SelectedIndex)]);
            var checks = new[] {
                Check(colors, "Text", "text", "surface", 4.5),
                Check(colors, "Sekundärtext", "muted", "surface", 4.5),
                Check(colors, "Akzenttext", "onPrimary", "primary", 4.5),
                Check(colors, "Fokus", "focus", "surface", 3),
                Check(colors, "Fehlertext", "error", "surface", 4.5),
                Check(colors, "Statusleiste", "onStatusBar", "statusBar", 3),
                Check(colors, "Navigation", "onNavigationBar", "navigationBar", 3)
            };
            contrastText.Text = "Kontrast\r\n" + String.Join("  ·  ", checks);
        }

        private static string Check(Dictionary<string, Color> colors, string label, string ink, string surface, double minimum)
        {
            double ratio = PreviewSurface.Contrast(colors[ink], colors[surface]);
            return label + " " + ratio.ToString("0.0") + ":1" + (ratio < minimum ? " (niedrig)" : "");
        }
    }

    internal sealed class OptionPicker : UserControl
    {
        private readonly Button trigger;
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly string[] choices;
        private int selected = -1;
        internal event EventHandler SelectedIndexChanged;

        internal OptionPicker(string label, string[] items, Color background, Color foreground)
        {
            choices = items;
            AccessibleName = label;
            Size = new Size(130, 30);
            trigger = new Button { Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = background,
                ForeColor = foreground, UseVisualStyleBackColor = false, TextAlign = ContentAlignment.MiddleLeft,
                AccessibleName = label };
            trigger.FlatAppearance.BorderColor = Color.FromArgb(105, 112, 145);
            Controls.Add(trigger);
            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                menu.Items.Add(items[i], null, delegate { SelectedIndex = index; });
            }
            trigger.Click += delegate { menu.Show(trigger, new Point(0, trigger.Height)); };
        }

        internal int SelectedIndex
        {
            get { return selected; }
            set
            {
                if (value == selected || value < 0 || value >= choices.Length) return;
                selected = value;
                trigger.Text = choices[value] + "  ▾";
                trigger.AccessibleDescription = trigger.Text;
                for (int i = 0; i < menu.Items.Count; i++)
                    ((ToolStripMenuItem)menu.Items[i]).Checked = i == value;
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) menu.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class PreviewSurface : Control
    {
        private Dictionary<string, Color> colors;
        private HeaderGradient gradient;
        private string device;

        internal PreviewSurface()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.FromArgb(27, 29, 39);
        }

        internal void ShowTheme(Dictionary<string, Color> palette, HeaderGradient header, string view)
        {
            colors = palette;
            gradient = header;
            device = view;
            Invalidate();
        }

        private static double Linear(double value)
        {
            value /= 255;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        private static double Luminance(Color color)
        {
            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }

        internal static double Contrast(Color a, Color b)
        {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        private static void Fill(Graphics drawing, Rectangle area, Color color)
        {
            using (var brush = new SolidBrush(color)) drawing.FillRectangle(brush, area);
        }

        private static void Outline(Graphics drawing, Rectangle area, Color color)
        {
            using (var pen = new Pen(color)) drawing.DrawRectangle(pen, area);
        }

        private void Say(Graphics drawing, string text, Rectangle area, Color color, int size, bool bold = false)
        {
            using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(drawing, text, font, area, color,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (colors == null || Width < 200 || Height < 260) return;
            Graphics drawing = e.Graphics;
            bool android = device == "android";
            int width = android ? Math.Min(338, Width - 8) : Width - 8;
            int height = android ? Math.Min(510, Height - 8) : Height - 8;
            var window = new Rectangle((Width - width) / 2, (Height - height) / 2, width, height);
            Fill(drawing, window, colors["background"]);
            int headerY = window.Y;
            if (android)
            {
                Fill(drawing, new Rectangle(window.X, headerY, width, 25), colors["statusBar"]);
                Say(drawing, "9:41", new Rectangle(window.X + 11, headerY, 70, 25), colors["onStatusBar"], 9);
                Say(drawing, "◕  ▰", new Rectangle(window.Right - 48, headerY, 42, 25), colors["onStatusBar"], 9);
                headerY += 25;
            }
            var title = new Rectangle(window.X, headerY, width, 51);
            Color headerInk = colors["text"];
            if (gradient == null) Fill(drawing, title, colors["surface"]);
            else
            {
                using (var brush = new LinearGradientBrush(title, Color.Black, Color.White, gradient.Angle - 90))
                {
                    brush.InterpolationColors = new ColorBlend {
                        Colors = gradient.Stops.Select(stop => stop.Color).ToArray(),
                        Positions = gradient.Stops.Select(stop => stop.Position / 100f).ToArray()
                    };
                    drawing.FillRectangle(brush, title);
                }
                var candidates = new[] { colors["text"], colors["onPrimary"] };
                headerInk = candidates.OrderByDescending(color => gradient.Stops.Min(stop => Contrast(color, stop.Color))).First();
            }
            Say(drawing, device == "browser" ? "Meine App  ·  meine-app.local" : "Meine App",
                new Rectangle(title.X + 14, title.Y, title.Width - 24, title.Height), headerInk, 12, true);
            int navigation = android ? 0 : width > 385 ? 113 : 88;
            if (!android)
            {
                var side = new Rectangle(window.X, title.Bottom, navigation, window.Bottom - title.Bottom - 23);
                Fill(drawing, side, colors["navigationBar"]);
                var current = new Rectangle(side.X + 8, side.Y + 13, side.Width - 16, 34);
                Fill(drawing, current, colors["primary"]);
                Say(drawing, "Übersicht", new Rectangle(current.X + 5, current.Y, current.Width - 8, current.Height),
                    colors["onPrimary"], 9);
                Say(drawing, "Sammlung", new Rectangle(side.X + 13, side.Y + 55, side.Width - 15, 30), colors["onNavigationBar"], 9);
            }
            var body = new Rectangle(window.X + navigation + 13, title.Bottom + 13,
                width - navigation - 26, window.Bottom - title.Bottom - (android ? 85 : 46));
            Fill(drawing, body, colors["surface"]);
            Outline(drawing, body, colors["line"]);
            int x = body.X + 14, y = body.Y + 10, space = body.Width - 28;
            Say(drawing, "Übersicht", new Rectangle(x, y, space, 29), colors["text"], 15, true);
            Say(drawing, "Zuletzt gespeicherte Elemente", new Rectangle(x, y + 32, space, 22), colors["muted"], 9);
            if (body.Height > 127)
            {
                var card = new Rectangle(x, y + 62, space, 53);
                Fill(drawing, card, colors["raised"]);
                Outline(drawing, card, colors["line"]);
                Say(drawing, "Meine Sammlung", new Rectangle(x + 9, card.Y + 2, space - 18, 24), colors["text"], 10, true);
                Say(drawing, "3 gespeicherte Einträge", new Rectangle(x + 9, card.Y + 26, space - 18, 22), colors["muted"], 9);
            }
            if (body.Height > 233)
            {
                var field = new Rectangle(x, y + 132, space, 31);
                Fill(drawing, field, colors["raised"]);
                Outline(drawing, field, colors["focus"]);
                Say(drawing, "Element suchen", new Rectangle(x + 8, field.Y, space - 16, 31), colors["muted"], 9);
                var button = new Rectangle(x, y + 176, 89, 34);
                Fill(drawing, button, colors["primary"]);
                Say(drawing, "Speichern", new Rectangle(x + 9, button.Y, 75, 34), colors["onPrimary"], 9, true);
            }
            if (android)
            {
                Fill(drawing, new Rectangle(window.X, window.Bottom - 54, width, 53), colors["navigationBar"]);
                Say(drawing, "Übersicht      Sammlung      Einstellungen",
                    new Rectangle(window.X + 12, window.Bottom - 50, width - 24, 26), colors["onNavigationBar"], 9);
                Fill(drawing, new Rectangle(window.X + width / 2 - 30, window.Bottom - 12, 60, 4), colors["onNavigationBar"]);
            }
            else
            {
                Fill(drawing, new Rectangle(window.X, window.Bottom - 23, width, 22), colors["surface"]);
                Say(drawing, "Bereit", new Rectangle(window.X + 10, window.Bottom - 23, 80, 22), colors["muted"], 9);
            }
            Outline(drawing, window, colors["line"]);
        }
    }
}
