using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace BowCursor
{
    // Use the Unicode shell API for both names and targets regardless of the ANSI code page.
    internal sealed class ShellShortcut : IDisposable
    {
        // MS-SHLLINK ShellLinkHeader.LinkFlags, SLDF_HAS_DARWINID. These
        // are Windows Installer entry points. Their apparent executable can
        // be derived from the icon path instead of a regular file target.
        public static bool IsAdvertised(byte[] bytes) =>
            bytes != null && bytes.Length >= 0x4C && BitConverter.ToUInt32(bytes, 0) == 0x4C &&
            (BitConverter.ToUInt32(bytes, 20) & 0x1000) != 0;

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int length, IntPtr findData, uint flags);
            void GetIDList(out IntPtr id);
            void SetIDList(IntPtr id);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder description, int length);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string description);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder directory, int length);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string directory);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int length);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out ushort hotkey);
            void SetHotkey(ushort hotkey);
            void GetShowCmd(out int show);
            void SetShowCmd(int show);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int length, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
            void Resolve(IntPtr hwnd, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
        }

        readonly IShellLinkW link;
        readonly string file;
        public ShellShortcut(string path)
        {
            file = Path.GetFullPath(path);
            link = (IShellLinkW)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"), true));
            try { if (File.Exists(file)) ((IPersistFile)link).Load(file, 0); }
            catch { Dispose(); throw; }
        }

        public string TargetPath
        {
            get
            {
                var buffer = new StringBuilder(32768);
                link.GetPath(buffer, buffer.Capacity, IntPtr.Zero, 4);
                return buffer.ToString();
            }
            set => link.SetPath(value);
        }

        public string Arguments
        {
            get
            {
                var buffer = new StringBuilder(32768);
                link.GetArguments(buffer, buffer.Capacity);
                return buffer.ToString();
            }
            set => link.SetArguments(value ?? "");
        }

        public string Description { set => link.SetDescription(value); }
        public string WorkingDirectory { set => link.SetWorkingDirectory(value); }
        public string IconLocation
        {
            get
            {
                var buffer = new StringBuilder(32768);
                link.GetIconLocation(buffer, buffer.Capacity, out int index);
                return buffer.ToString() + "," + index;
            }
            set
            {
                int i = value.LastIndexOf(',');
                if (i < 0 || !int.TryParse(value.Substring(i + 1), out var index))
                    throw new InvalidDataException("Некорректный индекс иконки.");
                link.SetIconLocation(value.Substring(0, i), index);
            }
        }
        public void Save() => ((IPersistFile)link).Save(file, true);
        public void Dispose() => Marshal.FinalReleaseComObject(link);
    }
}
