using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Nanquim;

[StructLayout(LayoutKind.Sequential)]
struct RECT
{
    public int L, T, R, B;
    public RECT(int l, int t, int r, int b) { L = l; T = t; R = r; B = b; }
    public readonly int W => R - L;
    public readonly int H => B - T;
}

static unsafe class W
{
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    public delegate void EventoProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
    public delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);

    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct WINDOWPLACEMENT { public int Len, Flags, Show; public POINT Min, Max; public RECT Normal; }
    [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int Len; public RECT Tela, Trabalho; public uint Flags; }
    [StructLayout(LayoutKind.Sequential)] public struct APPBARDATA { public int Len; public IntPtr H; public uint Msg, Borda; public RECT R; public IntPtr L; }
    [StructLayout(LayoutKind.Sequential)] public struct ANIMATIONINFO { public int Len, Min; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct THUMB { public uint Flags; public RECT Dest, Src; public byte Opac; public int Visivel, SoCliente; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] public struct WINDOWPOS { public IntPtr H, Depois; public int X, Y, Cx, Cy; public uint Flags; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WNDCLASS { public uint Style; public IntPtr Proc; public int A, B; public IntPtr Inst, Icon, Cursor, Fundo; public string Menu, Nome; }
    [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint Type; uint alinha; public ushort Vk, Scan; public uint Flags, Time; public IntPtr Extra; long pad; }
    [StructLayout(LayoutKind.Sequential)] public struct MEMORIA { public int Len; public uint Uso; public ulong Total, Livre, a, b, c, d, e; }
    [StructLayout(LayoutKind.Sequential)] public struct ENERGIA { public byte Tomada, Bateria, Pct, Economia; public int Vida, Total; }
    [StructLayout(LayoutKind.Sequential)] struct PROPERTYKEY { public Guid F; public int Pid; }
    [StructLayout(LayoutKind.Sequential)] struct PROPVARIANT { public ushort Vt, a, b, c; public IntPtr P, Q; }

    const string U = "user32.dll", D = "dwmapi.dll", K = "kernel32.dll", S = "shell32.dll", G = "gdi32.dll";
    [DllImport(U)] public static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport(U)] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport(U)] public static extern bool IsWindow(IntPtr h);
    [DllImport(U)] public static extern bool IsIconic(IntPtr h);
    [DllImport(U)] public static extern bool IsZoomed(IntPtr h);
    [DllImport(U)] public static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport(U)] public static extern IntPtr GetForegroundWindow();
    [DllImport(U)] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport(U)] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport(U)] public static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport(U)] public static extern bool IsWindowEnabled(IntPtr h);
    [DllImport(U)] public static extern IntPtr GetLastActivePopup(IntPtr h);
    [DllImport(U)] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport(U)] public static extern bool GetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT p);
    [DllImport(U)] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern bool SetPropW(IntPtr h, string nome, IntPtr v);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern IntPtr GetPropW(IntPtr h, string nome);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern IntPtr RemovePropW(IntPtr h, string nome);
    [DllImport(U)] public static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int hh, uint f);
    [DllImport(U)] public static extern bool GetCursorPos(out POINT p);
    [DllImport(U)] public static extern short GetAsyncKeyState(int vk);
    [DllImport(G)] static extern int GetDeviceCaps(IntPtr dc, int i);
    public static int Frequencia() { var dc = GetDC(IntPtr.Zero); int f = GetDeviceCaps(dc, 116); ReleaseDC(IntPtr.Zero, dc); return f; }
    [DllImport(U)] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport(U)] public static extern IntPtr GetKeyboardLayout(uint th);
    [DllImport(U)] public static extern int GetKeyboardLayoutList(int n, IntPtr[] l);
    [StructLayout(LayoutKind.Sequential)] public struct GUIINFO { public int Tam, Flags; public IntPtr Ativa, Foco, Captura, Menu, Move, Cursor; public RECT Rc; }
    [DllImport(U)] public static extern bool GetGUIThreadInfo(uint th, ref GUIINFO g);
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] public static extern int SHLoadIndirectString(string s, char[] b, int n, IntPtr z);
    [DllImport(U)] public static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport(U)] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
    [DllImport(U)] public static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, EventoProc p, uint pid, uint tid, uint f);
    [DllImport(U)] public static extern bool UnhookWinEvent(IntPtr h);
    [DllImport(U)] public static extern bool RegisterShellHookWindow(IntPtr h);
    [DllImport(U)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport(U)] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport(U)] public static extern uint GetDpiForSystem();
    [DllImport(U)] public static extern uint SendInput(uint n, INPUT[] i, int cb);
    [DllImport(U)] public static extern bool DestroyWindow(IntPtr h);
    [DllImport(U)] public static extern bool LockWorkStation();
    [DllImport(U)] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint cor, byte a, uint f);
    [DllImport(U)] public static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint r);
    [DllImport(U)] public static extern IntPtr DispatchMessage(ref MSG m);
    [DllImport(U)] public static extern int GetSystemMetrics(int i);
    [DllImport(U)] public static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport(U, EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport(U, EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    public struct COPYDATA { public IntPtr Tipo; public int Bytes; public IntPtr Dados; }
    [DllImport(U, EntryPoint = "SendMessageTimeoutW")] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
    [DllImport(U, EntryPoint = "SendNotifyMessageW")] public static extern bool SendNotifyMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport(U)] public static extern uint MsgWaitForMultipleObjects(uint n, IntPtr h, bool todos, uint ms, uint quais);
    [DllImport(U)] public static extern bool AllowSetForegroundWindow(uint pid);
    [DllImport(U)] public static extern bool ChangeWindowMessageFilterEx(IntPtr h, uint m, uint faz, IntPtr s);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr h, char* s, int n);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, char* s, int n);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern ushort RegisterClassW(ref WNDCLASS c);
    [DllImport(U, CharSet = CharSet.Unicode)] public static extern IntPtr CreateWindowExW(uint ex, string c, string t, uint st, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr l);
    [DllImport(U, CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool SystemParametersInfoW(uint a, uint b, string v, uint f);
    [DllImport(U, SetLastError = true)] public static extern bool SystemParametersInfoW(uint a, uint b, ref ANIMATIONINFO v, uint f);
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr H; public uint M; public IntPtr W, L; public uint T; public POINT P; public uint Q; }

    [DllImport(D)] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int cb);
    [DllImport(D)] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int cb);
    /// <summary>Contorno visível da janela, sem a borda invisível.</summary>
    public static RECT Moldura(IntPtr h) { if (DwmGetWindowAttribute(h, 9, out RECT r, 16) != 0) GetWindowRect(h, out r); return r; }
    [DllImport(D)] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int cb);
    [DllImport(D)] public static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr id);
    [DllImport(D)] public static extern int DwmUnregisterThumbnail(IntPtr id);
    [DllImport(D)] public static extern int DwmQueryThumbnailSourceSize(IntPtr id, out SIZE s);
    [DllImport(D)] public static extern int DwmUpdateThumbnailProperties(IntPtr id, ref THUMB p);
    [DllImport(D)] public static extern int DwmFlush();
    [DllImport(D)] public static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref RECT m);

    [DllImport(S)] public static extern IntPtr SHAppBarMessage(uint m, ref APPBARDATA d);
    [DllImport(S)] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, out IPropertyStore s);
    [DllImport(S, CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string n, IntPtr bc, ref Guid iid, out IShellItemImageFactory v);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT v);
    [DllImport("powrprof.dll")] public static extern bool SetSuspendState(bool hib, bool f, bool w);

    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(in Guid g, uint f, IntPtr t, out IntPtr p);
    public static string Pasta(Guid g) { SHGetKnownFolderPath(g, 0, IntPtr.Zero, out var p); try { return Marshal.PtrToStringUni(p); } finally { Marshal.FreeCoTaskMem(p); } }
    public static string ExeDe(uint pid)
    {
        var p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return null;
        try { var s = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageNameW(p, 0, s, ref n) ? s.ToString() : null; } finally { CloseHandle(p); }
    }
    [DllImport(K)] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
    [DllImport(K)] static extern bool CloseHandle(IntPtr h);
    [DllImport(K, CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr h, uint f, StringBuilder s, ref int n);
    [DllImport(K, CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr h, ref int n, StringBuilder s);
    [DllImport(K)] public static extern bool GlobalMemoryStatusEx(ref MEMORIA m);
    [DllImport(K)] public static extern bool GetSystemPowerStatus(out ENERGIA e);
    [DllImport(K)] public static extern bool GetSystemTimes(out long ocioso, out long nucleo, out long usuario);

    [DllImport(G)] static extern bool DeleteObject(IntPtr o);
    [DllImport(G)] static extern int GetObjectW(IntPtr o, int n, out BITMAP b);
    [DllImport(G)] static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint a, uint n, byte[] bits, ref BITMAPINFOHEADER i, uint u);
    [DllImport(U)] static extern IntPtr GetDC(IntPtr h);
    [DllImport(U)] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int Type, W, H, Stride; public ushort Planes, Bpp; public IntPtr Bits; }
    [StructLayout(LayoutKind.Sequential)] struct BITMAPINFOHEADER { public int Size, W, H; public ushort Planes, Bpp; public int Comp, Img, X, Y, Used, Imp; int pad; }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore { void GetCount(out uint c); void GetAt(uint i, out PROPERTYKEY k); [PreserveSig] int GetValue(ref PROPERTYKEY k, out PROPVARIANT v); }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE s, int f, out IntPtr h); }

    public static string Titulo(IntPtr h) { var b = stackalloc char[512]; int n = GetWindowTextW(h, b, 512); return new string(b, 0, n); }
    public static string Classe(IntPtr h) { var b = stackalloc char[256]; int n = GetClassNameW(h, b, 256); return new string(b, 0, n); }

    public static (string exe, string aumid) Processo(IntPtr h)
    {
        GetWindowThreadProcessId(h, out var pid);
        string exe = null, id = null;
        var p = OpenProcess(0x1000, false, pid);
        if (p != IntPtr.Zero)
        {
            var sb = new StringBuilder(1024); int n = sb.Capacity;
            if (QueryFullProcessImageNameW(p, 0, sb, ref n)) exe = sb.ToString();
            var s2 = new StringBuilder(512); n = s2.Capacity;
            if (GetApplicationUserModelId(p, ref n, s2) == 0) id = s2.ToString();
            CloseHandle(p);
        }
        var iid = typeof(IPropertyStore).GUID;
        if (SHGetPropertyStoreForWindow(h, ref iid, out var ps) == 0)
        {
            var k = new PROPERTYKEY { F = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Pid = 5 };
            if (ps.GetValue(ref k, out var v) == 0)
            {
                if (v.Vt == 31) id = Marshal.PtrToStringUni(v.P);
                PropVariantClear(ref v);
            }
            Marshal.ReleaseComObject(ps);
        }
        return (exe, id);
    }

    [ComImport, Guid("000214fa-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IExtractIcon { [PreserveSig] int GetIconLocation(uint f, [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder arq, int n, out int i, out uint como); }
    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem { [PreserveSig] int BindToHandler(IntPtr bc, in Guid bh, in Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [DllImport(S, CharSet = CharSet.Unicode, EntryPoint = "SHCreateItemFromParsingName")] static extern int SHCreateItem(string n, IntPtr bc, in Guid iid, out IShellItem v);

    /// <summary>De que arquivo sai o ícone de um app, e qual deles. Nulo quando o Windows não diz.</summary>
    public static (string arq, int i)? OndeIcone(string nome)
    {
        if (SHCreateItem(nome, IntPtr.Zero, typeof(IShellItem).GUID, out var it) != 0) return null;
        object o = null;
        try
        {
            var s = new StringBuilder(1024);
            if (it.BindToHandler(IntPtr.Zero, new Guid("3981e225-f559-11d3-8e3a-00c04f6837d5"), typeof(IExtractIcon).GUID, out o) != 0 || o is not IExtractIcon x || x.GetIconLocation(0, s, s.Capacity, out int i, out uint como) != 0 || s.Length == 0) return null;
            var arq = Environment.ExpandEnvironmentVariables(s.ToString()); if (arq.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) arq = new Uri(arq).LocalPath;
            return (arq, (como & 0x8) != 0 ? 0 : i); // 0x8: o número é só a etiqueta do Windows para a cópia guardada dele
        }
        finally { if (o != null) Marshal.ReleaseComObject(o); Marshal.ReleaseComObject(it); }
    }

    public static BitmapSource Icone(string nome, int px)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        IShellItemImageFactory f;
        try { SHCreateItemFromParsingName(nome, IntPtr.Zero, ref iid, out f); }
        catch (Exception e) when (e is COMException or System.IO.FileNotFoundException or ArgumentException or System.IO.DirectoryNotFoundException) { return null; }
        if (f.GetImage(new SIZE { W = px, H = px }, 0x4 | 0x1, out var hb) != 0) return null;
        try
        {
            GetObjectW(hb, sizeof(BITMAP) + 0, out var b);
            var bi = new BITMAPINFOHEADER { Size = 40, W = b.W, H = -b.H, Planes = 1, Bpp = 32 };
            var px4 = new byte[b.W * b.H * 4];
            var dc = GetDC(IntPtr.Zero);
            GetDIBits(dc, hb, 0, (uint)b.H, px4, ref bi, 0);
            ReleaseDC(IntPtr.Zero, dc);
            var bs = BitmapSource.Create(b.W, b.H, 96, 96, PixelFormats.Pbgra32, null, px4, b.W * 4);
            bs.Freeze();
            return bs;
        }
        finally { DeleteObject(hb); Marshal.ReleaseComObject(f); }
    }

    /// <summary>Aperta uma combinação, ex.: Teclas(0x5B, 'A') é Win+A.</summary>
    public static void Teclas(params int[] vk)
    {
        var l = vk.Select(v => new INPUT { Type = 1, Vk = (ushort)v })
            .Concat(vk.Reverse().Select(v => new INPUT { Type = 1, Vk = (ushort)v, Flags = 2 })).ToArray();
        SendInput((uint)l.Length, l, sizeof(INPUT));
    }

    public static MONITORINFO Monitor(IntPtr h)
    {
        var m = new MONITORINFO { Len = sizeof(MONITORINFO) };
        GetMonitorInfo(MonitorFromWindow(h, 1), ref m);
        return m;
    }
}

/// <summary>Volume principal do Windows.</summary>
static class Volume
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerador { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumerador { int a(); [PreserveSig] int Padrao(int fluxo, int papel, out IDispositivo d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDispositivo { [PreserveSig] int Ativar(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        int a(); int b(); int c(); int d(); int SetScalar(float v, IntPtr g); int f();
        [PreserveSig] int GetScalar(out float v); int h(); int i(); int j(); int k(); int SetMute(int m, IntPtr g); [PreserveSig] int GetMute(out int m);
    }
    /// <summary>Abre um serviço da saída de som padrão. Quem pede solta.</summary>
    internal static object Servico(Guid iid)
    {
        IDispositivo d = null; IEnumerador e = null;
        try { e = (IEnumerador)new Enumerador(); return e.Padrao(0, 1, out d) != 0 || d.Ativar(ref iid, 23, IntPtr.Zero, out var o) != 0 ? null : o; }
        catch (COMException) { return null; }
        finally { foreach (var x in new object[] { d, e }) if (x != null) Marshal.ReleaseComObject(x); }
    }
    static T0 Com<T0>(Func<IVolume, T0> f, T0 semSom)
    {
        var o = Servico(typeof(IVolume).GUID);
        if (o == null) return semSom;
        try { return f((IVolume)o); } catch (COMException) { return semSom; } finally { Marshal.ReleaseComObject(o); }
    }
    public static (int pct, bool mudo) Ler() => Com(v => { v.GetScalar(out var x); v.GetMute(out var m); return ((int)Math.Round(x * 100), m != 0); }, (-1, true));
    public static void Por(int pct) => Com(v => v.SetScalar(Math.Clamp(pct, 0, 100) / 100f, IntPtr.Zero), 0);
    public static void Mudo(bool sim) => Com(v => v.SetMute(sim ? 1 : 0, IntPtr.Zero), 0);
    public static string Icone(int v, bool mudo) => v < 0 || mudo ? "\uE74F" : v == 0 ? "\uE992" : v < 34 ? "\uE993" : v < 67 ? "\uE994" : "\uE995";
}

/// <summary>O quanto está tocando agora, de 0 a 1. Só o nível: nada é gravado.</summary>
sealed class Pico : IDisposable
{
    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMedidor { [PreserveSig] int Pico(out float v); }
    object o; double prox;
    public float Ler(double agora)
    {
        if (agora > prox) { prox = agora + 4; Dispose(); o = Volume.Servico(typeof(IMedidor).GUID); } // a saída pode ter mudado (fone, monitor)
        return o != null && ((IMedidor)o).Pico(out var v) == 0 ? v : 0;
    }
    public void Dispose() { if (o != null) Marshal.ReleaseComObject(o); o = null; }
}
