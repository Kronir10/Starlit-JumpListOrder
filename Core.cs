// Starlit Jump List Order - core (no user interface code in this file).
// Compiled at start-up by Windows PowerShell 5.1, so it keeps to C# 5 and to mscorlib/System.dll.
//
// What it does: reads an app's pinned jump list items and changes their order through the same
// Windows shell object that File Explorer uses when you pin and unpin. The interface is not
// documented by Microsoft; its layout here follows the open-source Open-Shell menu.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace StarlitJump
{
    // ------------------------------------------------------------------ COM interfaces

    // Windows 10 build 10547 and later, including Windows 11
    [ComImport, Guid("E9C5EF8D-FD41-4F72-BA87-EB03BAD5817C"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAutoDestList10
    {
        [PreserveSig] int Initialize([MarshalAs(UnmanagedType.LPWStr)] string appId, [MarshalAs(UnmanagedType.LPWStr)] string lnkPath, [MarshalAs(UnmanagedType.LPWStr)] string unused);
        [PreserveSig] int HasList(out int hasList);
        [PreserveSig] int GetList(int listType, uint maxCount, uint flags, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object list);
        [PreserveSig] int AddUsagePoint(IntPtr item);
        // pinIndex: 0 and up = put at that position, -1 = pin at the end, -2 = unpin
        [PreserveSig] int PinItem([MarshalAs(UnmanagedType.IUnknown)] object item, int pinIndex);
    }

    // Windows 7, 8 and the first Windows 10 builds
    [ComImport, Guid("BC10DCE3-62F2-4BC6-AF37-DB46ED7873C4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAutoDestList7
    {
        [PreserveSig] int Initialize([MarshalAs(UnmanagedType.LPWStr)] string appId, [MarshalAs(UnmanagedType.LPWStr)] string lnkPath, [MarshalAs(UnmanagedType.LPWStr)] string unused);
        [PreserveSig] int HasList(out int hasList);
        [PreserveSig] int GetList(int listType, uint maxCount, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object list);
        [PreserveSig] int AddUsagePoint(IntPtr item);
        [PreserveSig] int PinItem([MarshalAs(UnmanagedType.IUnknown)] object item, int pinIndex);
    }

    [ComImport, Guid("92CA9DCD-5622-4BBA-A805-5E9F541BD8C9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IObjectArray
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object item);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellItem
    {
        [PreserveSig] int BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
        [PreserveSig] int GetParent(out IntPtr parent);
        [PreserveSig] int GetDisplayName(uint sigdn, out IntPtr name);
        [PreserveSig] int GetAttributes(uint mask, out uint attributes);
        [PreserveSig] int Compare(IntPtr other, uint hint, out int order);
    }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellLinkW
    {
        [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int cch, IntPtr findData, uint flags);
        [PreserveSig] int GetIDList(out IntPtr pidl);
        [PreserveSig] int SetIDList(IntPtr pidl);
        [PreserveSig] int GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int cch);
        [PreserveSig] int SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        [PreserveSig] int GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int cch);
        [PreserveSig] int SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
        [PreserveSig] int GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int cch);
        [PreserveSig] int SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        [PreserveSig] int GetHotkey(out ushort hotkey);
        [PreserveSig] int SetHotkey(ushort hotkey);
        [PreserveSig] int GetShowCmd(out int showCmd);
        [PreserveSig] int SetShowCmd(int showCmd);
        [PreserveSig] int GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder iconPath, int cch, out int iconIndex);
    }

    [ComImport, Guid("0000010B-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPersistFile
    {
        [PreserveSig] int GetClassID(out Guid classId);
        [PreserveSig] int IsDirty();
        [PreserveSig] int Load([MarshalAs(UnmanagedType.LPWStr)] string fileName, uint mode);
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct PROPERTYKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    // 16 bytes in a 32-bit process, 24 bytes in a 64-bit one
    [StructLayout(LayoutKind.Sequential)]
    internal struct PROPVARIANT
    {
        public ushort vt;
        public ushort r1;
        public ushort r2;
        public ushort r3;
        public IntPtr p1;
        public IntPtr p2;
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct SIZE
    {
        public int cx;
        public int cy;
    }

    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbitmap);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct BITMAP
    {
        public int bmType;
        public int bmWidth;
        public int bmHeight;
        public int bmWidthBytes;
        public ushort bmPlanes;
        public ushort bmBitsPixel;
        public IntPtr bmBits;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct BITMAPINFO
    {
        public int biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public int biCompression;
        public int biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public int biClrUsed;
        public int biClrImportant;
        public uint mask1;
        public uint mask2;
        public uint mask3;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct ICONINFO
    {
        public int fIcon;
        public int xHotspot;
        public int yHotspot;
        public IntPtr hbmMask;
        public IntPtr hbmColor;
    }

    internal static class Native
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint PrivateExtractIcons(string file, int index, int width, int height, [Out] IntPtr[] icons, [Out] uint[] ids, uint count, uint flags);

        [DllImport("user32.dll")]
        public static extern bool GetIconInfo(IntPtr icon, out ICONINFO info);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr icon);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHCreateItemFromParsingName(string path, IntPtr bindContext, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object item);

        [DllImport("propsys.dll")]
        public static extern int PropVariantToStringAlloc(ref PROPVARIANT value, out IntPtr text);

        [DllImport("ole32.dll")]
        public static extern int PropVariantClear(ref PROPVARIANT value);

        [DllImport("gdi32.dll")]
        public static extern int GetObject(IntPtr handle, int size, out BITMAP bitmap);

        [DllImport("gdi32.dll")]
        public static extern int GetDIBits(IntPtr hdc, IntPtr hbitmap, uint start, uint lines, [Out] byte[] bits, ref BITMAPINFO info, uint usage);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr handle);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [StructLayout(LayoutKind.Sequential)]
        public struct MARGINS { public int Left, Right, Top, Bottom; }

        [DllImport("dwmapi.dll")]
        public static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);
    }

    // ------------------------------------------------------------------ data shown in the window

    public sealed class IconData
    {
        public int Width;
        public int Height;
        public byte[] Pixels;   // 32-bit, top row first, premultiplied alpha
    }

    public sealed class AppEntry
    {
        public string Name { get; set; }
        public string AppId { get; set; }
        public string Hash { get; set; }
        public string FilePath { get; set; }
        public string IconSource { get; set; }
        public int PinCount { get; set; }

        private object _icon;
        public object Icon
        {
            get { return _icon; }
            set { _icon = Core.Unwrap(value); }
        }
    }

    public sealed class PinEntry : INotifyPropertyChanged
    {
        private int _position;
        private bool _isLast;
        private object _icon;

        public string Title { get; set; }
        public string Detail { get; set; }
        public string Key { get; set; }
        public IconData RawIcon { get; set; }

        public int Position
        {
            get { return _position; }
            set { if (_position != value) { _position = value; Raise("Position"); } }
        }

        // the constellation line ends here
        public bool IsLast
        {
            get { return _isLast; }
            set { if (_isLast != value) { _isLast = value; Raise("IsLast"); } }
        }

        public object Icon
        {
            get { return _icon; }
            set { _icon = Core.Unwrap(value); Raise("Icon"); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void Raise(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }

    public sealed class PinList : ObservableCollection<PinEntry>
    {
        public void Renumber()
        {
            for (int i = 0; i < Count; i++)
            {
                this[i].Position = i + 1;
                this[i].IsLast = i == Count - 1;
            }
        }

        public bool MoveTo(int from, int to)
        {
            if (from < 0 || from >= Count || to < 0 || to >= Count || from == to) return false;
            Move(from, to);
            Renumber();
            return true;
        }

        // Takes an item off the list shown in the window; returns where it was, or -1.
        public int RemoveEntry(PinEntry entry)
        {
            int at = IndexOf(entry);
            if (at < 0) return -1;
            RemoveAt(at);
            Renumber();
            return at;
        }

        public string[] Keys()
        {
            string[] keys = new string[Count];
            for (int i = 0; i < Count; i++) keys[i] = this[i].Key;
            return keys;
        }

        // one string that changes whenever the order changes
        public string OrderStamp()
        {
            return string.Join("\n", Keys());
        }

        public void SortByTitle()
        {
            List<PinEntry> sorted = new List<PinEntry>(this);
            sorted.Sort(delegate(PinEntry a, PinEntry b) { return string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase); });
            for (int i = 0; i < sorted.Count; i++)
            {
                int at = IndexOf(sorted[i]);
                if (at != i) Move(at, i);
            }
            Renumber();
        }
    }

    // ------------------------------------------------------------------ the reorder logic

    public interface IPinBackend
    {
        List<string> ReadKeys();            // pinned items top to bottom, null when they can't be read
        int Pin(string key, int index);     // 0 and up = position, -1 = pin at the end, -2 = unpin; returns an HRESULT
    }

    public sealed class ApplyResult
    {
        public bool Ok;
        public bool NeedsReload;
        public bool Changed;        // something was written, whether or not the result is right
        public bool Restored;       // the backup was copied back
        public string Method = "";
        public string Message = "";
        public List<string> Final;
    }

    public static class Reorder
    {
        public static bool SameOrder(IList<string> a, IList<string> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
            return true;
        }

        public static bool SameSet(IList<string> a, IList<string> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            List<string> x = new List<string>(a);
            List<string> y = new List<string>(b);
            x.Sort(StringComparer.Ordinal);
            y.Sort(StringComparer.Ordinal);
            return SameOrder(x, y);
        }

        public static bool HasDuplicates(IList<string> a)
        {
            Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.Ordinal);
            for (int i = 0; i < a.Count; i++)
            {
                if (seen.ContainsKey(a[i])) return true;
                seen[a[i]] = true;
            }
            return false;
        }

        private static bool Rebuild(IPinBackend backend, IList<string> order, StringBuilder trace)
        {
            List<string> now = backend.ReadKeys();
            if (now == null) { trace.AppendLine("rebuild: cannot read the list"); return false; }
            for (int i = 0; i < now.Count; i++)
            {
                int hr = backend.Pin(now[i], -2);
                if (hr < 0) trace.AppendLine("rebuild: unpin " + i + " failed 0x" + hr.ToString("X8"));
            }
            for (int i = 0; i < order.Count; i++)
            {
                int hr = backend.Pin(order[i], -1);
                if (hr < 0) trace.AppendLine("rebuild: pin " + i + " failed 0x" + hr.ToString("X8"));
            }
            return true;
        }

        // Unpins whatever is pinned now but missing from the wanted list, then puts the rest in order.
        public static ApplyResult ApplyChanges(IPinBackend backend, IList<string> desired, bool allowRebuild, StringBuilder trace)
        {
            ApplyResult result = new ApplyResult();
            List<string> current = backend.ReadKeys();
            if (current == null)
            {
                result.Message = "The pinned items could not be read.";
                return result;
            }
            result.Final = current;
            if (HasDuplicates(current) || HasDuplicates(desired))
            {
                result.Message = "Two pinned items look identical, so they can't be changed safely.";
                return result;
            }
            Dictionary<string, bool> wanted = new Dictionary<string, bool>(StringComparer.Ordinal);
            for (int i = 0; i < desired.Count; i++) wanted[desired[i]] = true;
            Dictionary<string, bool> present = new Dictionary<string, bool>(StringComparer.Ordinal);
            for (int i = 0; i < current.Count; i++) present[current[i]] = true;
            for (int i = 0; i < desired.Count; i++)
            {
                if (!present.ContainsKey(desired[i]))
                {
                    result.NeedsReload = true;
                    result.Message = "The pinned items changed while this window was open. The list has been reloaded; make your changes again.";
                    return result;
                }
            }
            List<string> remove = new List<string>();
            for (int i = 0; i < current.Count; i++) if (!wanted.ContainsKey(current[i])) remove.Add(current[i]);
            if (remove.Count == 0) return ApplyOrder(backend, desired, allowRebuild, trace);

            for (int i = 0; i < remove.Count; i++)
            {
                int hr = backend.Pin(remove[i], -2);
                result.Changed = true;
                if (hr < 0) trace.AppendLine("unpin: item " + i + " failed 0x" + hr.ToString("X8"));
            }
            List<string> after = backend.ReadKeys();
            if (after != null) result.Final = after;
            trace.AppendLine("unpin: " + remove.Count + " item(s), result " + (SameSet(after, desired) ? "matches" : "does not match"));
            if (!SameSet(after, desired))
            {
                result.Message = "Windows did not unpin " + (remove.Count == 1 ? "the item." : "the items.");
                return result;
            }
            string unpinned = "Unpinned " + remove.Count + (remove.Count == 1 ? " item" : " items");
            if (SameOrder(after, desired))
            {
                result.Ok = true;
                result.Method = "unpin";
                result.Message = unpinned + ".";
                return result;
            }
            ApplyResult order = ApplyOrder(backend, desired, allowRebuild, trace);
            order.Changed = true;
            order.Method = "unpin+" + order.Method;
            if (order.Ok) order.Message = unpinned + " and saved the order.";
            return order;
        }

        // Puts the pinned items into the order given. allowRebuild permits the unpin-everything-and-pin-again
        // method, which the caller should only allow when it has a backup.
        public static ApplyResult ApplyOrder(IPinBackend backend, IList<string> desired, bool allowRebuild, StringBuilder trace)
        {
            ApplyResult result = new ApplyResult();
            List<string> current = backend.ReadKeys();
            if (current == null)
            {
                result.Message = "The pinned items could not be read.";
                return result;
            }
            result.Final = current;
            if (HasDuplicates(current) || HasDuplicates(desired))
            {
                result.Message = "Two pinned items look identical, so their order can't be set safely.";
                return result;
            }
            if (!SameSet(current, desired))
            {
                result.NeedsReload = true;
                result.Message = "The pinned items changed while this window was open. The list has been reloaded; set the order again.";
                return result;
            }
            if (SameOrder(current, desired))
            {
                result.Ok = true;
                result.Method = "none";
                result.Message = "The items are already in that order.";
                return result;
            }

            // Method 1: move one item at a time to its place, working from the top. Every move is upward,
            // which is the case Windows' own drag-to-reorder used. The list is read again after each move,
            // so it does not matter whether Windows inserts the item or swaps it with the one in its way.
            int moves = 0;
            List<string> after = current;
            for (int i = 0; i < desired.Count; i++)
            {
                if (after == null || after.Count != desired.Count) break;
                if (string.Equals(after[i], desired[i], StringComparison.Ordinal)) continue;
                int hr = backend.Pin(desired[i], i);
                moves++;
                result.Changed = true;
                if (hr < 0)
                {
                    trace.AppendLine("move: item to position " + i + " failed 0x" + hr.ToString("X8"));
                    break;
                }
                after = backend.ReadKeys();
                if (after == null || after.Count != desired.Count || !string.Equals(after[i], desired[i], StringComparison.Ordinal))
                {
                    trace.AppendLine("move: item did not arrive at position " + i);
                    break;
                }
            }
            if (moves > 0) after = backend.ReadKeys();
            trace.AppendLine("move: " + moves + " call(s), result " + (SameOrder(after, desired) ? "matches" : "does not match"));
            if (SameOrder(after, desired))
            {
                result.Ok = true;
                result.Method = "move";
                result.Final = after;
                result.Message = "Order saved.";
                return result;
            }
            if (after != null) result.Final = after;

            if (!allowRebuild)
            {
                result.Message = "Windows did not accept the new order. Nothing else was tried because no backup could be made.";
                return result;
            }

            // Method 2: unpin everything, then pin again in the wanted order.
            result.Changed = true;
            if (Rebuild(backend, desired, trace))
            {
                after = backend.ReadKeys();
                trace.AppendLine("rebuild: result " + (SameOrder(after, desired) ? "matches" : "does not match"));
                if (SameOrder(after, desired))
                {
                    result.Ok = true;
                    result.Method = "rebuild";
                    result.Final = after;
                    result.Message = "Order saved.";
                    return result;
                }

                // Method 3: the same, if this Windows build adds new pins at the top instead of the bottom.
                List<string> reversed = new List<string>(desired);
                reversed.Reverse();
                if (SameOrder(after, reversed) && Rebuild(backend, reversed, trace))
                {
                    after = backend.ReadKeys();
                    trace.AppendLine("rebuild reversed: result " + (SameOrder(after, desired) ? "matches" : "does not match"));
                    if (SameOrder(after, desired))
                    {
                        result.Ok = true;
                        result.Method = "rebuild-reversed";
                        result.Final = after;
                        result.Message = "Order saved.";
                        return result;
                    }
                }
                if (after != null) result.Final = after;
            }
            result.Message = "Windows did not keep the new order.";
            return result;
        }
    }

    // ------------------------------------------------------------------ reading a jump list file directly

    // A jump list file is an OLE compound file. This reads the start of one stream in it, which is
    // enough to see how many items a list has pinned without knowing which app it belongs to.
    public static class CompoundFile
    {
        private static uint U32(byte[] d, long at) { return BitConverter.ToUInt32(d, (int)at); }
        private static int U16(byte[] d, long at) { return BitConverter.ToUInt16(d, (int)at); }

        private const uint EndOfChain = 0xFFFFFFFE;

        public static byte[] ReadStreamStart(string path, string streamName, int count)
        {
            try
            {
                byte[] d;
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (stream.Length < 1536 || stream.Length > 64L * 1024 * 1024) return null;
                    d = new byte[stream.Length];
                    int got = 0;
                    while (got < d.Length)
                    {
                        int n = stream.Read(d, got, d.Length - got);
                        if (n <= 0) return null;
                        got += n;
                    }
                }
                if (U32(d, 0) != 0xE011CFD0 || U32(d, 4) != 0xE11AB1A1) return null;
                int sectorSize = 1 << U16(d, 30);
                int miniSize = 1 << U16(d, 32);
                if (sectorSize != 512 && sectorSize != 4096) return null;
                uint firstDirectory = U32(d, 48);
                uint miniCutoff = U32(d, 56);
                uint firstMiniFat = U32(d, 60);
                uint nextDifat = U32(d, 68);
                int perSector = sectorSize / 4;

                // the sectors that hold the allocation table
                List<uint> fatSectors = new List<uint>();
                for (int i = 0; i < 109; i++)
                {
                    uint sector = U32(d, 76 + i * 4);
                    if (sector < 0xFFFFFFFA) fatSectors.Add(sector);
                }
                int guard = 0;
                while (nextDifat < 0xFFFFFFFA && guard++ < 10000)
                {
                    long at = SectorOffset(nextDifat, sectorSize);
                    if (at + sectorSize > d.Length) return null;
                    for (int i = 0; i < perSector - 1; i++)
                    {
                        uint sector = U32(d, at + i * 4);
                        if (sector < 0xFFFFFFFA) fatSectors.Add(sector);
                    }
                    nextDifat = U32(d, at + (perSector - 1) * 4);
                }

                byte[] directory = ReadChain(d, fatSectors, sectorSize, firstDirectory, int.MaxValue);
                if (directory == null || directory.Length < 128) return null;
                uint rootStart = U32(directory, 116);

                for (int entry = 0; entry + 128 <= directory.Length; entry += 128)
                {
                    int nameBytes = U16(directory, entry + 64);
                    if (directory[entry + 66] != 2 || nameBytes < 2 || nameBytes > 64) continue;       // 2 = stream
                    string name = Encoding.Unicode.GetString(directory, entry, nameBytes - 2);
                    if (!string.Equals(name, streamName, StringComparison.OrdinalIgnoreCase)) continue;
                    uint start = U32(directory, entry + 116);
                    uint size = U32(directory, entry + 120);
                    int wanted = (int)Math.Min((uint)count, size);
                    if (wanted <= 0) return new byte[0];
                    if (size >= miniCutoff) return ReadChain(d, fatSectors, sectorSize, start, wanted);

                    // small streams live in the "mini stream", which is itself stored in the root entry's chain
                    byte[] miniFat = ReadChain(d, fatSectors, sectorSize, firstMiniFat, int.MaxValue);
                    if (miniFat == null) return null;
                    byte[] result = new byte[wanted];
                    int filled = 0;
                    uint sectorId = start;
                    guard = 0;
                    while (filled < wanted && sectorId < 0xFFFFFFFA && guard++ < 1000000)
                    {
                        byte[] piece = ReadChainRange(d, fatSectors, sectorSize, rootStart, (long)sectorId * miniSize, Math.Min(miniSize, wanted - filled));
                        if (piece == null) return null;
                        Array.Copy(piece, 0, result, filled, piece.Length);
                        filled += piece.Length;
                        if ((long)sectorId * 4 + 4 > miniFat.Length) break;
                        sectorId = U32(miniFat, (long)sectorId * 4);
                    }
                    return (filled == wanted) ? result : null;
                }
                return null;
            }
            catch { return null; }
        }

        private static long SectorOffset(uint sector, int sectorSize) { return ((long)sector + 1) * sectorSize; }

        private static uint Next(byte[] d, List<uint> fatSectors, int sectorSize, uint sector)
        {
            int perSector = sectorSize / 4;
            int table = (int)(sector / (uint)perSector);
            if (table >= fatSectors.Count) return EndOfChain;
            long at = SectorOffset(fatSectors[table], sectorSize) + (long)(sector % (uint)perSector) * 4;
            if (at + 4 > d.Length) return EndOfChain;
            return U32(d, at);
        }

        private static byte[] ReadChain(byte[] d, List<uint> fatSectors, int sectorSize, uint start, int maxBytes)
        {
            MemoryStream output = new MemoryStream();
            uint sector = start;
            int guard = 0;
            while (sector < 0xFFFFFFFA && output.Length < maxBytes && guard++ < 1000000)
            {
                long at = SectorOffset(sector, sectorSize);
                if (at >= d.Length) return null;
                int take = (int)Math.Min(sectorSize, d.Length - at);
                output.Write(d, (int)at, take);
                sector = Next(d, fatSectors, sectorSize, sector);
            }
            byte[] all = output.ToArray();
            if (all.Length <= maxBytes) return all;
            byte[] cut = new byte[maxBytes];
            Array.Copy(all, cut, maxBytes);
            return cut;
        }

        // 'count' bytes starting 'offset' bytes into the chain that begins at 'start'
        private static byte[] ReadChainRange(byte[] d, List<uint> fatSectors, int sectorSize, uint start, long offset, int count)
        {
            uint sector = start;
            int guard = 0;
            while (offset >= sectorSize && sector < 0xFFFFFFFA && guard++ < 1000000)
            {
                sector = Next(d, fatSectors, sectorSize, sector);
                offset -= sectorSize;
            }
            byte[] result = new byte[count];
            int filled = 0;
            while (filled < count && sector < 0xFFFFFFFA && guard++ < 1000000)
            {
                long at = SectorOffset(sector, sectorSize) + offset;
                int take = (int)Math.Min(sectorSize - offset, count - filled);
                if (at + take > d.Length) return null;
                Array.Copy(d, at, result, filled, take);
                filled += take;
                offset = 0;
                sector = Next(d, fatSectors, sectorSize, sector);
            }
            return (filled == count) ? result : null;
        }
    }

    // ------------------------------------------------------------------ one automatic destination list

    internal sealed class DestList
    {
        private static readonly Guid ClsidAutoList = new Guid("F0AE1542-F497-484B-A175-A20DB09144BA");
        private static readonly Guid IidObjectCollection = new Guid("5632B1A4-E38A-400A-928A-D4CD63230295");
        private static readonly Guid IidUnknown = new Guid("00000000-0000-0000-C000-000000000046");

        private IAutoDestList10 _new;
        private IAutoDestList7 _old;

        public static string LastError = "";
        public static string Variant = "";

        public static DestList Open(string appId)
        {
            try
            {
                Type type = Type.GetTypeFromCLSID(ClsidAutoList, false);
                if (type == null) { LastError = "the jump list object is not registered"; return null; }
                object raw = Activator.CreateInstance(type);
                DestList list = new DestList();
                list._new = raw as IAutoDestList10;
                if (list._new != null)
                {
                    Variant = "windows 10/11";
                    int hr = list._new.Initialize(appId, null, null);
                    if (hr < 0) { LastError = "Initialize failed 0x" + hr.ToString("X8"); return null; }
                    return list;
                }
                list._old = raw as IAutoDestList7;
                if (list._old != null)
                {
                    Variant = "windows 7/8";
                    int hr = list._old.Initialize(appId, null, null);
                    if (hr < 0) { LastError = "Initialize failed 0x" + hr.ToString("X8"); return null; }
                    return list;
                }
                Variant = "unknown";
                LastError = "this Windows build uses a jump list interface the tool does not know";
                return null;
            }
            catch (Exception ex)
            {
                LastError = ex.GetType().Name + ": " + ex.Message;
                return null;
            }
        }

        // listType 0 = pinned, 1 = recent, 2 = frequent
        public List<object> GetItems(int listType)
        {
            List<object> items = new List<object>();
            object collection = null;
            Guid riid = IidObjectCollection;
            int hr = (_new != null) ? _new.GetList(listType, 1000, 1, ref riid, out collection)
                                    : _old.GetList(listType, 1000, ref riid, out collection);
            if (hr < 0 || collection == null) return items;
            IObjectArray array = collection as IObjectArray;
            if (array == null) return items;
            uint count;
            if (array.GetCount(out count) < 0) return items;
            for (uint i = 0; i < count; i++)
            {
                object item;
                Guid unknown = IidUnknown;
                if (array.GetAt(i, ref unknown, out item) >= 0 && item != null) items.Add(item);
            }
            return items;
        }

        public int Pin(object item, int index)
        {
            return (_new != null) ? _new.PinItem(item, index) : _old.PinItem(item, index);
        }
    }

    internal sealed class ComBackend : IPinBackend
    {
        private readonly string _appId;
        private readonly Dictionary<string, object> _objects = new Dictionary<string, object>(StringComparer.Ordinal);

        public ComBackend(string appId) { _appId = appId; }

        public List<string> ReadKeys()
        {
            DestList list = DestList.Open(_appId);
            if (list == null) return null;
            List<string> keys = new List<string>();
            try
            {
                List<object> items = list.GetItems(0);
                for (int i = 0; i < items.Count; i++)
                {
                    PinEntry entry = Core.DescribeItem(items[i]);
                    keys.Add(entry.Key);
                    _objects[entry.Key] = items[i];     // never removed: an unpinned item is needed again to pin it
                }
            }
            catch (Exception ex)
            {
                DestList.LastError = ex.GetType().Name + ": " + ex.Message;
                return null;
            }
            return keys;
        }

        public int Pin(string key, int index)
        {
            object item;
            if (!_objects.TryGetValue(key, out item)) return unchecked((int)0x80004005);
            DestList list = DestList.Open(_appId);
            if (list == null) return unchecked((int)0x80004005);
            try { return list.Pin(item, index); }
            catch (Exception ex)
            {
                DestList.LastError = ex.GetType().Name + ": " + ex.Message;
                return unchecked((int)0x80004005);
            }
        }
    }

    // ------------------------------------------------------------------ everything the window calls

    public sealed class AddResult
    {
        public AppEntry App;
        public string Message = "";
    }

    public static class Core
    {
        public const string Version = "1.1";
        public static string LogPath = "";
        public static int UnknownPinnedLists = 0;   // lists with pins whose app could not be worked out

        public static string DataFolder()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StarlitJumpListOrder");
        }

        // The log goes next to the tool when that folder can be written to, otherwise under LocalAppData.
        public static void InitLog(string toolFolder)
        {
            try
            {
                string beside = Path.Combine(toolFolder ?? "", "JumpListOrder.log");
                File.AppendAllText(beside, "");
                LogPath = beside;
                return;
            }
            catch { }
            try
            {
                Directory.CreateDirectory(DataFolder());
                LogPath = Path.Combine(DataFolder(), "JumpListOrder.log");
            }
            catch { LogPath = ""; }
        }

        private static readonly List<AppEntry> Candidates = new List<AppEntry>();
        private static readonly Dictionary<string, bool> CandidateHashes = new Dictionary<string, bool>(StringComparer.Ordinal);

        // PowerShell can hand over a value inside its own wrapper object; the window needs the value itself.
        public static object Unwrap(object value)
        {
            if (value == null) return null;
            try
            {
                Type type = value.GetType();
                if (type.FullName == "System.Management.Automation.PSObject")
                {
                    System.Reflection.PropertyInfo inner = type.GetProperty("BaseObject");
                    if (inner != null) return inner.GetValue(value, null);
                }
            }
            catch { }
            return value;
        }

        public static List<AppEntry> Filter(List<AppEntry> apps, string query)
        {
            List<AppEntry> shown = new List<AppEntry>();
            if (apps == null) return shown;
            string wanted = (query ?? "").Trim();
            for (int i = 0; i < apps.Count; i++)
            {
                if (wanted.Length == 0 || (apps[i].Name ?? "").IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0) shown.Add(apps[i]);
            }
            return shown;
        }

        public static int IndexOfHash(List<AppEntry> apps, string hash)
        {
            if (apps == null || string.IsNullOrEmpty(hash)) return -1;
            for (int i = 0; i < apps.Count; i++) if (apps[i].Hash == hash) return i;
            return -1;
        }

        // ---- log (app names, counts and error codes only; never the names of pinned items)

        public static void Log(string text)
        {
            try
            {
                if (string.IsNullOrEmpty(LogPath)) return;
                try
                {
                    FileInfo info = new FileInfo(LogPath);
                    if (info.Exists && info.Length > 512 * 1024) File.Delete(LogPath);
                }
                catch { }
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text + "\r\n");
            }
            catch { }
        }

        public static string Describe()
        {
            string build = "";
            try
            {
                const string key = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";
                object number = Microsoft.Win32.Registry.GetValue(key, "CurrentBuild", "");
                object revision = Microsoft.Win32.Registry.GetValue(key, "UBR", "");
                object display = Microsoft.Win32.Registry.GetValue(key, "DisplayVersion", "");
                build = " build " + number + "." + revision + " (" + display + ")";
            }
            catch { }
            return "Windows " + Environment.OSVersion.Version + build + ", " + (IntPtr.Size * 8) + "-bit process";
        }

        // Tries the jump list object once, on File Explorer's list, and says what happened.
        public static string Probe()
        {
            DestList list = DestList.Open("Microsoft.Windows.Explorer");
            if (list == null) return "jump list object: FAILED (" + DestList.LastError + ")";
            int pinned;
            try { pinned = list.GetItems(0).Count; }
            catch (Exception ex) { return "jump list object: opened (" + DestList.Variant + "), but reading failed: " + ex.Message; }
            return "jump list object: ok (" + DestList.Variant + "), File Explorer has " + pinned + " pinned";
        }

        // ---- jump list file names

        // The file name is a CRC-64 of the upper-cased application ID as UTF-16.
        public static string AppIdHash(string appId)
        {
            const ulong poly = 0x92C64265D32139A4UL;
            ulong crc = 0xFFFFFFFFFFFFFFFFUL;
            byte[] data = Encoding.Unicode.GetBytes(appId.ToUpperInvariant());
            for (int i = 0; i < data.Length; i++)
            {
                crc ^= data[i];
                for (int bit = 0; bit < 8; bit++) crc = ((crc & 1) != 0) ? (crc >> 1) ^ poly : crc >> 1;
            }
            return crc.ToString("x");
        }

        public static string AutoDestFolder()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Recent), "AutomaticDestinations");
        }

        public static string BackupFolder()
        {
            return Path.Combine(DataFolder(), "Backups");
        }

        // An app without an ID of its own gets one from its path, with well-known folders written as GUIDs.
        public static List<string> PathToAppIds(string exePath, string[][] knownFolders)
        {
            List<string> ids = new List<string>();
            if (string.IsNullOrEmpty(exePath)) return ids;
            string bestPrefix = null;
            string bestGuid = null;
            for (int i = 0; i < knownFolders.Length; i++)
            {
                string folder = knownFolders[i][0];
                if (string.IsNullOrEmpty(folder)) continue;
                string prefix = folder.TrimEnd('\\') + "\\";
                if (!exePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                if (bestPrefix == null || prefix.Length > bestPrefix.Length)
                {
                    bestPrefix = prefix;
                    bestGuid = knownFolders[i][1];
                }
            }
            if (bestPrefix != null) ids.Add(bestGuid + "\\" + exePath.Substring(bestPrefix.Length));
            ids.Add(exePath);
            return ids;
        }

        public static string[][] KnownFolders()
        {
            return new string[][]
            {
                new string[] { Environment.GetFolderPath(Environment.SpecialFolder.System), "{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}" },
                new string[] { Environment.GetFolderPath(Environment.SpecialFolder.SystemX86), "{D65231B0-B2F1-4857-A4CE-A8E7C6EA7D27}" },
                new string[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), "{6365D5A7-0F0D-45E5-87F6-0DA56B6A4F7D}" },
                new string[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86), "{DE974D24-D9C6-4D3E-BF91-F4455120B917}" },
                new string[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "{6D809377-6AF0-444B-8957-A3773F02200E}" },
                new string[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}" },
                new string[] { Environment.GetFolderPath(Environment.SpecialFolder.Windows), "{F38BF404-1D43-42F2-9305-67DE0B28FC23}" }
            };
        }

        // ---- finding apps

        public static void ClearCandidates()
        {
            Candidates.Clear();
            CandidateHashes.Clear();
        }

        // Keeps an app only if a jump list file exists for it. The first name given for an ID wins.
        public static void AddCandidate(string name, string appId, string iconSource)
        {
            try
            {
                if (string.IsNullOrEmpty(appId)) return;
                string hash = AppIdHash(appId);
                if (CandidateHashes.ContainsKey(hash)) return;
                CandidateHashes[hash] = true;
                string file = Path.Combine(AutoDestFolder(), hash + ".automaticDestinations-ms");
                if (!File.Exists(file)) return;
                AppEntry app = new AppEntry();
                app.Name = string.IsNullOrEmpty(name) ? appId : name;
                app.AppId = appId;
                app.Hash = hash;
                app.FilePath = file;
                app.IconSource = iconSource;
                Candidates.Add(app);
            }
            catch { }
        }

        // A well-known folder GUID at the start of an ID, turned back into the real path.
        public static string IdToPath(string appId, string[][] knownFolders)
        {
            if (string.IsNullOrEmpty(appId)) return null;
            if (appId.Length > 3 && appId[1] == ':' && appId[2] == '\\') return appId;
            if (appId[0] != '{') return null;
            int close = appId.IndexOf("}\\", StringComparison.Ordinal);
            if (close < 0) return null;
            string guid = appId.Substring(0, close + 1);
            for (int i = 0; i < knownFolders.Length; i++)
            {
                if (string.Equals(knownFolders[i][1], guid, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(knownFolders[i][0]))
                    return knownFolders[i][0].TrimEnd('\\') + appId.Substring(close + 1);
            }
            return null;
        }

        private static string StringProperty(object store, string fmtid, uint pid)
        {
            IPropertyStore properties = store as IPropertyStore;
            if (properties == null) return null;
            PROPERTYKEY key = new PROPERTYKEY();
            key.fmtid = new Guid(fmtid);
            key.pid = pid;
            PROPVARIANT value;
            if (properties.GetValue(ref key, out value) < 0) return null;
            try
            {
                if (value.vt == 0) return null;
                IntPtr text;
                if (Native.PropVariantToStringAlloc(ref value, out text) < 0 || text == IntPtr.Zero) return null;
                try { return Marshal.PtrToStringUni(text); }
                finally { Marshal.FreeCoTaskMem(text); }
            }
            finally { Native.PropVariantClear(ref value); }
        }

        // Reads a shortcut: [0] the program it starts, [1] the application ID it carries (either may be "").
        private static string[] ReadShortcut(string shortcutPath)
        {
            string[] result = new string[] { "", "" };
            try
            {
                Type type = Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"), false);
                if (type == null) return result;
                object link = Activator.CreateInstance(type);
                IPersistFile file = link as IPersistFile;
                if (file == null || file.Load(shortcutPath, 0) < 0) return result;
                IShellLinkW shellLink = link as IShellLinkW;
                if (shellLink != null)
                {
                    StringBuilder path = new StringBuilder(1024);
                    shellLink.GetPath(path, path.Capacity, IntPtr.Zero, 0);
                    result[0] = path.ToString();
                }
                result[1] = StringProperty(link, "9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3", 5) ?? "";     // System.AppUserModel.ID
            }
            catch { }
            return result;
        }

        // A shortcut can carry the application ID of the program it starts (Steam's does, for one),
        // which is the only place that ID is written down when it differs from the program's path.
        public static void AddShortcutCandidate(string name, string shortcutPath)
        {
            try
            {
                string[] link = ReadShortcut(shortcutPath);
                bool isExe = link[0].EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
                if (link[1].Length > 0) AddCandidate(name, link[1], isExe ? link[0] : shortcutPath);
                if (isExe) AddExeCandidate(name, link[0]);
            }
            catch { }
        }

        // ---- apps the user pointed out by hand

        private static string SavedAppsFile() { return Path.Combine(DataFolder(), "apps.txt"); }

        public static void AddSavedCandidates()
        {
            try
            {
                if (!File.Exists(SavedAppsFile())) return;
                string[] lines = File.ReadAllLines(SavedAppsFile());
                for (int i = 0; i < lines.Length; i++)
                {
                    string[] parts = lines[i].Split('|');
                    if (parts.Length >= 3) AddCandidate(parts[0], parts[1], parts[2]);
                }
            }
            catch { }
        }

        private static void SaveApp(AppEntry app)
        {
            try
            {
                Directory.CreateDirectory(DataFolder());
                string line = (app.Name ?? "").Replace("|", " ") + "|" + app.AppId + "|" + (app.IconSource ?? "");
                if (File.Exists(SavedAppsFile()))
                {
                    string[] lines = File.ReadAllLines(SavedAppsFile());
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string[] parts = lines[i].Split('|');
                        if (parts.Length >= 2 && string.Equals(parts[1], app.AppId, StringComparison.OrdinalIgnoreCase)) return;
                    }
                }
                File.AppendAllText(SavedAppsFile(), line + "\r\n");
            }
            catch { }
        }

        // The user picked a program or a shortcut: find its jump list.
        public static AddResult AddFromFile(string path)
        {
            AddResult result = new AddResult();
            try
            {
                List<string> ids = new List<string>();
                string name = Path.GetFileNameWithoutExtension(path);
                string icon = path;
                if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                {
                    string[] link = ReadShortcut(path);
                    if (link[1].Length > 0) ids.Add(link[1]);
                    if (link[0].EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        ids.AddRange(PathToAppIds(link[0], KnownFolders()));
                        icon = link[0];
                    }
                }
                else
                {
                    ids.AddRange(PathToAppIds(path, KnownFolders()));
                    try
                    {
                        string described = System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileDescription;
                        if (!string.IsNullOrEmpty(described) && described.Trim().Length > 0) name = described.Trim();
                    }
                    catch { }
                }
                bool anyList = false;
                for (int i = 0; i < ids.Count; i++)
                {
                    string hash = AppIdHash(ids[i]);
                    string file = Path.Combine(AutoDestFolder(), hash + ".automaticDestinations-ms");
                    if (!File.Exists(file)) continue;
                    anyList = true;
                    DestList list = DestList.Open(ids[i]);
                    if (list == null) continue;
                    int pinned = list.GetItems(0).Count;
                    if (pinned == 0) continue;
                    AppEntry app = new AppEntry();
                    app.Name = name;
                    app.AppId = ids[i];
                    app.Hash = hash;
                    app.FilePath = file;
                    app.IconSource = icon;
                    app.PinCount = pinned;
                    SaveApp(app);
                    result.App = app;
                    result.Message = "Added " + name + ".";
                    Log("add app: " + name + ", " + pinned + " pinned");
                    return result;
                }
                result.Message = anyList
                    ? name + " has a jump list, but nothing is pinned in it."
                    : "No jump list was found for " + name + ". Some programs use an ID of their own that this tool can't see; try the program's taskbar or Start menu shortcut.";
                Log("add app: " + name + ": " + (anyList ? "nothing pinned" : "no jump list"));
            }
            catch (Exception ex)
            {
                result.Message = "That file could not be read: " + ex.Message;
            }
            return result;
        }

        public static void SortApps(List<AppEntry> apps)
        {
            if (apps == null) return;
            apps.Sort(delegate(AppEntry a, AppEntry b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
        }

        // ---- telling apart apps that share a name

        public static string HintFor(string appId, string[][] knownFolders)
        {
            if (string.IsNullOrEmpty(appId)) return "";
            if (appId.IndexOf('!') >= 0) return "Store app";
            string path = IdToPath(appId, knownFolders);
            if (path == null && appId.IndexOf('\\') >= 0) path = appId;
            if (path == null) return appId;
            int lastSlash = path.LastIndexOf('\\');
            if (lastSlash <= 0) return appId;
            string folder = path.Substring(0, lastSlash);
            int before = folder.LastIndexOf('\\');
            return (before >= 0) ? folder.Substring(before + 1) : folder;
        }

        public static void DisambiguateNames(List<AppEntry> apps, string[][] knownFolders)
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
            for (int i = 0; i < apps.Count; i++)
            {
                int seen;
                counts.TryGetValue(apps[i].Name ?? "", out seen);
                counts[apps[i].Name ?? ""] = seen + 1;
            }
            for (int i = 0; i < apps.Count; i++)
            {
                string name = apps[i].Name ?? "";
                if (counts[name] < 2) continue;
                string hint = HintFor(apps[i].AppId, knownFolders);
                if (hint.Length > 0 && !string.Equals(hint, name, StringComparison.CurrentCultureIgnoreCase)) apps[i].Name = name + " (" + hint + ")";
            }
        }

        // How many items a jump list file says are pinned, or -1 when it can't be read.
        public static int PinnedCountInFile(string path)
        {
            byte[] header = CompoundFile.ReadStreamStart(path, "DestList", 12);
            if (header == null || header.Length < 12) return -1;
            int count = BitConverter.ToInt32(header, 8);
            return (count < 0 || count > 100000) ? -1 : count;
        }

        // Windows keeps the IDs of apps you have used in a few places in the registry. This picks up
        // programs that set their own ID while running and have no shortcut that says so.
        public static int AddRegistryCandidates()
        {
            int before = Candidates.Count;
            string[] builtIn = new string[] { "Valve.Steam.Client" };
            for (int i = 0; i < builtIn.Length; i++) AddIdCandidate(builtIn[i]);
            string[] valueLists = new string[]
            {
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\FeatureUsage\ShowJumpView",
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\FeatureUsage\AppSwitched",
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\FeatureUsage\AppLaunch",
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\FeatureUsage\AppBadgeUpdated",
                @"Software\Microsoft\Windows\CurrentVersion\Search\JumplistData"
            };
            for (int i = 0; i < valueLists.Length; i++)
            {
                try
                {
                    using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(valueLists[i]))
                    {
                        if (key == null) continue;
                        string[] names = key.GetValueNames();
                        for (int n = 0; n < names.Length; n++) AddIdCandidate(names[n]);
                    }
                }
                catch { }
            }
            string[] keyLists = new string[]
            {
                @"Software\Classes\AppUserModelId",
                @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
            };
            for (int i = 0; i < keyLists.Length; i++)
            {
                for (int hive = 0; hive < 2; hive++)
                {
                    try
                    {
                        Microsoft.Win32.RegistryKey root = (hive == 0) ? Microsoft.Win32.Registry.CurrentUser : Microsoft.Win32.Registry.LocalMachine;
                        using (Microsoft.Win32.RegistryKey key = root.OpenSubKey(keyLists[i]))
                        {
                            if (key == null) continue;
                            string[] names = key.GetSubKeyNames();
                            for (int n = 0; n < names.Length; n++) AddIdCandidate(names[n]);
                        }
                    }
                    catch { }
                }
            }
            return Candidates.Count - before;
        }

        // Adds an app known only by its ID, working out a name and an icon for it.
        private static void AddIdCandidate(string appId)
        {
            try
            {
                if (string.IsNullOrEmpty(appId)) return;
                string hash = AppIdHash(appId);
                if (CandidateHashes.ContainsKey(hash)) return;
                if (!File.Exists(Path.Combine(AutoDestFolder(), hash + ".automaticDestinations-ms")))
                {
                    CandidateHashes[hash] = true;
                    return;
                }
                string name = null;
                string icon = null;
                string exe = IdToPath(appId, KnownFolders());
                if (exe != null && File.Exists(exe))
                {
                    icon = exe;
                    try { name = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe).FileDescription; } catch { }
                    if (string.IsNullOrEmpty(name) || name.Trim().Length == 0) name = Path.GetFileNameWithoutExtension(exe);
                }
                else if (exe != null)
                {
                    name = Path.GetFileNameWithoutExtension(exe);
                }
                else
                {
                    try
                    {
                        Guid riid = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
                        object item;
                        string parsing = "shell:AppsFolder\\" + appId;
                        if (Native.SHCreateItemFromParsingName(parsing, IntPtr.Zero, ref riid, out item) >= 0 && item != null)
                        {
                            name = ItemName(item as IShellItem, 0);
                            icon = parsing;
                        }
                    }
                    catch { }
                    if (string.IsNullOrEmpty(name)) name = appId;
                }
                AddCandidate(name.Trim(), appId, icon);
            }
            catch { }
        }

        public static void AddExeCandidate(string name, string exePath)
        {
            try
            {
                if (string.IsNullOrEmpty(exePath)) return;
                List<string> ids = PathToAppIds(exePath, KnownFolders());
                for (int i = 0; i < ids.Count; i++) AddCandidate(name, ids[i], exePath);
            }
            catch { }
        }

        // Asks Windows how many items each candidate has pinned; returns those with at least one, by name.
        public static List<AppEntry> Scan()
        {
            List<AppEntry> found = new List<AppEntry>();
            int failed = 0;
            for (int i = 0; i < Candidates.Count; i++)
            {
                AppEntry app = Candidates[i];
                DestList list = DestList.Open(app.AppId);
                if (list == null) { failed++; continue; }
                try { app.PinCount = list.GetItems(0).Count; }
                catch { failed++; continue; }
                if (app.PinCount > 0) found.Add(app);
            }
            DisambiguateNames(found, KnownFolders());
            SortApps(found);

            // Cross-check: the pin count written in each file should equal what Windows just reported.
            // Only when every one agrees is the file trusted for lists whose app is unknown.
            int agree = 0;
            for (int i = 0; i < found.Count; i++) if (PinnedCountInFile(found[i].FilePath) == found[i].PinCount) agree++;
            UnknownPinnedLists = 0;
            int files = 0;
            try
            {
                string[] all = Directory.GetFiles(AutoDestFolder(), "*.automaticDestinations-ms");
                files = all.Length;
                if (found.Count > 0 && agree == found.Count)
                {
                    Dictionary<string, bool> known = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < Candidates.Count; i++) known[Candidates[i].Hash] = true;
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (known.ContainsKey(Path.GetFileNameWithoutExtension(all[i]))) continue;
                        if (PinnedCountInFile(all[i]) > 0) UnknownPinnedLists++;
                    }
                }
            }
            catch { }
            Log("scan: " + files + " jump list file(s), " + Candidates.Count + " matched to an app, " + found.Count + " with pinned items, " + failed + " could not be opened"
                + (failed > 0 ? " (" + DestList.LastError + ")" : ""));
            Log("file check: " + agree + " of " + found.Count + " pin counts agree; " + UnknownPinnedLists + " list(s) with pins belong to apps not identified");
            return found;
        }

        // ---- reading one app's pinned items

        private static string ItemName(IShellItem item, uint sigdn)
        {
            IntPtr text;
            if (item.GetDisplayName(sigdn, out text) < 0 || text == IntPtr.Zero) return null;
            try { return Marshal.PtrToStringUni(text); }
            finally { Marshal.FreeCoTaskMem(text); }
        }

        private static string LinkTitle(object link)
        {
            IPropertyStore store = link as IPropertyStore;
            if (store == null) return null;
            PROPERTYKEY title = new PROPERTYKEY();
            title.fmtid = new Guid("F29F85E0-4FF9-1068-AB91-08002B27B3D9");
            title.pid = 2;
            PROPVARIANT value;
            if (store.GetValue(ref title, out value) < 0) return null;
            try
            {
                if (value.vt == 0) return null;
                IntPtr text;
                if (Native.PropVariantToStringAlloc(ref value, out text) < 0 || text == IntPtr.Zero) return null;
                try { return Marshal.PtrToStringUni(text); }
                finally { Marshal.FreeCoTaskMem(text); }
            }
            finally { Native.PropVariantClear(ref value); }
        }

        // Fills the text and the identity key of one pinned item. Never throws.
        internal static PinEntry DescribeItem(object item)
        {
            PinEntry entry = new PinEntry();
            entry.Title = "(unknown item)";
            entry.Detail = "";
            entry.Key = "?|" + Guid.NewGuid().ToString();
            try
            {
                IShellItem shellItem = item as IShellItem;
                if (shellItem != null)
                {
                    string display = ItemName(shellItem, 0x00000000);           // SIGDN_NORMALDISPLAY
                    string parsing = ItemName(shellItem, 0x80028000);           // SIGDN_DESKTOPABSOLUTEPARSING
                    string filePath = ItemName(shellItem, 0x80058000);          // SIGDN_FILESYSPATH
                    entry.Title = display ?? filePath ?? parsing ?? "(unnamed)";
                    entry.Detail = filePath ?? parsing ?? "";
                    entry.Key = "I|" + (parsing ?? filePath ?? entry.Title).ToUpperInvariant();
                    return entry;
                }
                IShellLinkW link = item as IShellLinkW;
                if (link != null)
                {
                    StringBuilder path = new StringBuilder(1024);
                    StringBuilder args = new StringBuilder(2048);
                    StringBuilder description = new StringBuilder(1024);
                    link.GetPath(path, path.Capacity, IntPtr.Zero, 0);
                    link.GetArguments(args, args.Capacity);
                    link.GetDescription(description, description.Capacity);
                    string title = LinkTitle(item);
                    if (string.IsNullOrEmpty(title)) title = description.ToString();
                    if (string.IsNullOrEmpty(title)) title = Path.GetFileName(path.ToString());
                    if (string.IsNullOrEmpty(title)) title = "(unnamed)";
                    entry.Title = title;
                    entry.Detail = (path + " " + args).Trim();
                    entry.Key = "L|" + path.ToString().ToUpperInvariant() + "|" + args + "|" + title;
                    return entry;
                }
            }
            catch { }
            return entry;
        }

        public static PinList LoadPins(string appId)
        {
            PinList pins = new PinList();
            DestList list = DestList.Open(appId);
            if (list == null)
            {
                Log("load: could not open the list (" + DestList.LastError + ")");
                return pins;
            }
            List<object> items;
            try { items = list.GetItems(0); }
            catch (Exception ex)
            {
                Log("load: reading failed (" + ex.Message + ")");
                return pins;
            }
            for (int i = 0; i < items.Count; i++)
            {
                PinEntry entry = DescribeItem(items[i]);
                entry.RawIcon = IconOf(items[i], entry);
                pins.Add(entry);
            }
            pins.Renumber();
            return pins;
        }

        // ---- icons

        // Copies a bitmap's pixels out as 32-bit, top row first. straightAlpha: the colours have not been
        // multiplied by the alpha yet (icons), as opposed to the shell's ready-made images.
        private static IconData FromBitmap(IntPtr bitmap, bool straightAlpha)
        {
            BITMAP info;
            if (Native.GetObject(bitmap, Marshal.SizeOf(typeof(BITMAP)), out info) == 0) return null;
            int width = info.bmWidth;
            int height = Math.Abs(info.bmHeight);
            if (width <= 0 || height <= 0 || width > 512 || height > 512) return null;
            BITMAPINFO header = new BITMAPINFO();
            header.biSize = 40;
            header.biWidth = width;
            header.biHeight = -height;      // top row first
            header.biPlanes = 1;
            header.biBitCount = 32;
            header.biCompression = 0;
            byte[] pixels = new byte[width * height * 4];
            IntPtr dc = Native.GetDC(IntPtr.Zero);
            try
            {
                if (Native.GetDIBits(dc, bitmap, 0, (uint)height, pixels, ref header, 0) == 0) return null;
            }
            finally { Native.ReleaseDC(IntPtr.Zero, dc); }
            bool anyAlpha = false;
            for (int i = 3; i < pixels.Length; i += 4) if (pixels[i] != 0) { anyAlpha = true; break; }
            if (!anyAlpha)
            {
                for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
            }
            else if (straightAlpha)
            {
                for (int i = 0; i < pixels.Length; i += 4)
                {
                    int alpha = pixels[i + 3];
                    if (alpha == 255) continue;
                    pixels[i] = (byte)(pixels[i] * alpha / 255);
                    pixels[i + 1] = (byte)(pixels[i + 1] * alpha / 255);
                    pixels[i + 2] = (byte)(pixels[i + 2] * alpha / 255);
                }
            }
            IconData icon = new IconData();
            icon.Width = width;
            icon.Height = height;
            icon.Pixels = pixels;
            return icon;
        }

        private static IconData FromFactory(IShellItemImageFactory factory, int size)
        {
            if (factory == null) return null;
            SIZE wanted = new SIZE();
            wanted.cx = size;
            wanted.cy = size;
            IntPtr bitmap;
            if (factory.GetImage(wanted, 0x4, out bitmap) < 0 || bitmap == IntPtr.Zero) return null;   // 0x4 = icon only
            try { return FromBitmap(bitmap, false); }
            finally { Native.DeleteObject(bitmap); }
        }

        // The icon stored in a program, library or icon file, whatever the file is called.
        // (Browsers keep the icons of pinned sites in files with no useful extension.)
        private static IconData FromIconFile(string path, int index, int size)
        {
            try
            {
                IntPtr[] icons = new IntPtr[1];
                uint[] ids = new uint[1];
                uint got = Native.PrivateExtractIcons(path, index, size, size, icons, ids, 1, 0);
                if (got == 0 || got == 0xFFFFFFFF || icons[0] == IntPtr.Zero) return null;
                try
                {
                    ICONINFO info;
                    if (!Native.GetIconInfo(icons[0], out info)) return null;
                    try
                    {
                        if (info.hbmColor == IntPtr.Zero) return null;
                        return FromBitmap(info.hbmColor, true);
                    }
                    finally
                    {
                        if (info.hbmColor != IntPtr.Zero) Native.DeleteObject(info.hbmColor);
                        if (info.hbmMask != IntPtr.Zero) Native.DeleteObject(info.hbmMask);
                    }
                }
                finally { Native.DestroyIcon(icons[0]); }
            }
            catch { return null; }
        }

        // source: a file or folder path, or shell:AppsFolder\<application ID>
        public static IconData GetIcon(string source)
        {
            try
            {
                if (string.IsNullOrEmpty(source)) return null;
                Guid riid = new Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B");
                object item;
                if (Native.SHCreateItemFromParsingName(source, IntPtr.Zero, ref riid, out item) < 0 || item == null) return null;
                return FromFactory(item as IShellItemImageFactory, 32);
            }
            catch { return null; }
        }

        private static IconData IconOf(object item, PinEntry entry)
        {
            try
            {
                IShellItemImageFactory factory = item as IShellItemImageFactory;
                if (factory != null)
                {
                    IconData direct = FromFactory(factory, 32);
                    if (direct != null) return direct;
                }
                IShellLinkW link = item as IShellLinkW;
                if (link != null)
                {
                    StringBuilder iconPath = new StringBuilder(1024);
                    int iconIndex;
                    link.GetIconLocation(iconPath, iconPath.Capacity, out iconIndex);
                    string expanded = Environment.ExpandEnvironmentVariables(iconPath.ToString());
                    if (expanded.Length > 0 && File.Exists(expanded))
                    {
                        IconData fromIcon = FromIconFile(expanded, iconIndex, 32) ?? GetIcon(expanded);
                        if (fromIcon != null) return fromIcon;
                    }
                    StringBuilder path = new StringBuilder(1024);
                    link.GetPath(path, path.Capacity, IntPtr.Zero, 0);
                    if (path.Length > 0) return GetIcon(path.ToString());
                }
            }
            catch { }
            return null;
        }

        // ---- backups

        private static string NewestBackup(AppEntry app)
        {
            try
            {
                string folder = Path.Combine(BackupFolder(), app.Hash);
                if (!Directory.Exists(folder)) return null;
                string[] files = Directory.GetFiles(folder, "*.automaticDestinations-ms");
                if (files.Length == 0) return null;
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);    // names start with the date and time
                return files[files.Length - 1];
            }
            catch { return null; }
        }

        public static bool HasBackup(AppEntry app)
        {
            return app != null && NewestBackup(app) != null;
        }

        private static string MakeBackup(AppEntry app)
        {
            try
            {
                if (string.IsNullOrEmpty(app.FilePath) || !File.Exists(app.FilePath)) return null;
                string folder = Path.Combine(BackupFolder(), app.Hash);
                Directory.CreateDirectory(folder);
                string target = Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".automaticDestinations-ms");
                File.Copy(app.FilePath, target, true);
                try { File.WriteAllText(Path.Combine(folder, "app.txt"), app.Name + "\r\n" + app.AppId + "\r\n"); } catch { }
                string[] files = Directory.GetFiles(folder, "*.automaticDestinations-ms");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Length - 10; i++)
                {
                    try { File.Delete(files[i]); } catch { }
                }
                return target;
            }
            catch (Exception ex)
            {
                Log("backup failed: " + ex.Message);
                return null;
            }
        }

        // Copies the newest backup back over the app's jump list file.
        public static ApplyResult RestoreBackup(AppEntry app)
        {
            ApplyResult result = new ApplyResult();
            string backup = (app == null) ? null : NewestBackup(app);
            if (backup == null)
            {
                result.Message = "There is no backup for this app yet.";
                return result;
            }
            try
            {
                File.Copy(backup, app.FilePath, true);
                result.Ok = true;
                result.Restored = true;
                result.Message = "The pins from before the last change were put back.";
                Log("restore: " + app.Name + " ok");
            }
            catch (Exception ex)
            {
                result.Message = "The backup could not be copied back: " + ex.Message;
                Log("restore: " + app.Name + " failed: " + ex.Message);
            }
            return result;
        }

        // ---- applying an order

        public static ApplyResult Apply(AppEntry app, string[] desired)
        {
            StringBuilder trace = new StringBuilder();
            ApplyResult result;
            try
            {
                ComBackend backend = new ComBackend(app.AppId);
                List<string> before = backend.ReadKeys();
                if (before == null)
                {
                    result = new ApplyResult();
                    result.Message = "The pinned items could not be read (" + DestList.LastError + ").";
                    Log("apply: " + app.Name + ": " + result.Message);
                    return result;
                }
                string backup = null;
                if (!Reorder.SameOrder(before, desired)) backup = MakeBackup(app);
                result = Reorder.ApplyChanges(backend, desired, backup != null, trace);
                if (!result.Ok && result.Changed && backup != null && !Reorder.SameOrder(result.Final, before))
                {
                    try
                    {
                        File.Copy(backup, app.FilePath, true);
                        result.Restored = true;
                        result.Message += " The earlier pins were put back from the backup.";
                    }
                    catch (Exception ex)
                    {
                        result.Message += " The backup could not be copied back (" + ex.Message + "); it is in " + Path.GetDirectoryName(backup) + ".";
                    }
                }
                else if (!result.Ok && result.Changed && Reorder.SameSet(result.Final, before))
                {
                    result.Message += " No pins were lost.";
                }
            }
            catch (Exception ex)
            {
                result = new ApplyResult();
                result.Message = "Something went wrong: " + ex.Message;
                trace.AppendLine(ex.ToString());
            }
            Log("apply: " + app.Name + ", " + desired.Length + " item(s) wanted: " + (result.Ok ? "ok" : "FAILED") + " method=" + result.Method
                + (result.Restored ? " restored" : "") + (DestList.LastError.Length > 0 ? " lastError=" + DestList.LastError : ""));
            string details = trace.ToString().Trim();
            if (details.Length > 0) Log("  " + details.Replace("\r\n", "\r\n  "));
            return result;
        }

        // ---- window title bar and taskbar button

        // Gives the tool its own taskbar button instead of sharing PowerShell's.
        public static void SetAppId(string id)
        {
            try { Native.SetCurrentProcessExplicitAppUserModelID(id); }
            catch { }
        }

        // Colours are "#RRGGBB". Windows 10 only takes the light/dark part; Windows 11 takes the colours too.
        public static void SetTitleBar(IntPtr hwnd, bool dark, string caption, string text)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int on = dark ? 1 : 0;
                Native.DwmSetWindowAttribute(hwnd, 20, ref on, 4);
                int captionColor = ColorRef(caption);
                Native.DwmSetWindowAttribute(hwnd, 35, ref captionColor, 4);
                int textColor = ColorRef(text);
                Native.DwmSetWindowAttribute(hwnd, 36, ref textColor, 4);
            }
            catch { }
        }

        // Puts Windows' own blurred glass behind the window, or takes it away. False when there is none to be had:
        // it needs Windows 11 22H2 or later.
        public static bool SetGlass(IntPtr hwnd, bool wanted)
        {
            if (hwnd == IntPtr.Zero) return false;
            try
            {
                int kind = wanted ? 3 : 1;      // 3: the blurred kind, 1: none
                bool on = Native.DwmSetWindowAttribute(hwnd, 38, ref kind, 4) == 0 && wanted;
                int edge = on ? -1 : 0;         // -1: under the whole window
                Native.MARGINS margins = new Native.MARGINS();
                margins.Left = margins.Right = margins.Top = margins.Bottom = edge;
                if (Native.DwmExtendFrameIntoClientArea(hwnd, ref margins) != 0) on = false;
                return on;
            }
            catch (Exception ex)
            {
                Log("ERROR in glass: " + ex.Message);
                return false;
            }
        }

        // Windows draws new glass gray until the window is next clicked. This tells it the window is in use.
        public static void WakeGlass(IntPtr hwnd)
        {
            const int WM_NCACTIVATE = 0x0086;
            if (hwnd == IntPtr.Zero) return;
            Native.SendMessage(hwnd, WM_NCACTIVATE, IntPtr.Zero, IntPtr.Zero);
            Native.SendMessage(hwnd, WM_NCACTIVATE, new IntPtr(1), IntPtr.Zero);
        }

        // "#RRGGBB" as Windows wants it, 0x00BBGGRR
        public static int ColorRef(string color)
        {
            int rgb = Convert.ToInt32(color.Substring(1), 16);
            return ((rgb & 0xFF) << 16) | (rgb & 0xFF00) | ((rgb >> 16) & 0xFF);
        }
    }
}
