using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace PhantomDraftApp
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                EnsureWebView2Loader();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load WebView2 loader: " + ex.Message);
                return;
            }

            try { Application.Run(new MainForm()); }
            catch (Exception ex) { Log("startup error: " + ex); MessageBox.Show("Startup error: " + ex.Message); }
        }

        static readonly string StartupLog = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "debug.log");

        static void Log(string msg)
        {
            try { File.AppendAllText(StartupLog, DateTime.Now.ToString("HH:mm:ss.fff") + " " + msg + Environment.NewLine); } catch { }
        }

        static void EnsureWebView2Loader()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string loaderPath = Path.Combine(exeDir, "WebView2Loader.dll");
            if (File.Exists(loaderPath)) Environment.SetEnvironmentVariable("WEBVIEW2_LOADER_PATH", loaderPath);

            // Ensure WebView2 user data folder exists and is accessible.
            string userDataFolder = Program.AppDataDir;
            Directory.CreateDirectory(userDataFolder);
        }

        public static string AppDataDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PhantomDraft"); } }
    }

    class MainForm : Form
    {
        private Microsoft.Web.WebView2.WinForms.WebView2 webView;
        private LocalHttpBridge httpServer;
        private int serverPort = 0;

        public MainForm()
        {
            Text = "Phantom Draft — Markdown Editor";
            Width = 1400; Height = 950;
            StartPosition = FormStartPosition.CenterScreen;
            Icon = SystemIcons.Application;

            webView = new Microsoft.Web.WebView2.WinForms.WebView2 { Dock = DockStyle.Fill };
            Controls.Add(webView);

            httpServer = new LocalHttpBridge();
            serverPort = httpServer.Start();

            string url = "http://127.0.0.1:" + serverPort + "/phantom_draft_app.exe";

            webView.Source = new Uri(url);
        }
    }

    class LocalHttpBridge
    {
        internal static readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        private void WriteHttpResponse(NetworkStream stream, string statusLine, string contentType, byte[] body)
        {
            try
            {
                StringBuilder headers = new StringBuilder();
                headers.Append(statusLine).Append("\r\n");
                if (!string.IsNullOrEmpty(contentType)) headers.Append("Content-Type: ").Append(contentType).Append("\r\n");
                headers.Append("Content-Length: ").Append(body == null ? 0 : body.Length).Append("\r\n");
                headers.Append("Cache-Control: no-cache\r\n");
                headers.Append("Connection: close\r\n\r\n");

                byte[] headerBytes = Encoding.ASCII.GetBytes(headers.ToString());
                stream.Write(headerBytes, 0, headerBytes.Length);
                if (body != null && body.Length > 0) stream.Write(body, 0, body.Length);
            }
            catch { }
        }

        public int Start()
        {
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                while (true)
                {
                    try
                    {
                        TcpClient client = listener.AcceptTcpClient();
                        object state = client;
                        WaitCallback cb = delegate(object st) { HandleClient((TcpClient)st); };
                        ThreadPool.QueueUserWorkItem(cb, state);
                    }
                    catch { break; }
                }
            });

            return port;
        }

        static readonly string DebugLog = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "debug.log");

        static void Log(string msg)
        {
            try { File.AppendAllText(DebugLog, DateTime.Now.ToString("HH:mm:ss.fff") + " " + msg + Environment.NewLine); } catch { }
        }

        static string ReadRawLine(NetworkStream stream)
        {
            var line = new List<byte>();
            int b;
            while ((b = stream.ReadByte()) != -1)
            {
                if (b == '\n') break;
                if (b != '\r') line.Add((byte)b);
            }
            if (line.Count == 0 && b == -1) return null;
            return Encoding.UTF8.GetString(line.ToArray());
        }

        private void HandleClient(TcpClient client)
        {
            Log("HandleClient enter");
            try
            {
                using (client)
                {
                    NetworkStream stream = client.GetStream();
                    string requestLine = ReadRawLine(stream);
                    if (requestLine == null) return;

                    var parts = requestLine.Split(' ');
                    if (parts.Length < 2) return;
                    string method = parts[0];
                    string path = parts[1].Split('?')[0];

                    int contentLength = 0;
                    while (true)
                    {
                        string header = ReadRawLine(stream);
                        if (header == null || header.Trim().Length == 0) break;
                        if (header.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                            contentLength = int.Parse(header.Substring(15).Trim());
                    }

                    byte[] bodyBytes = new byte[contentLength];
                    int read = 0;
                    while (read < contentLength)
                    {
                        int n = stream.Read(bodyBytes, read, contentLength - read);
                        if (n <= 0) break;
                        read += n;
                    }

                    RouteRequest(stream, method, path, bodyBytes);
                }
            }
            catch (Exception ex) { Log("HandleClient error: " + ex.Message); }
        }

        private void RouteRequest(NetworkStream stream, string method, string path, byte[] bodyBytes)
        {
            Log("RouteRequest " + method + " " + path);
            try
            {
                if (path == "/api/native/ollama-generate" || path == "/api/native/generate")
                {
                    HandleOllamaGenerate(stream, bodyBytes);
                    return;
                }

                if (path == "/api/native/models")
                {
                    List<string> models = DiscoverLocalModels();
                    string providerName = DetectProviderName();
                    WriteHttpResponse(stream, "200 OK", "application/json", Encoding.UTF8.GetBytes(_json.Serialize(new Dictionary<string, object> { { "models", models }, { "provider", providerName } })));
                    return;
                }

                if (path.StartsWith("/phantom_draft_app.exe"))
                {
                    ServeEmbeddedResource(stream, "phantom_draft_app.html");
                    return;
                }

                WriteHttpResponse(stream, "404 Not Found", "text/plain", Encoding.UTF8.GetBytes("Not found"));
            }
            catch { }
        }

        private void ServeHtmlFile(NetworkStream stream)
        {
            try
            {
                byte[] content = File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scribe.html"));
                WriteHttpResponse(stream, "200 OK", "text/html; charset=utf-8", content);
            }
            catch
            {
                WriteHttpResponse(stream, "500 Error", "text/plain", Encoding.UTF8.GetBytes("Error loading file"));
            }
        }

        private void HandleOllamaGenerate(NetworkStream stream, byte[] bodyBytes)
        {
            Dictionary<string, object> reqObj = _json.Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(bodyBytes));
            string model = reqObj != null && reqObj.ContainsKey("model") ? Convert.ToString(reqObj["model"] ?? "") : "";
            string prompt = reqObj != null && reqObj.ContainsKey("prompt") ? Convert.ToString(reqObj["prompt"]) : "";

            if (string.IsNullOrWhiteSpace(model))
            {
                List<string> discovered = DiscoverLocalModels();
                if (discovered.Count > 0) model = discovered[0];
            }

            string openaiBase = DetectOpenAiBase();

            HttpWebResponse resp = null;
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(openaiBase + "/v1/chat/completions");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 300000;
                req.ReadWriteTimeout = 600000;

                string jsonPayload = _json.Serialize(new Dictionary<string, object> {
                    { "model", model },
                    { "messages", new List<Dictionary<string, object>> { new Dictionary<string, object> { { "role", "user" }, { "content", prompt } } } },
                    { "stream", true }
                });
                byte[] payloadBytes = Encoding.UTF8.GetBytes(jsonPayload);
                req.ContentLength = payloadBytes.Length;

                using (Stream stream2 = req.GetRequestStream())
                {
                    stream2.Write(payloadBytes, 0, payloadBytes.Length);
                }

                resp = (HttpWebResponse)req.GetResponse();
            }
            catch (Exception ex)
            {
                WriteHttpResponse(stream, "502 Bad Gateway", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Error: " + ex.Message));
                return;
            }

            try
            {
                using (resp)
                {
                string header = "HTTP/1.1 200 OK\r\nContent-Type: application/x-ndjson; charset=utf-8\r\nCache-Control: no-cache\r\nConnection: close\r\n\r\n";
                byte[] headerBytes = Encoding.ASCII.GetBytes(header);
                stream.Write(headerBytes, 0, headerBytes.Length);

                using (Stream respStream = resp.GetResponseStream())
                using (StreamReader sr = new StreamReader(respStream, Encoding.UTF8))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (!line.StartsWith("data:")) continue;
                        string data = line.Substring(5).Trim();
                        if (data.Length == 0 || data == "[DONE]") break;

                        string content = ExtractOpenAiDeltaContent(data);
                        if (content == null) { if (data == "[DONE]") break; continue; }

                        byte[] outBytes = Encoding.UTF8.GetBytes(_json.Serialize(new Dictionary<string, object> { { "response", content } }) + "\n");
                        stream.Write(outBytes, 0, outBytes.Length);
                        stream.Flush();
                    }
                }
                }
            }
            catch { }
        }

        private string ExtractOpenAiDeltaContent(string chunkJson)
        {
            try
            {
                Dictionary<string, object> obj = _json.Deserialize<Dictionary<string, object>>(chunkJson);
                if (obj == null || !obj.ContainsKey("choices")) return null;

                System.Collections.IEnumerable choicesEnum = obj["choices"] as System.Collections.IEnumerable;
                if (choicesEnum == null) return null;

                Dictionary<string, object> choice = null;
                foreach (object ch in choicesEnum)
                {
                    choice = ch as Dictionary<string, object>;
                    break;
                }
                if (choice == null) return null;

                Dictionary<string, object> part = null;
                if (choice.ContainsKey("delta")) part = choice["delta"] as Dictionary<string, object>;
                else if (choice.ContainsKey("message")) part = choice["message"] as Dictionary<string, object>;

                if (part != null && part.ContainsKey("content")) return Convert.ToString(part["content"]);
            }
            catch { }
            return null;
        }

        private List<string> DiscoverLocalModels()
        {
            var list = QueryOpenAiModels(LmStudioBase);
            
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://localhost:11434/api/tags");
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string json = sr.ReadToEnd();
                    Dictionary<string, object> obj = _json.Deserialize<Dictionary<string, object>>(json);
                    if (obj != null && obj.ContainsKey("models"))
                    {
                        var en = obj["models"] as System.Collections.IEnumerable;
                        foreach (object item in en)
                        {
                            var dict = item as Dictionary<string, object>;
                            string name = Convert.ToString(dict["name"]);
                            if (!list.Contains(name)) list.Add(name);
                        }
                    }
                }
            }
            catch { }

            return list;
        }

        private const string LmStudioBase = "http://localhost:1234";

        private string DetectOpenAiBase()
        {
            foreach (string baseUrl in new[] { LmStudioBase, "http://localhost:11434" })
                if (QueryOpenAiModels(baseUrl).Count > 0) return baseUrl;
            return "";
        }

        private string DetectProviderName()
        {
            foreach (var kv in new[] { new[] { "lmstudio", LmStudioBase }, new[] { "ollama", "http://localhost:11434" } })
                if (QueryOpenAiModels(kv[1]).Count > 0) return kv[0];
            return "";
        }

        private List<string> QueryOpenAiModels(string baseUrl)
        {
            List<string> list = new List<string>();

            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(baseUrl.TrimEnd('/') + "/v1/models");
                req.Timeout = 5000;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string json = sr.ReadToEnd();
                    Dictionary<string, object> obj = _json.Deserialize<Dictionary<string, object>>(json);
                    if (obj != null && obj.ContainsKey("data"))
                    {
                        var en = obj["data"] as System.Collections.IEnumerable;
                        foreach (object item in en)
                        {
                            var dict = item as Dictionary<string, object>;
                            string id = Convert.ToString(dict["id"]);
                            if (!string.IsNullOrEmpty(id) && !IsEmbeddingModel(id)) list.Add(id);
                        }
                    }
                }
            }
            catch { }

            return list;
        }

        private static bool IsEmbeddingModel(string id)
        {
            string lower = id.ToLowerInvariant();
            return lower.Contains("embed") || lower.Contains("bge-") || lower.Contains("nomic-embed");
        }
    }

    // Shim for old C# 5 compiler — remove when moving to modern toolchain.
    internal class JavaScriptSerializer : System.Web.Script.Serialization.JavaScriptSerializer { }

    internal static class WebRequestExtensions
    {
        public static void SetReferrer(this HttpWebRequest req, string referrer) { }
    }
}