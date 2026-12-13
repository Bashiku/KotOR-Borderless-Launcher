// Graphics card choice for swkotor.exe on PCs with two GPUs (typically laptops).
// Uses Windows' own per-app setting (Settings > Display > Graphics settings), which also applies to OpenGL
// programs and works for every vendor. Stored per user, so no administrator rights are needed.
using System;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace KotorLauncher
{
    static class Gpu
    {
        public const int Auto = 0, PowerSaving = 1, HighPerformance = 2; // Windows' GpuPreference values
        const string KeyPath = @"Software\Microsoft\DirectX\UserGpuPreferences", Field = "GpuPreference=";

        // The value is a list such as "AutoHDREnable=1;GpuPreference=2;"; the other fields are kept as they are
        static string[] Fields(string exe)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(KeyPath))
                return ((k == null ? null : k.GetValue(exe) as string) ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        }

        // null = no choice stored for this program
        public static int? Get(string exe)
        {
            int v; string f = Fields(exe).FirstOrDefault(x => x.StartsWith(Field, StringComparison.OrdinalIgnoreCase));
            return f != null && int.TryParse(f.Substring(Field.Length), out v) ? v : (int?)null;
        }

        public static void Set(string exe, int? pref)
        {
            var rest = Fields(exe).Where(x => !x.StartsWith(Field, StringComparison.OrdinalIgnoreCase)).ToList();
            if (pref != null) rest.Add(Field + pref);
            using (var k = Registry.CurrentUser.CreateSubKey(KeyPath))
                if (rest.Count == 0) k.DeleteValue(exe, false);
                else k.SetValue(exe, string.Join(";", rest) + ";", RegistryValueKind.String);
        }

        [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid iid, out IntPtr factory);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FEnum(IntPtr self, uint index, int pref, ref Guid iid, out IntPtr adapter);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FDesc(IntPtr self, byte[] desc);

        static T Method<T>(IntPtr obj, int slot) where T : class
        {
            return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), slot * IntPtr.Size), typeof(T));
        }

        // Name of the card Windows picks for a preference; null if it can't be told (before Windows 10 1803)
        public static string Name(int pref)
        {
            IntPtr factory = IntPtr.Zero, adapter = IntPtr.Zero;
            try
            {
                var iidFactory6 = new Guid("c1b6694f-ff09-44a9-b03c-77900a0a1d17");
                var iidAdapter = new Guid("2411e7e1-12ac-4ccf-bd14-9798e8534dc0");
                if (CreateDXGIFactory1(ref iidFactory6, out factory) != 0) return null;
                // IDXGIFactory6::EnumAdapterByGpuPreference; DXGI_GPU_PREFERENCE has the same values as GpuPreference
                if (Method<FEnum>(factory, 29)(factory, 0, pref, ref iidAdapter, out adapter) != 0) return null;
                var desc = new byte[512];                       // DXGI_ADAPTER_DESC starts with WCHAR Description[128]
                if (Method<FDesc>(adapter, 8)(adapter, desc) != 0) return null;
                string s = System.Text.Encoding.Unicode.GetString(desc, 0, 256);
                int end = s.IndexOf('\0');
                return (end < 0 ? s : s.Substring(0, end)).Replace("(R)", "").Replace("(TM)", "").Trim();
            }
            catch { return null; }
            finally
            {
                if (adapter != IntPtr.Zero) Marshal.Release(adapter);
                if (factory != IntPtr.Zero) Marshal.Release(factory);
            }
        }
    }
}
