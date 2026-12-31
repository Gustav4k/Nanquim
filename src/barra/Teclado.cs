using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32;
namespace Nanquim;

/// <summary>O teclado (idioma) da janela em uso. Quem manda é o Windows: aqui só se lê e se pede a troca.</summary>
static class Teclado
{
    public record Um(IntPtr H, string Idioma, string Qual, string Nome);
    static IntPtr[] lista = []; static Um[] feitos = []; static bool ingles;

    public static Um[] Todos()
    {
        int n = W.GetKeyboardLayoutList(0, null); var l = new IntPtr[n]; n = W.GetKeyboardLayoutList(n, l); l = l[..n];
        if (l.SequenceEqual(lista) && ingles == Lingua.Ingles) return feitos;
        var d = l.Select(Ler).ToArray(); lista = l; ingles = Lingua.Ingles;
        return feitos = [.. d.Select((x, i) => new Um(l[i], x.idioma, Qual(x.idioma, x.regiao, x.texto, d.Count(o => o.idioma == x.idioma) > 1), x.nome))];
    }

    /// <summary>Um teclado por idioma: basta a região (BR, US). Dois do mesmo idioma: o que os separa (ABNT, ABNT2).</summary>
    public static string Qual(string idioma, string regiao, string texto, bool repetido)
    {
        if (!repetido && regiao != "") return regiao;
        var s = texto.Split([' ', '(', ')', '-', ','], StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? regiao;
        return s.Length > 6 ? s[..6] : s;
    }

    /// <summary>O número do teclado no registro. Os que não são o padrão do idioma vêm com 0xF e um "Layout Id" próprio.</summary>
    public static string Registro(uint h, Func<string, string> porId)
    {
        uint alto = h >> 16;
        return (alto & 0xF000) switch { 0xF000 => porId($"{alto & 0xFFF:X4}"), 0xE000 => $"{h:X8}", _ => $"{alto:X8}" };
    }

    static (string idioma, string regiao, string texto, string nome) Ler(IntPtr h)
    {
        uint v = (uint)(long)h; string idioma = "??", regiao = "", lingua = "", texto = "", nome = "";
        try { var c = CultureInfo.GetCultureInfo((int)(v & 0xFFFF)); idioma = c.TwoLetterISOLanguageName.ToUpperInvariant(); lingua = Lingua.Ingles ? c.EnglishName : c.DisplayName; regiao = new RegionInfo(c.Name).TwoLetterISORegionName; } catch (ArgumentException) { }
        using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts");
        string PorId(string id) => k?.GetSubKeyNames().FirstOrDefault(s => { using var x = k.OpenSubKey(s); return string.Equals(x?.GetValue("Layout Id") as string, id, StringComparison.OrdinalIgnoreCase); });
        if (k != null && Registro(v, PorId) is { } r) { using var x = k.OpenSubKey(r); texto = x?.GetValue("Layout Text") as string ?? ""; nome = Traduzir(x?.GetValue("Layout Display Name") as string) ?? texto; }
        if (lingua != "") lingua = char.ToUpper(lingua[0]) + lingua[1..];
        return (idioma, regiao, texto, lingua == "" || nome.StartsWith(lingua.Split(' ')[0], StringComparison.OrdinalIgnoreCase) ? nome : nome == "" ? lingua : "{0}, teclado {1}".Tr(lingua, nome));
    }

    static string Traduzir(string s) { var b = new char[200]; return s != null && W.SHLoadIndirectString(s, b, b.Length, IntPtr.Zero) == 0 ? new string(b).TrimEnd('\0') : null; }

    /// <summary>A janela que recebe o que se digita: em app da loja, ela é de outro programa que a moldura.</summary>
    public static IntPtr Foco()
    {
        var g = new W.GUIINFO { Tam = Marshal.SizeOf<W.GUIINFO>() };
        return !W.GetGUIThreadInfo(0, ref g) ? W.GetForegroundWindow() : g.Foco != IntPtr.Zero ? g.Foco : g.Ativa != IntPtr.Zero ? g.Ativa : W.GetForegroundWindow();
    }

    // shortcut: o console antigo (conhost) informa o teclado de quando abriu; o Terminal do Windows 11 informa certo. Se fizer falta, ler o do processo conhost.
    public static Um Atual()
    {
        var t = Todos(); if (t.Length < 2) return null; // com um só não há o que mostrar, como no Windows
        var h = W.GetKeyboardLayout(W.GetWindowThreadProcessId(Foco(), out _));
        return t.FirstOrDefault(x => x.H == h);
    }

    public static void Trocar(IntPtr janela, Um u) => W.PostMessage(janela, 0x50, IntPtr.Zero, u.H); // WM_INPUTLANGCHANGEREQUEST
}
