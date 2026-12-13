// KotorLauncher - portable borderless + widescreen launcher for Star Wars: KotOR (2003, swkotor.exe)
// Build: csc /platform:x86 /target:winexe  (see build.sh). Must be x86 to inject into the 32-bit game
// and to call the 32-bit fws_kotor_gff.dll HUD generator.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KotorLauncher
{
    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
        [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int value);

        // Per-monitor DPI awareness, so screen sizes are always real pixels (system-aware apps get
        // scaled values when the logon scale differs from the monitor's current scale).
        public static void MakeDpiAware()
        {
            try { if (SetProcessDpiAwarenessContext((IntPtr)(-4)) || SetProcessDpiAwarenessContext((IntPtr)(-3))) return; } catch { }
            try { if (SetProcessDpiAwareness(2) == 0) return; } catch { }
            try { SetProcessDPIAware(); } catch { }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetPrivateProfileStringW(string sec, string key, string def, StringBuilder ret, int size, string file);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool WritePrivateProfileStringW(string sec, string key, string val, string file);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] public static extern IntPtr GetProcAddress(IntPtr mod, string name);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr LoadLibraryW(string path);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool SetDllDirectoryW(string path);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra; public int dmFields;
            public int dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels; public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }
        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        public static extern bool EnumDisplaySettingsA(string dev, int mode, ref DEVMODE dm);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        public delegate int GenFn(string src, string dst, IntPtr param);
    }

    // UI language: "auto" follows Windows' display language (Turkish -> TR, anything else -> EN)
    static class L
    {
        public static bool Tr;
        public static string Pref = "auto";
        public static string T(string tr, string en) { return Tr ? tr : en; }
        public static void Init(string pref)
        {
            Pref = string.IsNullOrEmpty(pref) ? "auto" : pref.ToLowerInvariant();
            if (Pref == "tr") Tr = true;
            else if (Pref == "en") Tr = false;
            else Tr = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";
        }
    }

    static class Ini
    {
        public static string Get(string file, string sec, string key, string def)
        {
            var sb = new StringBuilder(1024);
            Native.GetPrivateProfileStringW(sec, key, def, sb, sb.Capacity, file);
            return sb.ToString();
        }
        public static int GetInt(string file, string sec, string key, int def)
        {
            int v; return int.TryParse(Get(file, sec, key, def.ToString()).Trim(), out v) ? v : def;
        }
        public static void Set(string file, string sec, string key, string val)
        {
            if (!Native.WritePrivateProfileStringW(sec, key, val, file))
                throw new IOException(L.T("Yazılamadı: ", "Cannot write: ") + file + " (" + Marshal.GetLastWin32Error() + ")");
        }
    }

    class Settings
    {
        public string GamePath = "";
        public int Mode = 2;                 // 0 fullscreen, 1 windowed, 2 borderless
        public int Width, Height, Monitor, Gpu; // Gpu: KotorLauncher.Gpu.Auto / PowerSaving / HighPerformance
        public bool EnableAllRes = true, MoviesFix = true, SubtitleFix = true, GenerateHud = true;
        public int MoviesWidth, MoviesHeight; // 0 = same as game
        public bool ClipCursor, DpiAware = true, BlockGamma, CloseAfterLaunch = true, SkipIntro, NvidiaFix = true;
        public string HudGeneratedFor = "", Language = "auto";

        public static string IniPath { get { return Path.Combine(Program.BaseDir, "kotorfix.ini"); } }

        public static Settings Load()
        {
            var s = new Settings(); string f = IniPath;
            s.GamePath = Ini.Get(f, "Launcher", "GamePath", "");
            s.CloseAfterLaunch = Ini.GetInt(f, "Launcher", "CloseAfterLaunch", 1) != 0;
            s.GenerateHud = Ini.GetInt(f, "Launcher", "GenerateHud", 1) != 0;
            s.Gpu = Math.Max(0, Math.Min(2, Ini.GetInt(f, "Launcher", "Gpu", 0)));
            s.NvidiaFix = Ini.GetInt(f, "Launcher", "NvidiaFix", 1) != 0;
            s.HudGeneratedFor = Ini.Get(f, "Launcher", "HudGeneratedFor", "");
            s.Language = Ini.Get(f, "Launcher", "Language", "auto");
            s.Mode = Ini.GetInt(f, "KotorFix", "Mode", 2);
            s.Width = Ini.GetInt(f, "KotorFix", "Width", 0);
            s.Height = Ini.GetInt(f, "KotorFix", "Height", 0);
            s.Monitor = Ini.GetInt(f, "KotorFix", "Monitor", 0);
            s.EnableAllRes = Ini.GetInt(f, "KotorFix", "EnableAllResolutions", 1) != 0;
            s.MoviesFix = Ini.GetInt(f, "KotorFix", "MoviesResFix", 1) != 0;
            s.MoviesWidth = Ini.GetInt(f, "KotorFix", "MoviesWidth", 0);
            s.MoviesHeight = Ini.GetInt(f, "KotorFix", "MoviesHeight", 0);
            s.SubtitleFix = Ini.GetInt(f, "KotorFix", "SubtitleFix", 1) != 0;
            s.ClipCursor = Ini.GetInt(f, "KotorFix", "ClipCursor", 0) != 0;
            s.DpiAware = Ini.GetInt(f, "KotorFix", "DpiAware", 1) != 0;
            s.BlockGamma = Ini.GetInt(f, "KotorFix", "BlockGamma", 0) != 0;
            s.SkipIntro = Ini.GetInt(f, "KotorFix", "SkipIntro", 0) != 0;
            return s;
        }

        public void Save() { SaveTo(IniPath); }

        public void SaveTo(string f)
        {
            Func<bool, string> b = x => x ? "1" : "0";
            Ini.Set(f, "Launcher", "GamePath", GamePath);
            Ini.Set(f, "Launcher", "CloseAfterLaunch", b(CloseAfterLaunch));
            Ini.Set(f, "Launcher", "GenerateHud", b(GenerateHud));
            Ini.Set(f, "Launcher", "Gpu", Gpu.ToString());
            Ini.Set(f, "Launcher", "NvidiaFix", b(NvidiaFix));
            Ini.Set(f, "Launcher", "HudGeneratedFor", HudGeneratedFor);
            Ini.Set(f, "Launcher", "Language", Language);
            Ini.Set(f, "KotorFix", "Mode", Mode.ToString());
            Ini.Set(f, "KotorFix", "Width", Width.ToString());
            Ini.Set(f, "KotorFix", "Height", Height.ToString());
            Ini.Set(f, "KotorFix", "Monitor", Monitor.ToString());
            Ini.Set(f, "KotorFix", "EnableAllResolutions", b(EnableAllRes));
            Ini.Set(f, "KotorFix", "MoviesResFix", b(MoviesFix));
            Ini.Set(f, "KotorFix", "MoviesWidth", MoviesWidth.ToString());
            Ini.Set(f, "KotorFix", "MoviesHeight", MoviesHeight.ToString());
            Ini.Set(f, "KotorFix", "SubtitleFix", b(SubtitleFix));
            Ini.Set(f, "KotorFix", "ClipCursor", b(ClipCursor));
            Ini.Set(f, "KotorFix", "DpiAware", b(DpiAware));
            Ini.Set(f, "KotorFix", "BlockGamma", b(BlockGamma));
            Ini.Set(f, "KotorFix", "SkipIntro", b(SkipIntro));
        }
    }

    static class Core
    {
        public static readonly string[] HudArt = { "back", "comp0", "comp1", "load", "map", "pazaak", "store" };
        public const string HudGui = "mipc210x7.gui";

        public static bool IsGameDir(string d)
        {
            return !string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, "swkotor.exe"));
        }

        public static string FindGameDir(string saved)
        {
            if (IsGameDir(saved)) return saved;
            string d = Program.BaseDir;
            for (int i = 0; i < 3 && d != null; i++, d = Path.GetDirectoryName(d))
                if (IsGameDir(d)) return d;
            try { return InstalledGameDirs().FirstOrDefault(IsGameDir) ?? ""; } catch { return ""; }
        }

        // Where the disc version's installer, Steam and GOG say the game is (32-bit registry view)
        static IEnumerable<string> InstalledGameDirs()
        {
            const string HKLM = @"HKEY_LOCAL_MACHINE\SOFTWARE\";
            yield return Registry.GetValue(HKLM + @"BioWare\SW\KOTOR", "Path", null) as string;
            yield return Registry.GetValue(HKLM + @"GOG.com\Games\1207666283", "path", null) as string;
            string steam = Registry.GetValue(HKLM + @"Valve\Steam", "InstallPath", null) as string;
            if (string.IsNullOrEmpty(steam)) yield break;
            yield return Path.Combine(steam, @"steamapps\common\swkotor");
            string vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf"); // the other Steam library folders
            if (!File.Exists(vdf)) yield break;
            foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                yield return Path.Combine(m.Groups[1].Value.Replace(@"\\", @"\"), @"steamapps\common\swkotor");
        }

        // Folder holding fws_kotor_gff.dll, mipc210x7.gui and template_*.jpg
        public static string FindResources()
        {
            var cands = new List<string> { Path.Combine(Program.BaseDir, "resources") };
            string rel = @"PluginCache\FWS_Plugins\Modules\SWKOTOR\Dependencies\Resources";
            foreach (var root in new[] {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Flawless"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Flawless Widescreen"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Flawless Widescreen") })
                cands.Add(Path.Combine(root, rel));
            foreach (var c in cands)
                if (File.Exists(Path.Combine(c, "fws_kotor_gff.dll")) && File.Exists(Path.Combine(c, HudGui))) return c;
            return null;
        }

        // 16:9 HUD box inside the screen (pillar-boxed on ultrawide)
        public static void HudBox(int w, int h, out int x, out int y, out int bw, out int bh)
        {
            x = 0; y = 0; bw = w; bh = h;
            if (w * 9 > h * 16 + 9) { bw = (int)Math.Round(h * 16.0 / 9.0); x = (w - bw) / 2; }
        }

        // fixRows: pictures whose width isn't a multiple of 4 (e.g. 1366) lose their colors, so they are made up to 3 pixels
        // wider; the game centers them. Don't cut them back to the exact width: the game reads rows in steps of 4 bytes
        // and would draw the picture slanted. Without fixRows the output is exactly what versions up to 1.2 wrote.
        public static string GenerateHud(string resDir, string outDir, int w, int h, bool fixRows = true)
        {
            int imgW = fixRows ? (w + 3) & ~3 : w;
            Directory.CreateDirectory(outDir);
            Native.SetDllDirectoryW(resDir);
            IntPtr mod = Native.LoadLibraryW(Path.Combine(resDir, "fws_kotor_gff.dll"));
            Native.SetDllDirectoryW(null);
            if (mod == IntPtr.Zero)
                throw new Exception(L.T("fws_kotor_gff.dll yüklenemedi (hata ", "Failed to load fws_kotor_gff.dll (error ") + Marshal.GetLastWin32Error() +
                    L.T("). 32-bit Visual C++ 2010 (msvcr100) gerekli.", "). The 32-bit Visual C++ 2010 runtime (msvcr100) is required."));
            var gui = (Native.GenFn)Marshal.GetDelegateForFunctionPointer(Native.GetProcAddress(mod, "GenerateGUI"), typeof(Native.GenFn));
            var img = (Native.GenFn)Marshal.GetDelegateForFunctionPointer(Native.GetProcAddress(mod, "GenerateImages"), typeof(Native.GenFn));

            int hx, hy, hw, hh; HudBox(w, h, out hx, out hy, out hw, out hh);
            // Same parameter block the FWS SWKOTOR plugin passes (16 ints + CheckByte)
            int[] p = { 1024, 768, hx, hy, hw, hh, 0, 450, 0, 100, 1, 99, 40, 40, 110, 110, 0 };
            IntPtr mem = Marshal.AllocHGlobal(p.Length * 4);
            IntPtr wh = Marshal.AllocHGlobal(8);
            try
            {
                Marshal.Copy(p, 0, mem, p.Length);
                Marshal.Copy(new[] { imgW, h }, 0, wh, 2);
                gui(Path.Combine(resDir, HudGui), Path.Combine(outDir, HudGui), mem);
                img(resDir.TrimEnd('\\'), outDir.TrimEnd('\\'), wh);
            }
            finally { Marshal.FreeHGlobal(mem); Marshal.FreeHGlobal(wh); }
            return string.Format(L.T("HUD {0}x{1} (kutu {2},{3} {4}x{5}) üretildi -> {6}", "HUD {0}x{1} (box {2},{3} {4}x{5}) generated -> {6}"), w, h, hx, hy, hw, hh, outDir);
        }

        /* ---- HUD file ownership ----
           Other UI mods can ship files with the same names. Every file we write is recorded with its hash
           in the game folder's kotorfix.ini ([HudFiles]); a file that doesn't match its record belongs to
           someone else and is never overwritten or deleted. */

        static IEnumerable<string> HudFiles()
        {
            yield return HudGui;
            foreach (var a in HudArt) yield return "800x600" + a + ".tga";
            yield return Fade.FileName;
        }

        static string GameIni(string gameDir) { return Path.Combine(gameDir, "kotorfix.ini"); }

        static string Hash(string path)
        {
            using (var sha = new SHA256CryptoServiceProvider()) using (var f = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "");
        }

        static bool IsOurHudFile(string gameDir, string name)
        {
            string rec = Ini.Get(GameIni(gameDir), "HudFiles", name, "");
            return rec != "" && rec == Hash(Path.Combine(gameDir, "Override", name));
        }

        static string TempHudDir() { return Path.Combine(Path.GetTempPath(), "KotorLauncher_hud_" + Guid.NewGuid().ToString("N")); }

        // Versions up to 1.2 kept no record. Regenerate what they would have written (the resolution is in the
        // TGA header) and adopt the files that are identical.
        static void AdoptOldHud(string gameDir)
        {
            string ini = GameIni(gameDir), ovr = Path.Combine(gameDir, "Override"), back = Path.Combine(ovr, "800x600back.tga");
            if (HudFiles().Any(f => Ini.Get(ini, "HudFiles", f, "") != "")) return;
            string res = FindResources();
            if (res == null || !File.Exists(back)) return;
            var h = new byte[18];
            using (var f = File.OpenRead(back)) if (f.Read(h, 0, 18) != 18) return;
            int w = BitConverter.ToUInt16(h, 12), ht = BitConverter.ToUInt16(h, 14);
            if (w < 640 || ht < 480 || w > 16384 || ht > 16384) return;
            string tmp = TempHudDir();
            try
            {
                GenerateHud(res, tmp, w, ht, false);
                foreach (var f in HudFiles())
                {
                    string mine = Path.Combine(tmp, f), there = Path.Combine(ovr, f);
                    if (!File.Exists(mine) || !File.Exists(there)) continue;
                    string hash = Hash(there);
                    if (hash == Hash(mine)) Ini.Set(ini, "HudFiles", f, hash);
                }
            }
            finally { try { Directory.Delete(tmp, true); } catch { } }
        }

        // Deletes only the files this launcher generated; kept = same-named files of other mods left in place
        public static int RemoveHud(string gameDir, out int kept)
        {
            int n = 0; kept = 0;
            AdoptOldHud(gameDir);
            foreach (var f in HudFiles())
            {
                string p = Path.Combine(gameDir, "Override", f);
                if (File.Exists(p))
                {
                    if (!IsOurHudFile(gameDir, f)) { kept++; continue; }
                    File.Delete(p); n++;
                }
                Ini.Set(GameIni(gameDir), "HudFiles", f, null);
            }
            return n;
        }

        // KMRP (KOTOR Modern Restoration Patch) picks and lays out the HUD itself while the game runs.
        // Keep the list in step with other_ui_patch() in kotorfix.c.
        public static bool HasOtherUiPatch(string gameDir)
        {
            return IsGameDir(gameDir) && new[] { @"patches\kmrp.dll", @"KMRP\kpm.manifest", "KMRP_KPM.manifest" }
                .Any(f => File.Exists(Path.Combine(gameDir, f)));
        }

        // Returns whether the DLL should make the game load our HUD layout (mipc210x7.gui)
        static bool PrepareHud(Settings s, string gameDir, Action<string> log)
        {
            if (!s.GenerateHud) return false;
            if (HasOtherUiPatch(gameDir))
            {
                int kept, n = RemoveHud(gameDir, out kept);
                s.HudGeneratedFor = "";
                log(L.T("KOTOR Modern Restoration Patch bulundu: onun arayüzü kullanılıyor, HUD üretimi atlandı.", "KOTOR Modern Restoration Patch found: using its interface, HUD generation skipped.") +
                    (n > 0 ? string.Format(L.T(" Önceden ürettiğimiz {0} dosya kaldırıldı.", " Removed {0} file(s) we generated earlier."), n) : ""));
                return false;
            }

            string ovr = Path.Combine(gameDir, "Override"), gui = Path.Combine(ovr, HudGui), key = s.Width + "x" + s.Height;
            string stamp = key + " r3"; // raise the number when the generated files change, so old ones are replaced
            AdoptOldHud(gameDir);
            if (HudFiles().Any(f => !File.Exists(Path.Combine(ovr, f))) || s.HudGeneratedFor != stamp)
            {
                string res = FindResources();
                if (res == null) log(L.T("UYARI: HUD kaynakları (resources klasörü) bulunamadı, HUD üretimi atlandı.", "WARNING: HUD resources (resources folder) not found, HUD generation skipped."));
                else
                {
                    string tmp = TempHudDir();
                    try
                    {
                        GenerateHud(res, tmp, s.Width, s.Height);
                        try { Fade.Generate(gameDir, tmp, s.Width, s.Height); }
                        catch (Exception ex) { log(L.T("UYARI: ekran kararması düzeltilemedi: ", "WARNING: could not fix the screen fade: ") + ex.Message); }
                        Directory.CreateDirectory(ovr);
                        foreach (var f in HudFiles())
                        {
                            string src = Path.Combine(tmp, f), dst = Path.Combine(ovr, f);
                            if (!File.Exists(src) || (File.Exists(dst) && !IsOurHudFile(gameDir, f))) continue;
                            string hash = Hash(src);
                            File.Copy(src, dst, true);
                            Ini.Set(GameIni(gameDir), "HudFiles", f, hash);
                        }
                    }
                    finally { try { Directory.Delete(tmp, true); } catch { } }
                    s.HudGeneratedFor = stamp;
                    log(string.Format(L.T("HUD {0} için üretildi.", "HUD generated for {0}."), key));
                }
            }
            else log(L.T("HUD dosyaları zaten ", "HUD files already prepared for ") + key + L.T(" için hazır.", "."));

            if (!File.Exists(gui)) return false;
            if (IsOurHudFile(gameDir, HudGui)) return true;
            log(L.T("Override klasöründeki mipc210x7.gui başka bir moda ait; dokunulmadı ve o modun HUD'u kullanılıyor.",
                    "mipc210x7.gui in Override belongs to another mod; it was left alone and that mod's HUD is used."));
            return false;
        }

        // Stores the chosen graphics card in Windows' per-app setting. "Automatic" puts back what was there before
        // our change, and leaves a choice made in Windows itself alone. Never stops the game from launching.
        public static void SyncGpu(Settings s, Action<string> log)
        {
            if (!IsGameDir(s.GamePath)) return;
            string ini = GameIni(s.GamePath), exe = Path.GetFullPath(Path.Combine(s.GamePath, "swkotor.exe"));
            int applied = Ini.GetInt(ini, "Launcher", "GpuApplied", 0); // 0 = we changed nothing
            if (s.Gpu == Gpu.Auto && applied == 0) return;
            try
            {
                int? cur = Gpu.Get(exe);
                if (s.Gpu == Gpu.Auto)
                {
                    int old;
                    if (cur == applied) Gpu.Set(exe, int.TryParse(Ini.Get(ini, "Launcher", "GpuPrevious", ""), out old) ? old : (int?)null);
                    Ini.Set(ini, "Launcher", "GpuApplied", null); Ini.Set(ini, "Launcher", "GpuPrevious", null);
                    log(L.T("Ekran kartı seçimi Windows'a bırakıldı.", "Graphics card choice left to Windows."));
                    return;
                }
                if (cur != s.Gpu)
                {
                    Gpu.Set(exe, s.Gpu);
                    if (applied == 0 || cur != applied) Ini.Set(ini, "Launcher", "GpuPrevious", cur == null ? "none" : cur.ToString());
                    Ini.Set(ini, "Launcher", "GpuApplied", s.Gpu.ToString());
                }
                log(L.T("Ekran kartı: ", "Graphics card: ") + (Gpu.Name(s.Gpu) ?? (s.Gpu == Gpu.HighPerformance ? L.T("yüksek performans", "high performance") : L.T("güç tasarrufu", "power saving"))));
            }
            catch (Exception ex) { log(L.T("UYARI: ekran kartı seçilemedi: ", "WARNING: could not select the graphics card: ") + ex.Message); }
        }

        // Sets NVIDIA's "Vulkan/OpenGL present method" for the game while borderless mode and the option are on,
        // and puts the earlier value back when either is turned off. Never stops the game from launching.
        public static void SyncNvidia(Settings s, Action<string> log)
        {
            if (!IsGameDir(s.GamePath)) return;
            bool want = s.NvidiaFix && s.Mode == 2;
            string ini = GameIni(s.GamePath), exe = Path.Combine(s.GamePath, "swkotor.exe");
            string prev = Ini.Get(ini, "Launcher", "NvidiaPrevious", ""); // "" = we changed nothing
            if (!want && prev == "") return;
            try
            {
                using (var nv = NvPresent.Open(exe))
                {
                    if (nv == null) return; // no NVIDIA driver
                    bool isDefault; uint? cur = nv.Get(out isDefault);
                    if (!want)
                    {
                        uint old;
                        if (cur == NvPresent.PreferDxgi) nv.Set(uint.TryParse(prev, out old) ? old : (uint?)null);
                        Ini.Set(ini, "Launcher", "NvidiaPrevious", null);
                        log(L.T("NVIDIA: sunum yöntemi eski haline getirildi.", "NVIDIA: present method restored."));
                        return;
                    }
                    if (cur == NvPresent.PreferDxgi) { log(L.T("NVIDIA: sunum yöntemi zaten DXGI.", "NVIDIA: present method is already DXGI.")); return; }
                    if (cur == NvPresent.PreferNative && !isDefault)
                    {
                        log(L.T("NVIDIA: bu oyun için 'Prefer native' seçilmiş, değiştirilmedi. Borderless çalışmazsa NVIDIA Denetim Masası'nda 'Vulkan/OpenGL present method' ayarını 'Prefer layered on DXGI Swapchain' yapın.",
                                "NVIDIA: 'Prefer native' was chosen for this game, left unchanged. If borderless doesn't work, set 'Vulkan/OpenGL present method' to 'Prefer layered on DXGI Swapchain' in NVIDIA Control Panel."));
                        return;
                    }
                    nv.Set(NvPresent.PreferDxgi);
                    Ini.Set(ini, "Launcher", "NvidiaPrevious", isDefault ? "default" : cur.ToString());
                    log(L.T("NVIDIA: sunum yöntemi bu oyun için 'Prefer layered on DXGI Swapchain' yapıldı.", "NVIDIA: present method set to 'Prefer layered on DXGI Swapchain' for this game."));
                }
            }
            catch (Exception ex)
            {
                log(L.T("UYARI: NVIDIA ayarı değiştirilemedi (", "WARNING: could not change the NVIDIA setting (") + ex.Message +
                    L.T("). Elle: NVIDIA Denetim Masası > 3D ayarlarını yönet > Program Ayarları > swkotor.exe > Vulkan/OpenGL present method.",
                        "). By hand: NVIDIA Control Panel > Manage 3D settings > Program Settings > swkotor.exe > Vulkan/OpenGL present method."));
            }
        }

        public static void WriteGameIni(string gameDir, Settings s)
        {
            string f = Path.Combine(gameDir, "swkotor.ini");
            string fs = s.Mode == 0 ? "1" : "0";
            foreach (var sec in new[] { "Graphics Options", "Display Options" })
            {
                if (sec == "Display Options" && Ini.Get(f, sec, "Width", "") == "") continue; // only if present
                Ini.Set(f, sec, "Width", s.Width.ToString());
                Ini.Set(f, sec, "Height", s.Height.ToString());
                Ini.Set(f, sec, "FullScreen", fs);
            }
            Ini.Set(f, "Graphics Options", "AllowWindowedMode", "1");
        }

        public const string ProxyName = "dinput8.dll";

        static bool IsOurProxy(string path)
        {
            try { return Encoding.ASCII.GetString(File.ReadAllBytes(path)).Contains("kotorfix loaded"); } catch { return false; }
        }

        // The fix ships as a dinput8.dll proxy: swkotor.exe loads it itself at startup (it imports
        // DirectInput8Create), so nothing is injected. Copy it next to swkotor.exe if needed.
        public static void InstallProxy(string gameDir, Action<string> log)
        {
            string src = Path.Combine(Program.BaseDir, ProxyName);
            string dst = Path.Combine(gameDir, ProxyName);
            if (string.Equals(Path.GetFullPath(src), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase)) return;
            if (!File.Exists(src)) throw new Exception(L.T("dinput8.dll launcher'ın yanında bulunamadı: ", "dinput8.dll not found next to the launcher: ") + src);
            if (File.Exists(dst))
            {
                if (!IsOurProxy(dst))
                    throw new Exception(L.T("Oyun klasöründe başka bir mod'a ait dinput8.dll var; üzerine yazılmadı: ",
                                            "The game folder already has a dinput8.dll from another mod; not overwriting: ") + dst);
                if (new FileInfo(dst).Length == new FileInfo(src).Length && File.ReadAllBytes(dst).SequenceEqual(File.ReadAllBytes(src))) return;
            }
            File.Copy(src, dst, true);
            log(L.T("dinput8.dll oyun klasörüne kuruldu.", "Installed dinput8.dll into the game folder."));
        }

        public static void UninstallProxy(string gameDir)
        {
            string dst = Path.Combine(gameDir, ProxyName);
            if (File.Exists(dst) && IsOurProxy(dst)) File.Delete(dst);
        }

        public static void LaunchPlain(string gameDir)
        {
            var psi = new ProcessStartInfo(Path.Combine(gameDir, "swkotor.exe")) { WorkingDirectory = gameDir, UseShellExecute = false };
            Process.Start(psi);
        }

        public static bool IsRunning(string name) { return Process.GetProcessesByName(name).Length > 0; }

        // Full launch pipeline; log receives progress lines. Returns true on success.
        // Steam build: swkotor.exe is wrapped by SteamStub DRM (".bind" section) and must be started by Steam.
        public static bool IsSteamExe(string gameDir)
        {
            try
            {
                byte[] d = File.ReadAllBytes(Path.Combine(gameDir, "swkotor.exe"));
                int pe = BitConverter.ToInt32(d, 0x3C);
                int n = BitConverter.ToUInt16(d, pe + 6), opt = BitConverter.ToUInt16(d, pe + 20);
                for (int i = 0; i < n; i++)
                    if (Encoding.ASCII.GetString(d, pe + 24 + opt + i * 40, 5) == ".bind") return true;
            }
            catch { }
            return File.Exists(Path.Combine(gameDir, "steam_api.dll"));
        }

        public static bool Launch(Settings s, Action<string> log)
        {
            string game = s.GamePath;
            if (!IsGameDir(game)) throw new Exception(L.T("Oyun klasörü bulunamadı (swkotor.exe yok).", "Game folder not found (no swkotor.exe)."));
            if (IsRunning("swkotor")) throw new Exception(L.T("Oyun zaten çalışıyor.", "The game is already running."));
            if (IsRunning("FlawlessWidescreen"))
                throw new Exception(L.T("Flawless Widescreen açık. FWS oyuna bağlanıp aynı yamaları tekrar uygulamaya çalışır ", "Flawless Widescreen is running. FWS attaches to the game and re-applies the same patches, ") +
                    L.T("ve oyunu kilitler. Bu launcher FWS'in tüm düzeltmelerini zaten içeriyor; lütfen FWS'i kapatın.", "which freezes the game. This launcher already includes all FWS fixes; please close FWS."));

            s.Save();
            WriteGameIni(game, s);
            log(string.Format("swkotor.ini: {0}x{1}, FullScreen={2}", s.Width, s.Height, s.Mode == 0 ? 1 : 0));

            bool hudFix = PrepareHud(s, game, log);
            s.Save();

            // settings for the proxy live next to it, in the game folder
            string gameIni = GameIni(game);
            if (!string.Equals(Path.GetFullPath(gameIni), Path.GetFullPath(Settings.IniPath), StringComparison.OrdinalIgnoreCase))
                s.SaveTo(gameIni);
            Ini.Set(gameIni, "KotorFix", "HudFix", hudFix ? "1" : "0");
            InstallProxy(game, log);
            SyncGpu(s, log);
            SyncNvidia(s, log);

            if (IsSteamExe(game))
            {
                // Steam build (SteamStub DRM): let Steam start it; the proxy is loaded either way
                Process.Start("steam://rungameid/32370");
                log(L.T("Oyun Steam üzerinden başlatılıyor. Ayrıntılar: kotorfix.log (oyun klasörü)", "Starting the game through Steam. Details: kotorfix.log (game folder)"));
            }
            else
            {
                LaunchPlain(game);
                log(L.T("Oyun başlatıldı. Ayrıntılar: kotorfix.log (oyun klasörü)", "Game started. Details: kotorfix.log (game folder)"));
            }
            return true;
        }
    }

}
