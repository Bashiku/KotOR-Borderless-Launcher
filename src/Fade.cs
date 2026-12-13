// Full-screen fade fix. The black fade the game draws when an area loads is an interface panel (fade.gui) with a
// fixed size of 1600x1200, so on wider screens the right side stays uncovered. This reads the game's own file from
// its archives and writes a copy with the panel enlarged to the screen size.
using System;
using System.IO;
using System.Linq;
using System.Text;

namespace KotorLauncher
{
    static class Fade
    {
        public const string FileName = "fade.gui";
        const int GuiType = 2047;

        public static void Generate(string gameDir, string outDir, int w, int h)
        {
            byte[] gui = ReadGameFile(gameDir, "fade", GuiType);
            // never smaller than the original
            SetRootExtent(gui, "WIDTH", w); SetRootExtent(gui, "HEIGHT", h);
            File.WriteAllBytes(Path.Combine(outDir, FileName), gui);
        }

        // chitin.key lists every resource and the BIF archive that holds it
        static byte[] ReadGameFile(string gameDir, string name, int type)
        {
            byte[] key = File.ReadAllBytes(Path.Combine(gameDir, "chitin.key"));
            int count = BitConverter.ToInt32(key, 12), bifs = BitConverter.ToInt32(key, 16), keys = BitConverter.ToInt32(key, 20);
            for (int i = 0, k = keys; i < count; i++, k += 22)
            {
                if (BitConverter.ToUInt16(key, k + 16) != type || !Str(key, k, 16).Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
                uint id = BitConverter.ToUInt32(key, k + 18);
                int bif = bifs + 12 * (int)(id >> 20);
                string path = Path.Combine(gameDir, Str(key, BitConverter.ToInt32(key, bif + 4), BitConverter.ToUInt16(key, bif + 8)));
                using (var r = new BinaryReader(File.OpenRead(path)))
                {
                    r.BaseStream.Position = 16;
                    r.BaseStream.Position = r.ReadUInt32() + 16L * (id & 0xFFFFF) + 4;
                    uint offset = r.ReadUInt32(); int size = r.ReadInt32();
                    r.BaseStream.Position = offset;
                    byte[] d = r.ReadBytes(size);
                    if (d.Length == size) return d;
                }
            }
            throw new FileNotFoundException(name + ".gui");
        }

        static string Str(byte[] d, int at, int max) { return new string(Encoding.ASCII.GetString(d, at, max).TakeWhile(c => c != '\0').ToArray()); }

        /* GFF V3.2: a structure lists its fields; a field record is type, label index, value. Structure 0 is the panel. */
        static void SetRootExtent(byte[] d, string label, int atLeast)
        {
            if (Encoding.ASCII.GetString(d, 0, 8) != "GUI V3.2") throw new InvalidDataException(FileName);
            int at = Field(d, BitConverter.ToInt32(d, Field(d, 0, "EXTENT")), label);
            BitConverter.GetBytes(Math.Max(atLeast, BitConverter.ToInt32(d, at))).CopyTo(d, at);
        }

        // offset of the field's value
        static int Field(byte[] d, int structure, string label)
        {
            Func<int, int> at = o => BitConverter.ToInt32(d, o);
            int s = at(8) + 12 * structure, count = at(s + 8);
            for (int i = 0; i < count; i++)
            {
                int f = at(16) + 12 * (count == 1 ? at(s + 4) : at(at(40) + at(s + 4) + 4 * i));
                if (Str(d, at(24) + 16 * at(f + 4), 16) == label) return f + 8;
            }
            throw new InvalidDataException(FileName + ": " + label);
        }
    }
}
