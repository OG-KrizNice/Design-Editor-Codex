using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace DesignEditor
{
    internal static class WebsiteImporter
    {
        private const string ProfilePrefix = "DesignEditor-Web-";

        internal static bool TryReadAddress(string value, out Uri address)
        {
            address = null;
            string input = (value ?? "").Trim();
            if (input.Length == 0 || input.Length > 4096) return false;
            if (!input.Contains("://")) input = "https://" + input;
            Uri parsed;
            if (!Uri.TryCreate(input, UriKind.Absolute, out parsed) ||
                (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp) ||
                String.IsNullOrEmpty(parsed.Host) || !String.IsNullOrEmpty(parsed.UserInfo))
                return false;
            address = parsed;
            return true;
        }

        internal static async Task<ThemeDocument> ReadAsync(Uri url, ThemeDocument baseline, CancellationToken cancellation)
        {
            string executable = FindBrowser();
            if (executable == null)
                throw new InvalidOperationException("Für den Website-Import wird Microsoft Edge oder Google Chrome benötigt.");
            string profile = Path.Combine(Path.GetTempPath(), ProfilePrefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(profile);
            try
            {
                using (var browser = Process.Start(new ProcessStartInfo {
                    FileName = executable,
                    Arguments = "--headless --disable-gpu --disable-extensions --disable-background-networking " +
                        "--no-first-run --no-default-browser-check --remote-debugging-address=127.0.0.1 " +
                        "--remote-debugging-port=0 --window-size=1280,920 --user-data-dir=\"" + profile + "\" about:blank",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                }))
                using (var devTools = new DevTools())
                {
                    if (browser == null) throw new InvalidOperationException("Der Browser konnte nicht gestartet werden.");
                    try
                    {
                        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                        {
                            timeout.CancelAfter(TimeSpan.FromSeconds(30));
                            try
                            {
                                await devTools.ConnectAsync(browser, profile, timeout.Token).ConfigureAwait(false);
                                await devTools.SendAsync("Browser.setDownloadBehavior", new { behavior = "deny" }, timeout.Token)
                                    .ConfigureAwait(false);
                                return await CreateThemeAsync(devTools, url, baseline, timeout.Token).ConfigureAwait(false);
                            }
                            catch (OperationCanceledException)
                            {
                                cancellation.ThrowIfCancellationRequested();
                                throw new TimeoutException("Die Website hat für die Farbaufnahme zu lange gebraucht.");
                            }
                        }
                    }
                    finally
                    {
                        devTools.CloseBrowserAsync().GetAwaiter().GetResult();
                        if (!browser.HasExited && !browser.WaitForExit(1200))
                        {
                            try { browser.Kill(); browser.WaitForExit(1200); }
                            catch (InvalidOperationException) { }
                            catch (System.ComponentModel.Win32Exception) { }
                        }
                    }
                }
            }
            finally { RemoveProfile(profile); }
        }

        private static async Task<ThemeDocument> CreateThemeAsync(DevTools browser, Uri url, ThemeDocument baseline,
            CancellationToken cancellation)
        {
            string script;
            using (var stream = typeof(WebsiteImporter).Assembly.GetManifestResourceStream("website-colors.js"))
            using (var reader = new StreamReader(stream, Encoding.UTF8)) script = reader.ReadToEnd();
            var serializer = new JavaScriptSerializer();
            var document = serializer.Deserialize<Dictionary<string, object>>(baseline.Export(null));
            var palettes = (Dictionary<string, object>)document["palettes"];
            var gradients = new Dictionary<string, object>();
            string title = null;
            foreach (string mode in ThemeDocument.Palettes)
            {
                await browser.NavigateAsync("about:blank", cancellation).ConfigureAwait(false);
                while (!Equals(await browser.EvaluateAsync("location.href === 'about:blank'", cancellation)
                    .ConfigureAwait(false), true))
                    await Task.Delay(50, cancellation).ConfigureAwait(false);
                await browser.SendAsync("Emulation.setEmulatedMedia", new {
                    features = new[] { new { name = "prefers-color-scheme", value = mode } }
                }, cancellation).ConfigureAwait(false);
                await browser.NavigateAsync(url.AbsoluteUri, cancellation).ConfigureAwait(false);
                var elapsed = Stopwatch.StartNew();
                Dictionary<string, object> sample = null;
                while (sample == null)
                {
                    bool waitForLoad = elapsed.Elapsed < TimeSpan.FromSeconds(6);
                    string expression = "(location.protocol === 'https:' || location.protocol === 'http:') && " +
                        (waitForLoad ? "document.readyState === 'complete'" : "document.readyState !== 'loading'") +
                        " ? (" + script + ") : null";
                    sample = await browser.EvaluateAsync(expression, cancellation).ConfigureAwait(false)
                        as Dictionary<string, object>;
                    if (sample == null) await Task.Delay(150, cancellation).ConfigureAwait(false);
                }
                var colors = (Dictionary<string, object>)sample["colors"];
                var palette = (Dictionary<string, object>)palettes[mode];
                foreach (string key in ThemeDocument.Keys)
                {
                    object sampled;
                    if (colors.TryGetValue(key, out sampled) && sampled is string) palette[key] = sampled;
                }
                if (sample["gradient"] != null) gradients[mode] = sample["gradient"];
                if (String.IsNullOrWhiteSpace(title)) title = sample["title"] as string;
            }
            document["name"] = ThemeDocument.DisplayName(title, url.IdnHost);
            document["mode"] = "system";
            document["gradients"] = gradients;
            return ThemeDocument.Read(serializer.Serialize(document), "light", baseline, url.IdnHost);
        }

        internal static string FindBrowser()
        {
            string[] programs = { "ProgramW6432", "ProgramFiles", "ProgramFiles(x86)", "LOCALAPPDATA" };
            foreach (string browser in new[] { "msedge.exe", "chrome.exe" })
            {
                foreach (string hive in new[] { "HKEY_CURRENT_USER", "HKEY_LOCAL_MACHINE" })
                {
                    string value = Registry.GetValue(hive + @"\Software\Microsoft\Windows\CurrentVersion\App Paths\" + browser,
                        "", null) as string;
                    if (File.Exists(value)) return value;
                }
                string directory = browser == "msedge.exe" ? @"Microsoft\Edge\Application" : @"Google\Chrome\Application";
                foreach (string variable in programs)
                {
                    string root = Environment.GetEnvironmentVariable(variable);
                    if (String.IsNullOrEmpty(root)) continue;
                    string value = Path.Combine(root, directory, browser);
                    if (File.Exists(value)) return value;
                }
            }
            return null;
        }

        internal static void RemoveProfile(string profile)
        {
            string full = Path.GetFullPath(profile);
            string temporary = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
            if (!String.Equals(Path.GetDirectoryName(full), temporary, StringComparison.OrdinalIgnoreCase) ||
                !Path.GetFileName(full).StartsWith(ProfilePrefix, StringComparison.Ordinal)) return;
            try { if (Directory.Exists(full)) Directory.Delete(full, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal sealed class DevTools : IDisposable
        {
            private readonly ClientWebSocket socket = new ClientWebSocket();
            private readonly JavaScriptSerializer json;
            private readonly int maxResponse;
            private int id;

            internal DevTools(int maxResponse = 256 * 1024)
            {
                this.maxResponse = maxResponse;
                json = new JavaScriptSerializer { MaxJsonLength = maxResponse };
            }

            internal async Task ConnectAsync(Process browser, string profile, CancellationToken cancellation)
            {
                string portFile = Path.Combine(profile, "DevToolsActivePort");
                int port = 0;
                while (port == 0)
                {
                    if (browser.HasExited) throw new InvalidOperationException("Der Browser für die Farbaufnahme wurde beendet.");
                    try
                    {
                        if (File.Exists(portFile))
                            Int32.TryParse(File.ReadLines(portFile).FirstOrDefault(), out port);
                    }
                    catch (IOException) { }
                    if (port == 0) await Task.Delay(100, cancellation).ConfigureAwait(false);
                }
                using (var handler = new HttpClientHandler { UseProxy = false })
                using (var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(4) })
                using (var response = await http.GetAsync("http://127.0.0.1:" + port + "/json/list", cancellation)
                    .ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    var targets = (IList)json.DeserializeObject(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                    var page = targets.Cast<Dictionary<string, object>>().FirstOrDefault(item =>
                        item.ContainsKey("webSocketDebuggerUrl") && Convert.ToString(item["type"]) == "page");
                    if (page == null) throw new InvalidOperationException("Der Browser hat keine Seite für die Vorschau geöffnet.");
                    var endpoint = new Uri((string)page["webSocketDebuggerUrl"]);
                    if (endpoint.Scheme != "ws" || !endpoint.IsLoopback || endpoint.Port != port)
                        throw new InvalidOperationException("Der lokale Browser-Endpunkt ist ungültig.");
                    await socket.ConnectAsync(endpoint, cancellation).ConfigureAwait(false);
                }
            }

            internal async Task<Dictionary<string, object>> SendAsync(string method, object parameters,
                CancellationToken cancellation)
            {
                int current = ++id;
                byte[] request = Encoding.UTF8.GetBytes(json.Serialize(new { id = current, method = method, @params = parameters }));
                await socket.SendAsync(new ArraySegment<byte>(request), WebSocketMessageType.Text, true, cancellation)
                    .ConfigureAwait(false);
                var buffer = new ArraySegment<byte>(new byte[8192]);
                while (true)
                {
                    using (var message = new MemoryStream())
                    {
                        WebSocketReceiveResult chunk;
                        do
                        {
                            chunk = await socket.ReceiveAsync(buffer, cancellation).ConfigureAwait(false);
                            if (chunk.MessageType == WebSocketMessageType.Close)
                                throw new InvalidOperationException("Der Browser hat die Farbaufnahme geschlossen.");
                            message.Write(buffer.Array, 0, chunk.Count);
                            if (message.Length > maxResponse) throw new InvalidOperationException("Die Browserantwort ist zu groß.");
                        } while (!chunk.EndOfMessage);
                        var result = json.Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(message.ToArray()));
                        object responseId;
                        if (!result.TryGetValue("id", out responseId) || !Equals(responseId, current)) continue;
                        if (result.ContainsKey("error"))
                            throw new InvalidOperationException("Der Browser konnte die Webseite nicht auswerten.");
                        return (Dictionary<string, object>)result["result"];
                    }
                }
            }

            internal async Task NavigateAsync(string url, CancellationToken cancellation)
            {
                var result = await SendAsync("Page.navigate", new { url = url }, cancellation).ConfigureAwait(false);
                if (result.ContainsKey("errorText") || (result.ContainsKey("isDownload") && Equals(result["isDownload"], true)))
                    throw new InvalidOperationException("Die Adresse hat keine auswertbare Webseite geladen.");
            }

            internal async Task<object> EvaluateAsync(string expression, CancellationToken cancellation, bool awaitPromise = false)
            {
                var response = await SendAsync("Runtime.evaluate", new { expression = expression, returnByValue = true, awaitPromise = awaitPromise },
                    cancellation).ConfigureAwait(false);
                if (response.ContainsKey("exceptionDetails"))
                    throw new InvalidOperationException("Die Farben dieser Webseite konnten nicht gelesen werden.");
                var result = (Dictionary<string, object>)response["result"];
                object value;
                return result.TryGetValue("value", out value) ? value : null;
            }

            internal async Task CloseBrowserAsync()
            {
                if (socket.State != WebSocketState.Open) return;
                using (var wait = new CancellationTokenSource(650))
                {
                    try { await SendAsync("Browser.close", new { }, wait.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) { }
                    catch (InvalidOperationException) { }
                    catch (WebSocketException) { }
                }
            }

            public void Dispose() { socket.Dispose(); }
        }
    }
}
