using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Nanquim;

/// <summary>O nome e o ícone do app de verdade, quando o arquivo que roda traz os do Electron, a base em que ele foi feito.</summary>
static class Proprio
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint PrivateExtractIconsW(string arq, int i, int w, int h, out IntPtr ic, out uint id, uint n, uint f);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    // ---------- Projeto rodando pelo electron.exe da própria pasta ----------
    public static string Projeto(string exe)
    {
        int i = exe?.IndexOf(@"\node_modules\electron\", StringComparison.OrdinalIgnoreCase) ?? -1;
        return i > 0 ? exe[..i] : null;
    }

    /// <summary>Nulo quando o arquivo já fala pelo app.</summary>
    public static string Nome(string exe)
    {
        if (Projeto(exe) is not { } p) return null;
        string nome = null;
        App.Tentar("nome do projeto", () => { using var d = Pacote(p); if (d != null) nome = Campo(d.RootElement, "build", "productName") ?? Campo(d.RootElement, "productName") ?? Campo(d.RootElement, "name"); });
        return string.IsNullOrWhiteSpace(nome) ? Path.GetFileName(p) : nome;
    }
    static JsonDocument Pacote(string pasta) { var a = Path.Combine(pasta, "package.json"); return File.Exists(a) ? JsonDocument.Parse(File.ReadAllText(a)) : null; }
    static string Campo(JsonElement e, params string[] nomes) { foreach (var n in nomes) if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(n, out e)) return null; return e.ValueKind == JsonValueKind.String ? e.GetString() : null; }

    // ---------- Ícone ----------
    // O logo do Electron reduzido a 16 por 16 tons. Nos outros ícones testados a diferença média passa de 25; no logo é zero.
    static readonly byte[] Logo = Convert.FromHexString("0000000000000004040000000000000000000000091E2C2F2F2C1E0900000000000000172E2F2F2F2F2F2F2E170000000000172F2F2F2F7F8C302F2F2F17000000092E2F2F2F2F4E5E762F2F2F2E0900001E2F347F75655E7887747F342F1E00002C2F634242814D2F416545612F2C00032F2F437B792F39392F7569422F2F03032F2F3193452F63622F75662F2F2F03002C2F5C4E76592F2F337235322F2C00001E2F818A30677C5D4F4C90802F1E0000082E3E452F7E2F4B90755F3E2E08000000162F2F2F4F7E7E4E2F2F2F160000000000162E2F2F2F2F2F2F2E1600000000000000081E2C2F2F2C1E080000000000000000000000030300000000000000");
    public static byte[] Tons(BitmapSource b)
    {
        if (b.Format != PixelFormats.Pbgra32) b = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0);
        int w = b.PixelWidth, h = b.PixelHeight; var p = new byte[w * h * 4]; b.CopyPixels(p, w * 4, 0); var s = new double[256]; var n = new int[256];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int k = (y * w + x) * 4, c = y * 16 / h * 16 + x * 16 / w; s[c] += p[k] * .114 + p[k + 1] * .587 + p[k + 2] * .299; n[c]++; }
        return [.. s.Select((v, i) => (byte)Math.Round(v / Math.Max(1, n[i])))];
    }
    /// <summary>O ícone direto do arquivo. O Windows guarda uma cópia e segue entregando a velha depois que o app se atualiza.</summary>
    public static BitmapSource DoArquivo(string arq, int i)
    {
        if (PrivateExtractIconsW(arq, i, 256, 256, out var ic, out _, 1, 0) != 1 || ic == IntPtr.Zero) return null;
        try { return De(ic); } finally { DestroyIcon(ic); }
    }
    static bool Iguais(byte[] a, byte[] b) => a.Zip(b, (x, y) => Math.Abs(x - y)).Average() < 4;
    public static bool EhLogo(BitmapSource b) => Iguais(Tons(b), Logo);

    /// <summary>O da janela aberta; senão, o arquivo de ícone que o app carrega. Nulo se não há nenhum.</summary>
    public static BitmapSource Achar(string exe)
    {
        if (exe == null) return null;
        BitmapSource r = null;
        foreach (var h in Janelas.De(exe)) { App.Tentar("ícone da janela", () => r = DaJanela(h, exe)); if (r != null) return r; }
        App.Tentar("ícone do app", () => r = Projeto(exe) is { } p ? DaPasta(p) : DoPacote(Path.Combine(Path.GetDirectoryName(exe), "resources")));
        return r;
    }

    static BitmapSource DaJanela(IntPtr h, string exe)
    {
        W.SendMessageTimeout(h, 0x7F, 1, 0, 0x2, 300, out var ic); if (ic == IntPtr.Zero) return null;
        var b = De(ic); if (b.PixelWidth < 24 || EhLogo(b)) return null;
        // Quem não escolheu ícone para a janela mostra o do arquivo, e esse já se sabe que é o logo.
        if (PrivateExtractIconsW(exe, 0, b.PixelWidth, b.PixelHeight, out var doExe, out _, 1, 0) != 1 || doExe == IntPtr.Zero) return b;
        try { return Iguais(Tons(b), Tons(De(doExe))) ? null : b; } finally { DestroyIcon(doExe); }
    }
    static BitmapSource De(IntPtr ic) { var b = Imaging.CreateBitmapSourceFromHIcon(ic, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b.Freeze(); return b; }

    static BitmapSource DaPasta(string p)
    {
        using var d = Pacote(p);
        var ditos = d == null ? [] : new[] { Campo(d.RootElement, "build", "win", "icon"), Campo(d.RootElement, "build", "icon") }.Where(x => x != null).Select(x => Path.GetFullPath(Path.Combine(p, x))).Where(File.Exists);
        var pastas = Directory.GetDirectories(p).Where(x => Path.GetFileName(x) is not ("node_modules" or ".git" or "dist" or "release" or "out"));
        var arqs = new[] { p }.Concat(pastas).Concat(pastas.SelectMany(Directory.GetDirectories)).SelectMany(Directory.GetFiles).Select(a => (nome: Path.GetRelativePath(p, a), tam: new FileInfo(a).Length));
        return Primeiro(ditos.Concat(Ordem(arqs).Select(a => Path.Combine(p, a))), File.ReadAllBytes);
    }

    static BitmapSource DoPacote(string recursos)
    {
        if (!Directory.Exists(recursos)) return null;
        if (Primeiro(Directory.GetFiles(recursos, "*.ico"), File.ReadAllBytes) is { } solto) return solto;
        var arq = Path.Combine(recursos, "app.asar"); if (!File.Exists(arq)) return null;
        using var f = File.OpenRead(arq); var cab = new byte[16]; f.ReadExactly(cab);
        int tam = BitConverter.ToInt32(cab, 4), letras = BitConverter.ToInt32(cab, 12); if (letras <= 0 || letras > 64 << 20 || tam < letras) return null;
        var txt = new byte[letras]; f.ReadExactly(txt); using var d = JsonDocument.Parse(txt);
        var l = new Dictionary<string, (long onde, long tam)>();
        void Ver(JsonElement e, string pre)
        {
            foreach (var x in e.EnumerateObject())
                if (x.Value.TryGetProperty("files", out var dentro)) { if (x.Name != "node_modules") Ver(dentro, pre + x.Name + "/"); }
                else if (x.Value.TryGetProperty("offset", out var o) && x.Value.TryGetProperty("size", out var t)) l[pre + x.Name] = (long.Parse(o.GetString()) + 8 + tam, t.GetInt64());
        }
        Ver(d.RootElement.GetProperty("files"), "");
        return Primeiro(Ordem(l.Select(x => (x.Key, x.Value.tam))), n => { var b = new byte[l[n].tam]; f.Position = l[n].onde; f.ReadExactly(b); return b; });
    }

    /// <summary>Só o que tem cara de ícone de app: primeiro os que se chamam "icon", depois os mais perto da raiz, depois os maiores.</summary>
    public static List<string> Ordem(IEnumerable<(string nome, long tam)> arqs) => [.. arqs
        .Where(a => a.tam is > 200 and < 8 << 20 && Path.GetExtension(a.nome).ToLowerInvariant() is ".ico" or ".png" && Path.GetFileNameWithoutExtension(a.nome).ToLowerInvariant() is var n && (n.Contains("icon") || n.Contains("logo")))
        .OrderBy(a => Path.GetFileNameWithoutExtension(a.nome).ToLowerInvariant() is "icon" ? 0 : 1).ThenBy(a => a.nome.Count(c => c is '/' or '\\')).ThenByDescending(a => a.tam).Select(a => a.nome)];

    static BitmapSource Primeiro(IEnumerable<string> nomes, Func<string, byte[]> ler)
    {
        foreach (var n in nomes.Take(6))
            try
            {
                var b = BitmapDecoder.Create(new MemoryStream(ler(n)), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames.MaxBy(x => x.PixelWidth);
                b.Freeze(); if (b.PixelWidth >= 32 && !EhLogo(b)) return b;
            }
            catch (Exception e) when (e is IOException or NotSupportedException or FormatException or COMException or UnauthorizedAccessException) { Registro.Nota($"ícone {n}: {e.Message}"); }
        return null;
    }
}
