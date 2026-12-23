using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Đóng gói bản web, CI gọi: Unity -batchmode -quit -buildTarget WebGL -executeMethod Game.Editor.WebBuild.Run.
    /// Chỉ dùng prefab và scene có sẵn, KHÔNG dựng lại gì. Thiết lập bên dưới chỉ đổi trên bản sao của CI.
    /// </summary>
    public static class WebBuild
    {
        const string Out = "Build/Web";

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Chỉ dành cho CI");
            if (!File.Exists(BangABuilder.ScenePath)) throw new BuildFailedException("Thiếu scene " + BangABuilder.ScenePath);
            var web = NamedBuildTarget.WebGL;
            PlayerSettings.productName = "Bằng Á";
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = false;                   // không hiện "Made with Unity"; Unity 6 cho tắt ở mọi giấy phép
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.Low);
            PlayerSettings.WebGL.template = "PROJECT:BangA";
            PlayerSettings.WebGL.nameFilesAsHashes = true;              // đổi nội dung là đổi tên file: không dính bản cũ
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;          // chạy được ở mọi nơi đặt web
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { BangABuilder.ScenePath },
                locationPathName = Out,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[WebBuild] {s.result}, {s.totalSize / 1048576f:0.0} MB, {s.totalErrors} lỗi, {s.totalTime.TotalMinutes:0.0} phút");
            if (s.result != BuildResult.Succeeded) throw new BuildFailedException("Build web thất bại");
        }
    }
}
