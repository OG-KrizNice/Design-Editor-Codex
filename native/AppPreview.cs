using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace DesignEditor
{
    internal sealed class AppPreview : IDisposable
    {
        private readonly Dictionary<string, PreviewSite> sites = new Dictionary<string, PreviewSite>();
        private readonly string profile = Path.Combine(Path.GetTempPath(), "DesignEditor-Web-" + Guid.NewGuid().ToString("N"));
        private WebsiteImporter.DevTools page;
        private Process browser;
        private string current;

        internal static bool Available
        {
            get
            {
                using (var stream = typeof(AppPreview).Assembly.GetManifestResourceStream("app-previews.zip"))
                    return stream != null;
            }
        }

        internal static bool Includes(string app)
        {
            using (var stream = typeof(AppPreview).Assembly.GetManifestResourceStream("app-previews.zip"))
            {
                if (stream == null) return false;
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
                    return archive.GetEntry(app + "/index.html") != null;
            }
        }

        private PreviewSite ResolveSite(string app)
        {
            PreviewSite site;
            if (sites.TryGetValue(app, out site)) return site;
            var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            using (var stream = typeof(AppPreview).Assembly.GetManifestResourceStream("app-previews.zip"))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                string prefix = app + "/";
                foreach (var entry in archive.Entries)
                {
                    if (!entry.FullName.StartsWith(prefix, StringComparison.Ordinal)) continue;
                    using (var input = entry.Open())
                    using (var buffer = new MemoryStream())
                    {
                        input.CopyTo(buffer);
                        files.Add(entry.FullName.Substring(prefix.Length), buffer.ToArray());
                    }
                }
            }
            if (!files.ContainsKey("index.html")) throw new InvalidOperationException("Die App-Oberfläche fehlt im Build.");
            site = new PreviewSite(files);
            sites.Add(app, site);
            return site;
        }

        private async Task Connect(CancellationToken cancellation)
        {
            string executable = WebsiteImporter.FindBrowser();
            if (executable == null) throw new InvalidOperationException("Die App-Vorschau benötigt Edge oder Chrome.");
            Directory.CreateDirectory(profile);
            browser = Process.Start(new ProcessStartInfo {
                FileName = executable, UseShellExecute = false, CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                Arguments = "--headless --disable-gpu --disable-extensions --disable-background-networking " +
                    "--no-first-run --no-default-browser-check --remote-debugging-address=127.0.0.1 --remote-debugging-port=0 " +
                    "--host-resolver-rules=\"MAP * ~NOTFOUND, EXCLUDE 127.0.0.1\" --user-data-dir=\"" + profile + "\" about:blank"
            });
            page = new WebsiteImporter.DevTools(4 * 1024 * 1024);
            await page.ConnectAsync(browser, profile, cancellation).ConfigureAwait(false);
            await page.SendAsync("Network.enable", new { }, cancellation).ConfigureAwait(false);
            await page.SendAsync("Network.setBlockedURLs", new { urls = new[] { "https://*" } }, cancellation).ConfigureAwait(false);
        }

        internal async Task<Bitmap> RenderAsync(string app, string mode, string json, bool narrow, CancellationToken cancellation)
        {
            var site = ResolveSite(app);
            if (page == null) await Connect(cancellation).ConfigureAwait(false);
            int width = narrow ? 420 : 1000, height = narrow ? 730 : 680;
            await page.SendAsync("Emulation.setDeviceMetricsOverride",
                new { width = width, height = height, deviceScaleFactor = 1, mobile = false }, cancellation).ConfigureAwait(false);
            if (current != app)
            {
                await page.NavigateAsync(site.Url, cancellation).ConfigureAwait(false);
                while (!Equals(await page.EvaluateAsync("location.origin === '" + site.Origin +
                    "' && typeof window.designEditorRefresh === 'function'", cancellation).ConfigureAwait(false), true))
                    await Task.Delay(70, cancellation).ConfigureAwait(false);
                if (app == "weltblick")
                    while (!Equals(await page.EvaluateAsync("!!document.querySelector('#view .card')", cancellation)
                        .ConfigureAwait(false), true))
                        await Task.Delay(70, cancellation).ConfigureAwait(false);
                if (app == "kartenarchiv")
                    await OpenSampleProject(cancellation).ConfigureAwait(false);
                current = app;
            }
            await page.EvaluateAsync("window.designEditorTheme = " + json + "; window.designEditorTheme.mode = '" + mode +
                "'; window.designEditorTheme.gradients ||= {}; window.designEditorRefresh(); " +
                "new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))",
                cancellation, true).ConfigureAwait(false);
            var screenshot = await page.SendAsync("Page.captureScreenshot", new { format = "jpeg", quality = 87, fromSurface = true },
                cancellation).ConfigureAwait(false);
            using (var bytes = new MemoryStream(Convert.FromBase64String((string)screenshot["data"])))
            using (var image = Image.FromStream(bytes))
                return new Bitmap(image);
        }

        private async Task OpenSampleProject(CancellationToken cancellation)
        {
            const string projectButton = "Array.from(document.querySelectorAll('.project-list button')).find(b => b.textContent.trim() === 'Kartenarchiv öffnen')";
            if (Equals(await page.EvaluateAsync("!!document.querySelector('.app .archive-heading')", cancellation)
                .ConfigureAwait(false), true)) return;
            await WaitUntil("!!document.querySelector('.project-start .hint, .project-list li')", cancellation).ConfigureAwait(false);
            if (!Equals(await page.EvaluateAsync("!!(" + projectButton + ")", cancellation).ConfigureAwait(false), true))
            {
                await page.EvaluateAsync("document.querySelector('.project-start .panel-heading button').click()", cancellation)
                    .ConfigureAwait(false);
                await WaitUntil("!!document.querySelector('dialog[open] input[name=name]')", cancellation).ConfigureAwait(false);
                await page.EvaluateAsync("document.querySelector('dialog[open] input[name=name]').value = 'Beispieltour';" +
                    " document.querySelector('dialog[open] form').requestSubmit()", cancellation).ConfigureAwait(false);
                await WaitUntil("!!(" + projectButton + ")", cancellation).ConfigureAwait(false);
            }
            await page.EvaluateAsync("(" + projectButton + ").click()", cancellation).ConfigureAwait(false);
            await WaitUntil("!!document.querySelector('.app .workspace')", cancellation).ConfigureAwait(false);
        }

        private async Task WaitUntil(string expression, CancellationToken cancellation)
        {
            while (!Equals(await page.EvaluateAsync(expression, cancellation).ConfigureAwait(false), true))
                await Task.Delay(70, cancellation).ConfigureAwait(false);
        }

        public void Dispose()
        {
            if (page != null)
            {
                page.CloseBrowserAsync().GetAwaiter().GetResult();
                page.Dispose();
            }
            if (browser != null)
            {
                try { if (!browser.HasExited && !browser.WaitForExit(700)) { browser.Kill(); browser.WaitForExit(1000); } }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
                browser.Dispose();
            }
            foreach (var site in sites.Values) site.Dispose();
            WebsiteImporter.RemoveProfile(profile);
        }

        private sealed class PreviewSite : IDisposable
        {
            private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly Dictionary<string, byte[]> files;
            internal string Origin { get; private set; }
            internal string Url { get { return Origin + "/"; } }

            internal PreviewSite(Dictionary<string, byte[]> files)
            {
                this.files = files;
                listener.Start();
                Origin = "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port;
                Serve();
            }

            private async void Serve()
            {
                try
                {
                    while (true)
                    {
                        var client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                        Respond(client);
                    }
                }
                catch (SocketException) { }
                catch (ObjectDisposedException) { }
            }

            private async void Respond(TcpClient client)
            {
                using (client)
                using (var stream = client.GetStream())
                using (var reader = new StreamReader(stream, Encoding.ASCII))
                {
                    try
                    {
                        string request = await reader.ReadLineAsync().ConfigureAwait(false);
                        if (request == null) return;
                        for (int count = 0; count < 60; count++)
                        {
                            if (String.IsNullOrEmpty(await reader.ReadLineAsync().ConfigureAwait(false))) break;
                            if (count == 59) return;
                        }
                        var parts = request.Split(' ');
                        if (parts.Length < 3 || parts[0] != "GET") return;
                        Uri local;
                        if (!Uri.TryCreate(Origin + parts[1], UriKind.Absolute, out local) || local.GetLeftPart(UriPartial.Authority) != Origin)
                            return;
                        string name = local.AbsolutePath.TrimStart('/');
                        if (name == "") name = "index.html";
                        byte[] body;
                        string type = MediaType(name);
                        bool found = files.TryGetValue(name, out body);
                        if (name == "api/state" && files.ContainsKey("app-theme.mjs"))
                        {
                            found = true;
                            type = "application/json";
                            body = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new {
                                sources = new object[0], articles = new object[0], suggestions = new object[0],
                                blocked = new { }, health = new { preview = new { } },
                                reviews = new[] { new {
                                    id = "preview", status = "published", date = DateTime.UtcNow.ToString("yyyy-MM-dd") + "T12:00:00Z",
                                    countries = new[] { "Deutschland", "Frankreich" },
                                    claim = "Beispieldaten · Neue Radverbindung zwischen zwei Regionen",
                                    relation = "Vorschau", evidence = new object[0]
                                } }
                            }));
                        }
                        if (!found) body = new byte[0];
                        byte[] header = Encoding.ASCII.GetBytes("HTTP/1.1 " + (found ? "200 OK" : "404 Not Found") +
                            "\r\nConnection: close\r\nContent-Type: " + type + "\r\nContent-Length: " + body.Length + "\r\n\r\n");
                        await stream.WriteAsync(header, 0, header.Length).ConfigureAwait(false);
                        await stream.WriteAsync(body, 0, body.Length).ConfigureAwait(false);
                    }
                    catch (IOException) { }
                    catch (ObjectDisposedException) { }
                }
            }

            private static string MediaType(string name)
            {
                switch (Path.GetExtension(name))
                {
                    case ".html": return "text/html; charset=utf-8";
                    case ".js":
                    case ".mjs": return "text/javascript; charset=utf-8";
                    case ".css": return "text/css; charset=utf-8";
                    case ".json": return "application/json";
                    case ".svg": return "image/svg+xml";
                    case ".png": return "image/png";
                    case ".webp": return "image/webp";
                    default: return "application/octet-stream";
                }
            }

            public void Dispose() { listener.Stop(); }
        }
    }
}
