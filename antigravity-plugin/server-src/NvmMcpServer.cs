using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace NvmMcpServer
{
    internal static class Program
    {
        private const string AppUri = "ui://nvm-switcher/app.html";
        private const string AppMimeType = "text/html;profile=mcp-app";
        private const string NvmDownloadUrl = "https://github.com/coreybutler/nvm-windows/releases";
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 };

        private static void Main()
        {
            Console.InputEncoding = new UTF8Encoding(false);
            Console.OutputEncoding = new UTF8Encoding(false);

            string line;
            while ((line = Console.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    var req = Json.Deserialize<Dictionary<string, object>>(line);
                    if (req == null) continue;
                    HandleMessage(req);
                }
                catch (Exception ex)
                {
                    WriteResponse(null, null, -32700, "Parse error: " + ex.Message);
                }
            }
        }

        private static void HandleMessage(Dictionary<string, object> req)
        {
            object idObj = null;
            bool hasId = req.TryGetValue("id", out idObj);
            string method = req.ContainsKey("method") && req["method"] != null ? req["method"].ToString() : string.Empty;
            var @params = req.ContainsKey("params") ? req["params"] as Dictionary<string, object> : null;

            if (!hasId) return;

            try
            {
                switch (method)
                {
                    case "initialize":
                        HandleInitialize(idObj, @params);
                        break;
                    case "ping":
                        WriteResponse(idObj, new Dictionary<string, object>());
                        break;
                    case "tools/list":
                        HandleToolsList(idObj);
                        break;
                    case "tools/call":
                        HandleToolsCall(idObj, @params);
                        break;
                    case "resources/list":
                        HandleResourcesList(idObj);
                        break;
                    case "resources/read":
                        HandleResourcesRead(idObj, @params);
                        break;
                    default:
                        WriteResponse(idObj, null, -32601, "Method not found: " + method);
                        break;
                }
            }
            catch (Exception ex)
            {
                WriteResponse(idObj, null, -32603, "Internal error: " + ex.Message);
            }
        }

        private static void HandleInitialize(object id, Dictionary<string, object> @params)
        {
            string protocolVersion = "2025-03-26";
            if (@params != null && @params.ContainsKey("protocolVersion") && @params["protocolVersion"] != null)
            {
                protocolVersion = @params["protocolVersion"].ToString();
            }

            var result = new Dictionary<string, object>
            {
                { "protocolVersion", protocolVersion },
                { "capabilities", new Dictionary<string, object>
                    {
                        { "tools", new Dictionary<string, object>() },
                        { "resources", new Dictionary<string, object>() }
                    }
                },
                { "serverInfo", new Dictionary<string, object>
                    {
                        { "name", "nvm-switcher" },
                        { "version", "1.1.0" }
                    }
                }
            };
            WriteResponse(id, result);
        }

        private static void HandleToolsList(object id)
        {
            // Only register aux_pane (never global!) so opening the panel stays inside the current project.
            var openTool = new Dictionary<string, object>
            {
                { "name", "open_nvm_switcher" },
                { "title", "NVM 版本切换" },
                { "description", "在当前项目侧边栏打开 Node.js (NVM) 版本切换面板（不退出当前项目），查看已安装版本并一键切换。" },
                { "inputSchema", new Dictionary<string, object>
                    {
                        { "type", "object" },
                        { "properties", new Dictionary<string, object>() }
                    }
                },
                { "_meta", new Dictionary<string, object>
                    {
                        { "ui", new Dictionary<string, object>
                            {
                                { "resourceUri", AppUri }
                            }
                        },
                        { "com.google.antigravity/ui", new Dictionary<string, object>
                            {
                                { "entrypoints", new object[]
                                    {
                                        new Dictionary<string, object>
                                        {
                                            { "type", "aux_pane" },
                                            { "title", "NVM 切换" },
                                            { "hideFloatingComposer", true }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            };

            var listTool = new Dictionary<string, object>
            {
                { "name", "nvm_list_versions" },
                { "title", "列出已安装的 Node 版本" },
                { "description", "List installed Node.js versions via nvm ls." },
                { "inputSchema", new Dictionary<string, object>
                    {
                        { "type", "object" },
                        { "properties", new Dictionary<string, object>() }
                    }
                },
                { "_meta", new Dictionary<string, object>
                    {
                        { "ui", new Dictionary<string, object>
                            {
                                { "visibility", new[] { "app" } }
                            }
                        }
                    }
                }
            };

            var useTool = new Dictionary<string, object>
            {
                { "name", "nvm_use_version" },
                { "title", "切换 Node 版本" },
                { "description", "Switch the default Node.js version via nvm use." },
                { "inputSchema", new Dictionary<string, object>
                    {
                        { "type", "object" },
                        { "properties", new Dictionary<string, object>
                            {
                                { "version", new Dictionary<string, object>
                                    {
                                        { "type", "string" },
                                        { "description", "Semantic version number, e.g. 26.8.2" }
                                    }
                                }
                            }
                        },
                        { "required", new[] { "version" } }
                    }
                },
                { "_meta", new Dictionary<string, object>
                    {
                        { "ui", new Dictionary<string, object>
                            {
                                { "visibility", new[] { "app" } }
                            }
                        }
                    }
                }
            };

            var popupTool = new Dictionary<string, object>
            {
                { "name", "nvm_open_popup" },
                { "title", "打开独立悬浮弹窗" },
                { "description", "Launch the native floating popup window for quick Node.js version switching." },
                { "inputSchema", new Dictionary<string, object>
                    {
                        { "type", "object" },
                        { "properties", new Dictionary<string, object>() }
                    }
                },
                { "_meta", new Dictionary<string, object>
                    {
                        { "ui", new Dictionary<string, object>
                            {
                                { "visibility", new[] { "app" } }
                            }
                        }
                    }
                }
            };

            WriteResponse(id, new Dictionary<string, object>
            {
                { "tools", new object[] { openTool, listTool, useTool, popupTool } }
            });
        }

        private static void HandleToolsCall(object id, Dictionary<string, object> @params)
        {
            string name = @params != null && @params.ContainsKey("name") && @params["name"] != null
                ? @params["name"].ToString()
                : string.Empty;
            var args = @params != null && @params.ContainsKey("arguments")
                ? @params["arguments"] as Dictionary<string, object>
                : null;

            if (name == "open_nvm_switcher" || name == "nvm_list_versions")
            {
                var data = GetVersionsData();
                WriteResponse(id, BuildToolResult(data, null));
                return;
            }

            if (name == "nvm_open_popup")
            {
                var popupPath = ResolvePopupPath();
                if (string.IsNullOrEmpty(popupPath))
                {
                    var err = new Dictionary<string, object> { { "ok", false }, { "error", "未找到独立弹窗程序" } };
                    WriteResponse(id, BuildToolResult(err, "Popup binary not found."));
                    return;
                }

                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = popupPath,
                        UseShellExecute = true
                    });
                    var ok = new Dictionary<string, object> { { "ok", true } };
                    WriteResponse(id, BuildToolResult(ok, "Launched floating popup window."));
                }
                catch (Exception ex)
                {
                    var err = new Dictionary<string, object> { { "ok", false }, { "error", ex.Message } };
                    WriteResponse(id, BuildToolResult(err, "Failed to launch popup: " + ex.Message));
                }
                return;
            }

            if (name == "nvm_use_version")
            {
                string version = args != null && args.ContainsKey("version") && args["version"] != null
                    ? args["version"].ToString().Trim().TrimStart('v', 'V')
                    : string.Empty;

                if (!Regex.IsMatch(version, @"^\d+\.\d+\.\d+$"))
                {
                    var errData = new Dictionary<string, object>
                    {
                        { "versions", new object[0] },
                        { "activeVersion", null },
                        { "error", "无效的版本号：" + version }
                    };
                    WriteResponse(id, BuildToolResult(errData, "Invalid version: " + version));
                    return;
                }

                var useRes = RunNvm("use " + version);
                if (useRes.Item1 != 0)
                {
                    var errMsg = FirstLine(string.IsNullOrWhiteSpace(useRes.Item3) ? useRes.Item2 : useRes.Item3);
                    var data = GetVersionsData();
                    data["error"] = "切换失败：" + errMsg;
                    WriteResponse(id, BuildToolResult(data, "Failed to switch to v" + version + ": " + errMsg));
                    return;
                }

                var updated = GetVersionsData();
                WriteResponse(id, BuildToolResult(updated, "Switched Node.js to v" + version));
                return;
            }

            WriteResponse(id, null, -32602, "Unknown tool: " + name);
        }

        private static Dictionary<string, object> BuildToolResult(Dictionary<string, object> structured, string summaryOverride)
        {
            string summary = summaryOverride;
            if (string.IsNullOrEmpty(summary))
            {
                var err = structured.ContainsKey("error") ? structured["error"] as string : null;
                if (!string.IsNullOrEmpty(err))
                {
                    summary = err;
                }
                else
                {
                    var active = structured.ContainsKey("activeVersion") ? structured["activeVersion"] as string : null;
                    var list = structured.ContainsKey("versions") ? structured["versions"] as List<Dictionary<string, object>> : null;
                    int count = list != null ? list.Count : 0;
                    summary = string.Format("Current Node.js: {0} ({1} installed).", active != null ? "v" + active : "none", count);
                }
            }

            return new Dictionary<string, object>
            {
                { "content", new object[]
                    {
                        new Dictionary<string, object>
                        {
                            { "type", "text" },
                            { "text", summary }
                        }
                    }
                },
                { "structuredContent", structured }
            };
        }

        private static void HandleResourcesList(object id)
        {
            var res = new Dictionary<string, object>
            {
                { "uri", AppUri },
                { "name", "NVM 版本切换" },
                { "description", "Node.js (NVM) 版本切换面板，支持黑白主题自适应" },
                { "mimeType", AppMimeType },
                { "_meta", new Dictionary<string, object>
                    {
                        { "ui", new Dictionary<string, object> { { "prefersBorder", false } } },
                        { "com.google.antigravity/ui", new Dictionary<string, object> { { "scrollable", false } } }
                    }
                }
            };

            WriteResponse(id, new Dictionary<string, object>
            {
                { "resources", new object[] { res } }
            });
        }

        private static void HandleResourcesRead(object id, Dictionary<string, object> @params)
        {
            string uri = @params != null && @params.ContainsKey("uri") && @params["uri"] != null
                ? @params["uri"].ToString()
                : string.Empty;

            if (uri != AppUri)
            {
                WriteResponse(id, null, -32002, "Resource not found: " + uri);
                return;
            }

            string htmlPath = ResolveHtmlPath();
            if (!File.Exists(htmlPath))
            {
                WriteResponse(id, null, -32603, "UI HTML file not found: " + htmlPath);
                return;
            }

            string html = File.ReadAllText(htmlPath, Encoding.UTF8);
            WriteResponse(id, new Dictionary<string, object>
            {
                { "contents", new object[]
                    {
                        new Dictionary<string, object>
                        {
                            { "uri", AppUri },
                            { "mimeType", AppMimeType },
                            { "text", html },
                            { "_meta", new Dictionary<string, object>
                                {
                                    { "ui", new Dictionary<string, object> { { "prefersBorder", false } } },
                                    { "com.google.antigravity/ui", new Dictionary<string, object> { { "scrollable", false } } }
                                }
                            }
                        }
                    }
                }
            });
        }

        private static string ResolveHtmlPath()
        {
            var envPath = Environment.GetEnvironmentVariable("NVM_SWITCHER_APP_HTML");
            if (!string.IsNullOrEmpty(envPath) && File.Exists(envPath))
                return envPath;

            var exeDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.GetFullPath(Path.Combine(exeDir, "..", "ui", "app.html"));
        }

        private static string ResolvePopupPath()
        {
            var exeDir = AppDomain.CurrentDomain.BaseDirectory;
            var candidate = Path.Combine(exeDir, "nvm-popup.exe");
            return File.Exists(candidate) ? candidate : null;
        }

        private static string ResolveNvmPath(out string edition)
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var v2Path = Path.Combine(localAppData, "Author Software", "nvm", "nvm.exe");
            if (File.Exists(v2Path))
            {
                edition = "nvm v2";
                return v2Path;
            }

            var nvmHome = Environment.GetEnvironmentVariable("NVM_HOME");
            if (!string.IsNullOrEmpty(nvmHome))
            {
                var v1Path = Path.Combine(nvmHome, "nvm.exe");
                if (File.Exists(v1Path))
                {
                    edition = "nvm v1";
                    return v1Path;
                }
            }

            var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (var dir in pathEnv.Split(';'))
            {
                var trimmed = dir.Trim().Trim('"');
                if (string.IsNullOrEmpty(trimmed)) continue;
                try
                {
                    var candidate = Path.Combine(trimmed, "nvm.exe");
                    if (File.Exists(candidate))
                    {
                        edition = "nvm";
                        return candidate;
                    }
                }
                catch { }
            }

            edition = null;
            return null;
        }

        private static string ReadInstallRoot()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Author Software\Preferences\nvm"))
                {
                    if (key != null)
                    {
                        var val = key.GetValue("InstallRoot") as string;
                        if (!string.IsNullOrEmpty(val)) return val;
                    }
                }
            }
            catch { }

            var nvmHome = Environment.GetEnvironmentVariable("NVM_HOME");
            return !string.IsNullOrEmpty(nvmHome) ? nvmHome : null;
        }

        private static Tuple<int, string, string> RunNvm(string args)
        {
            string edition;
            var exe = ResolveNvmPath(out edition);
            if (string.IsNullOrEmpty(exe))
                return Tuple.Create(-1, string.Empty, "NVM_NOT_FOUND");

            var psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using (var proc = Process.Start(psi))
            {
                var stdout = proc.StandardOutput.ReadToEnd();
                var stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                return Tuple.Create(proc.ExitCode, stdout, stderr);
            }
        }

        private static Dictionary<string, object> GetVersionsData()
        {
            bool hasPopup = !string.IsNullOrEmpty(ResolvePopupPath());
            try
            {
                string edition;
                var exe = ResolveNvmPath(out edition);
                if (string.IsNullOrEmpty(exe))
                {
                    return new Dictionary<string, object>
                    {
                        { "versions", new List<Dictionary<string, object>>() },
                        { "activeVersion", null },
                        { "nvmMissing", true },
                        { "hasPopup", hasPopup },
                        { "downloadUrl", NvmDownloadUrl },
                        { "error", "未检测到 nvm-windows，请先安装后再使用。" }
                    };
                }

                var res = RunNvm("ls");
                if (res.Item1 != 0)
                {
                    var err = FirstLine(string.IsNullOrWhiteSpace(res.Item3) ? res.Item2 : res.Item3);
                    return new Dictionary<string, object>
                    {
                        { "versions", new List<Dictionary<string, object>>() },
                        { "activeVersion", null },
                        { "nvmMissing", false },
                        { "nvmEdition", edition },
                        { "installRoot", ReadInstallRoot() },
                        { "hasPopup", hasPopup },
                        { "error", "读取失败：" + err }
                    };
                }

                var clean = Regex.Replace(res.Item2 ?? string.Empty, @"\x1B\[[0-9;]*[A-Za-z]", string.Empty);
                var lines = clean.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                var regex = new Regex(@"^\s*(\*)?\s*v?(\d+\.\d+\.\d+)", RegexOptions.Compiled);

                var versions = new List<Dictionary<string, object>>();
                string active = null;

                foreach (var line in lines)
                {
                    var m = regex.Match(line);
                    if (m.Success)
                    {
                        bool isActive = m.Groups[1].Success;
                        string ver = m.Groups[2].Value;
                        int major = 0;
                        int dotIdx = ver.IndexOf('.');
                        if (dotIdx > 0) int.TryParse(ver.Substring(0, dotIdx), out major);

                        if (isActive) active = ver;
                        versions.Add(new Dictionary<string, object>
                        {
                            { "version", ver },
                            { "major", major },
                            { "active", isActive }
                        });
                    }
                }

                return new Dictionary<string, object>
                {
                    { "versions", versions },
                    { "activeVersion", active },
                    { "nvmMissing", false },
                    { "nvmEdition", edition },
                    { "installRoot", ReadInstallRoot() },
                    { "hasPopup", hasPopup },
                    { "error", null }
                };
            }
            catch (Exception ex)
            {
                return new Dictionary<string, object>
                {
                    { "versions", new List<Dictionary<string, object>>() },
                    { "activeVersion", null },
                    { "nvmMissing", true },
                    { "hasPopup", hasPopup },
                    { "downloadUrl", NvmDownloadUrl },
                    { "error", "未检测到 nvm-windows：" + ex.Message }
                };
            }
        }

        private static string FirstLine(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "未知错误";
            var lines = s.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            return lines.Length > 0 ? lines[0].Trim() : "未知错误";
        }

        private static void WriteResponse(object id, object result, int? errorCode = null, string errorMessage = null)
        {
            var payload = new Dictionary<string, object>
            {
                { "jsonrpc", "2.0" },
                { "id", id }
            };

            if (errorCode.HasValue)
            {
                payload["error"] = new Dictionary<string, object>
                {
                    { "code", errorCode.Value },
                    { "message", errorMessage ?? "Error" }
                };
            }
            else
            {
                payload["result"] = result;
            }

            Console.WriteLine(Json.Serialize(payload));
            Console.Out.Flush();
        }
    }
}
