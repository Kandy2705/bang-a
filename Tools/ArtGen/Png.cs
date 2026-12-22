using System.IO;
using System.IO.Compression;
using System.Text;

namespace ArtGen
{
    /// <summary>Mã hoá PNG tối giản (không cần thư viện ngoài).</summary>
    public static class Png
    {
        static readonly uint[] crcTable = MakeTable();
        static uint[] MakeTable()
        {
            var t = new uint[256];
            for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[n] = c; }
            return t;
        }
        static uint Crc(byte[] b) { uint c = 0xFFFFFFFFu; foreach (var x in b) c = crcTable[(c ^ x) & 0xFF] ^ (c >> 8); return c ^ 0xFFFFFFFFu; }
        static void BE(Stream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
        static void Chunk(Stream s, string type, byte[] data)
        {
            BE(s, (uint)data.Length);
            var td = new byte[4 + data.Length];
            Encoding.ASCII.GetBytes(type).CopyTo(td, 0); data.CopyTo(td, 4);
            s.Write(td, 0, td.Length);
            BE(s, Crc(td));
        }
        public static byte[] Encode(int w, int h, byte[] rawFilteredRows)
        {
            var ms = new MemoryStream();
            ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var ihdr = new MemoryStream(); BE(ihdr, (uint)w); BE(ihdr, (uint)h); ihdr.Write(new byte[] { 8, 6, 0, 0, 0 });
            Chunk(ms, "IHDR", ihdr.ToArray());
            var z = new MemoryStream();
            using (var zs = new ZLibStream(z, CompressionLevel.Optimal, true)) zs.Write(rawFilteredRows);
            Chunk(ms, "IDAT", z.ToArray());
            Chunk(ms, "IEND", new byte[0]);
            return ms.ToArray();
        }
    }
}
