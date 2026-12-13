// NVIDIA driver setting "Vulkan/OpenGL present method" for swkotor.exe, set through NVAPI.
// KotOR renders with OpenGL. With the driver's native present path a borderless window can stay black or
// behave like exclusive fullscreen; "Prefer layered on DXGI Swapchain" fixes that. This is the same switch
// as NVIDIA Control Panel > Manage 3D settings > Program Settings, so users don't have to set it by hand.
// IDs and struct layouts: https://github.com/NVIDIA/nvapi (NvApiDriverSettings.h, nvapi_interface.h, nvapi.h)
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace KotorLauncher
{
    class NvException : Exception
    {
        public NvException(string fn, int status) : base("NVAPI " + fn + ": " + status) { }
    }

    // One driver-settings session. Only touches the profile that swkotor.exe belongs to, never the global one.
    class NvPresent : IDisposable
    {
        public const uint PreferNative = 0;        // OGL_CPL_PREFER_DXPRESENT_PREFER_DISABLED
        public const uint PreferDxgi = 1;          // OGL_CPL_PREFER_DXPRESENT_PREFER_ENABLED
        const uint SettingId = 0x20D690F8;         // OGL_CPL_PREFER_DXPRESENT_ID
        const string ProfileName = "KotOR Borderless Launcher";

        const int NotFoundSetting = -160, NotFoundProfile = -163, NotFoundExe = -166;

        // NvAPI_UnicodeString is 2048 UTF-16 units
        const int Str = 4096;
        const int ProfileSize = 4 + Str + 4 * 4, AppSize = 8 + 3 * Str, SettingSize = 4 + Str + 5 * 4 + 2 * 4100;
        const int OffType = 4 + Str + 4, OffLocation = OffType + 4, OffIsPredefined = OffLocation + 4, OffCurrent = 4 + Str + 5 * 4 + 4100;

        [DllImport("nvapi.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
        static extern IntPtr QueryInterface(uint id);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int F0();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FOut(out IntPtr h);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int F1(IntPtr h);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FFindProfile(IntPtr s, byte[] name, out IntPtr prof);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FFindApp(IntPtr s, byte[] name, out IntPtr prof, byte[] app);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FCreateProfile(IntPtr s, byte[] info, out IntPtr prof);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FStruct(IntPtr s, IntPtr prof, byte[] data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FGet(IntPtr s, IntPtr prof, uint id, byte[] setting);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FId(IntPtr s, IntPtr prof, uint id);

        static T Fn<T>(uint id) where T : class
        {
            IntPtr p = QueryInterface(id);
            if (p == IntPtr.Zero) throw new NvException("QueryInterface " + id.ToString("X8"), -3);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
        }
        static void Check(string fn, int st) { if (st != 0) throw new NvException(fn, st); }

        static byte[] NvStr(string s)
        {
            var b = new byte[Str];
            Encoding.Unicode.GetBytes(s, 0, Math.Min(s.Length, Str / 2 - 1), b, 0);
            return b;
        }
        static byte[] Struct(int size) { var b = new byte[size]; Put(b, 0, (uint)size | 1u << 16); return b; } // version 1
        static void Put(byte[] b, int off, uint v) { BitConverter.GetBytes(v).CopyTo(b, off); }

        IntPtr session;
        readonly string exe;

        NvPresent(string exePath) { exe = exePath; }

        // null when there is no NVIDIA driver on this PC
        public static NvPresent Open(string exePath)
        {
            try { if (Fn<F0>(0x0150E828)() != 0) return null; }  // NvAPI_Initialize
            catch (DllNotFoundException) { return null; }
            catch (EntryPointNotFoundException) { return null; }
            catch (BadImageFormatException) { return null; }
            var n = new NvPresent(exePath);
            try
            {
                Check("DRS_CreateSession", Fn<FOut>(0x0694D52E)(out n.session));
                Check("DRS_LoadSettings", Fn<F1>(0x375DBD6B)(n.session));
                return n;
            }
            catch { n.Dispose(); throw; }
        }

        public void Dispose()
        {
            if (session != IntPtr.Zero) { try { Fn<F1>(0xDAD9CFF8)(session); } catch { } session = IntPtr.Zero; }
            try { Fn<F0>(0xD22BDD7E)(); } catch { }
        }

        // Profile the driver uses for the game (NVIDIA's predefined one, or one the user made); zero if none
        IntPtr FindProfile()
        {
            IntPtr prof;
            int st = Fn<FFindApp>(0xEEE566B2)(session, NvStr(exe.Replace('\\', '/').ToLowerInvariant()), out prof, Struct(AppSize));
            if (st == NotFoundExe) return IntPtr.Zero;
            Check("DRS_FindApplicationByName", st);
            return prof;
        }

        IntPtr FindOrCreateProfile()
        {
            IntPtr prof = FindProfile();
            if (prof != IntPtr.Zero) return prof;
            int st = Fn<FFindProfile>(0x7E4A9A0B)(session, NvStr(ProfileName), out prof);
            if (st == NotFoundProfile)
            {
                var info = Struct(ProfileSize);
                NvStr(ProfileName).CopyTo(info, 4);
                st = Fn<FCreateProfile>(0xCC176068)(session, info, out prof);
            }
            Check("DRS_CreateProfile", st);
            var app = Struct(AppSize);
            NvStr(System.IO.Path.GetFileName(exe).ToLowerInvariant()).CopyTo(app, 8);
            NvStr("Star Wars: Knights of the Old Republic").CopyTo(app, 8 + Str);
            Check("DRS_CreateApplication", Fn<FStruct>(0x4347A9DE)(session, prof, app));
            return prof;
        }

        // Value in the game's own profile; null = not set there (the global value applies).
        // isDefault: nobody chose it, it is unset or NVIDIA's own predefined value.
        public uint? Get(out bool isDefault)
        {
            isDefault = true;
            IntPtr prof = FindProfile();
            if (prof == IntPtr.Zero) return null;
            var s = Struct(SettingSize);
            int st = Fn<FGet>(0x73BF8338)(session, prof, SettingId, s);
            if (st == NotFoundSetting) return null;
            Check("DRS_GetSetting", st);
            if (BitConverter.ToUInt32(s, OffLocation) != 0) return null; // inherited, not from this profile
            isDefault = BitConverter.ToUInt32(s, OffIsPredefined) != 0;
            return BitConverter.ToUInt32(s, OffCurrent);
        }

        // null = back to NVIDIA's predefined value, or unset if the profile has none
        public void Set(uint? value)
        {
            if (value == null)
            {
                IntPtr prof = FindProfile();
                if (prof == IntPtr.Zero) return;
                int st = Fn<FId>(0x53F0381E)(session, prof, SettingId);
                if (st == NotFoundSetting) return;
                Check("DRS_RestoreProfileDefaultSetting", st);
            }
            else
            {
                var s = Struct(SettingSize);
                Put(s, 4 + Str, SettingId);
                Put(s, OffType, 0);            // NVDRS_DWORD_TYPE
                Put(s, OffCurrent, value.Value);
                Check("DRS_SetSetting", Fn<FStruct>(0x577DD202)(session, FindOrCreateProfile(), s));
            }
            Check("DRS_SaveSettings", Fn<F1>(0xFCBC7E14)(session));
        }
    }
}
