// Xuất toàn bộ hình và âm thanh tạm vào Assets/Game/Bundles của project.
using System;
using System.IO;

namespace ArtGen
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            string project = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "../../../../..");
            string bundles = Path.GetFullPath(Path.Combine(project, "Assets/Game/Bundles"));
            int n = 0;
            foreach (var (path, draw) in Sprites.All())
            {
                var full = Path.Combine(bundles, path);
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllBytes(full, draw().ToPng());
                n++;
            }
            foreach (var (path, data) in Sounds.All())
            {
                var full = Path.Combine(bundles, path);
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllBytes(full, Sounds.Wav(data));
                n++;
            }
            Console.WriteLine($"Đã ghi {n} file vào {bundles}");
            return 0;
        }
    }
}
