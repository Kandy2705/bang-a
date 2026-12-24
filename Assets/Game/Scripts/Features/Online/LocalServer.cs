using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Game.Features.Online
{
    /// <summary>
    /// Tự bật server Bằng Á ngay trên máy này (file Server/mac/SunVillage.Server cạnh thư mục Assets, cần máy có .NET 10),
    /// để chơi thử không cần mở Terminal. Chỉ dùng khi ô Máy chủ là localhost.
    /// </summary>
    public static class LocalServer
    {
        static Process _proc;

        public static bool IsLocal(string address)
        {
            if (WebHost.IsWeb) return false;
            var a = (address ?? "").Trim().ToLowerInvariant();
            if (a.StartsWith("ws://")) a = a.Substring(5);
            return a.Length == 0 || a.StartsWith("localhost") || a.StartsWith("127.0.0.1");
        }

        public static string BinaryPath
        {
            get
            {
                var root = Directory.GetParent(Application.dataPath).FullName;
                return Path.Combine(root, "Server", "mac", "SunVillage.Server");
            }
        }

        static bool HasDotnet10
        {
            get
            {
                const string dir = "/usr/local/share/dotnet/shared/Microsoft.AspNetCore.App";
                return Directory.Exists(dir) && Directory.GetDirectories(dir, "10.*").Length > 0;
            }
        }

        public static bool Running => _proc != null && !_proc.HasExited;

        /// <summary>Bật server. Trả về null nếu đã bật, hoặc câu báo lỗi.</summary>
        public static string Start()
        {
            if (Running) return null;
            if (Application.platform != RuntimePlatform.OSXEditor && Application.platform != RuntimePlatform.OSXPlayer)
                return "Máy này không phải Mac: hãy chạy server bằng tay (xem Server/README.md)";
            var bin = BinaryPath;
            if (!File.Exists(bin)) return "Không thấy file server ở " + bin;
            if (!HasDotnet10) return "Máy này cần cài .NET 10 để chạy server";
            try
            {
                // file tải về có thể mất chữ ký hoặc bị chặn: cho phép chạy, và chỉ ký lại khi chữ ký hỏng để khỏi đổi file trong git
                Run("/bin/chmod", $"+x \"{bin}\"");
                Run("/usr/bin/xattr", $"-d com.apple.quarantine \"{bin}\"");
                if (Run("/usr/bin/codesign", $"-v \"{bin}\"") != 0) Run("/usr/bin/codesign", $"-s - --force \"{bin}\"");
                var psi = new ProcessStartInfo(bin, "--port " + Shared.NetConst.DefaultPort)
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(bin),
                };
                _proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                _proc.OutputDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Debug.Log("[Server] " + e.Data); };
                _proc.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Debug.LogWarning("[Server] " + e.Data); };
                _proc.Start();
                _proc.BeginOutputReadLine();
                _proc.BeginErrorReadLine();
                Application.quitting -= Stop; Application.quitting += Stop;
                return null;
            }
            catch (Exception e) { return "Không bật được server: " + e.Message; }
        }

        public static void Stop()
        {
            try { if (Running) _proc.Kill(); } catch { }
            _proc = null;
        }

        /// <summary>Tắt mọi server Bằng Á đang chạy từ thư mục Server/mac (kể cả bản cũ bật từ lần Play trước).</summary>
        public static void KillAll()
        {
            Stop();
            Run("/usr/bin/pkill", $"-f \"{Path.GetDirectoryName(BinaryPath)}/\"");
        }

        static int Run(string file, string args)
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true }))
                    if (p != null && p.WaitForExit(5000)) return p.ExitCode;
            }
            catch { }
            return -1;
        }

        /// <summary>Địa chỉ IP trong mạng nội bộ của máy này, để người khác cùng Wi-Fi nhập vào ô Máy chủ.</summary>
        public static List<string> LanAddresses()
        {
            var list = new List<string>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var a in ni.GetIPProperties().UnicastAddresses)
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address) && !a.Address.ToString().StartsWith("169.254."))
                            list.Add(a.Address.ToString());
                }
            }
            catch { }
            return list;
        }
    }
}
