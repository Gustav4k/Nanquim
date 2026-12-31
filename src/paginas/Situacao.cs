using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
namespace Nanquim;

/// <summary>Como está o PC agora: processador, memória, espaço e saúde dos discos, e se algo pede atenção.</summary>
class Situacao : StackPanel
{
    class Medidor
    {
        public readonly Border Caixa; readonly TextBlock valor = U.Txt("–", 24, peso: FontWeights.SemiBold, grande: true), detalhe = U.Txt("", T.TxtP, T.TextoSuave); readonly ScaleTransform cheio = new(0, 1); readonly string nome;
        public Medidor(string nome)
        {
            this.nome = nome; valor.HorizontalAlignment = HorizontalAlignment.Right; var n = U.Txt(nome, T.TxtM, T.TextoSuave); n.VerticalAlignment = VerticalAlignment.Center;
            var trilho = new Border { Height = 4, CornerRadius = new(2), Background = T.Trilho, Margin = new(0, 6, 0, 8), Child = new Border { CornerRadius = new(2), Background = T.Destaque, RenderTransform = cheio } };
            Caixa = new Border { Background = T.Trilho, CornerRadius = new(T.RaioPeca), Padding = new(14, 8, 14, 10), Margin = new(0, 0, T.Vao, T.Vao), Focusable = true, Child = new StackPanel { Children = { new Grid { Children = { n, valor } }, trilho, detalhe } } };
        }
        public void Por(int pct, string d)
        {
            if (valor.Text != pct + "%") valor.Text = pct + "%"; detalhe.Text = d; AutomationProperties.SetName(Caixa, $"{nome}: {pct}%, {d}");
            cheio.Anima(ScaleTransform.ScaleXProperty, Math.Clamp(pct / 100.0, 0, 1), T.Longo);
        }
    }

    readonly Medidor cpu = new("Processador".Tr()), memoria = new("Memória".Tr()); readonly Dictionary<string, Medidor> discos = []; readonly UniformGrid grade;
    readonly TextBlock ico = U.Ico("\uE73E", 16), resumo = U.Txt("Verificando".Tr(), T.TxtM, peso: FontWeights.SemiBold), resto = U.Txt("", T.TxtP, T.TextoSuave);
    (long o, long n, long u) antes; double media; List<(string nome, int saude)> saude; DateTime olhei;

    public Situacao()
    {
        grade = new UniformGrid { Columns = 3, Margin = new(0, 0, -T.Vao, 0), Children = { cpu.Caixa, memoria.Caixa } };
        foreach (var d in Fixos()) { var m = discos[d.Name] = new("Disco {0}".Tr(d.Name.TrimEnd('\\'))); grade.Children.Add(m.Caixa); }
        resumo.TextWrapping = TextWrapping.Wrap; resumo.TextTrimming = TextTrimming.None; resto.TextWrapping = TextWrapping.Wrap; resto.TextTrimming = TextTrimming.None;
        ico.Margin = new(0, 0, 12, 0); DockPanel.SetDock(ico, Dock.Left);
        Children.Add(grade); Children.Add(new Border { Background = T.Trilho, CornerRadius = new(T.RaioPeca), Padding = new(14, 9, 14, 10), Child = new DockPanel { Children = { ico, U.Coluna(1, resumo, resto) } } });
    }
    static List<DriveInfo> Fixos() => [.. DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady).Take(7)];
    static string Gb(double b) => b >= 1e12 * 1.0995 ? (b / (1L << 40)).ToString("0.0", Lingua.Cultura) + " TB" : $"{b / (1L << 30):0} GB";

    public void Ler()
    {
        W.GetSystemTimes(out var o, out var n, out var u); long total = n - antes.n + u - antes.u, livre = o - antes.o; bool vale = antes.n > 0 && total > Environment.ProcessorCount * 5_000_000L; if (vale || antes.n == 0) antes = (o, n, u); // menos de meio segundo é só ruído
        if (vale) { int c = (int)(100 * (total - livre) / total); media = media * .8 + c * .2; cpu.Por(c, "{0} núcleos lógicos".Tr(Environment.ProcessorCount)); }
        var m = new W.MEMORIA { Len = System.Runtime.InteropServices.Marshal.SizeOf<W.MEMORIA>() }; W.GlobalMemoryStatusEx(ref m);
        memoria.Por((int)m.Uso, "{0} de {1} em uso".Tr(Gb(m.Total - m.Livre), Gb(m.Total)));
        var espaco = new List<(string, int)>();
        foreach (var d in Fixos())
        {
            int usado = (int)(100 - 100 * d.TotalFreeSpace / Math.Max(1, d.TotalSize)); espaco.Add((d.Name.TrimEnd('\\'), 100 - usado));
            if (discos.TryGetValue(d.Name, out var x)) x.Por(usado, "{0} livres de {1}".Tr(Gb(d.TotalFreeSpace), Gb(d.TotalSize)));
        }
        if (DateTime.Now - olhei > TimeSpan.FromMinutes(10)) { olhei = DateTime.Now; Task.Run(() => App.Tentar("saúde dos discos", () => { var s = Saude(); App.Ui(() => { saude = s; Ler(); }); })); }
        var ligado = TimeSpan.FromMilliseconds(Environment.TickCount64);
        using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
        var pede = Atencao((int)m.Uso, media, espaco, saude ?? [], k != null, ligado.TotalDays);
        ico.Text = pede.Count == 0 ? "\uE73E" : "\uE7BA"; resumo.Text = pede.Count == 0 ? "Está tudo bem com o PC".Tr() : string.Join("\n", pede);
        string disco = saude == null ? "Verificando a saúde dos discos".Tr() : saude.Count == 0 ? "O Windows não informou a saúde dos discos".Tr() : string.Join(", ", saude.Select(s => $"{s.nome}: {s.saude switch { 0 => "saudável".Tr(), 1 => "em alerta".Tr(), 2 => "com defeito".Tr(), _ => "saúde não informada".Tr() }}"));
        resto.Text = "{0}. Ligado há {1}.".Tr(disco, ligado.TotalDays >= 1 ? "{0} d e {1} h".Tr((int)ligado.TotalDays, ligado.Hours) : ligado.TotalHours >= 1 ? "{0} h e {1} min".Tr(ligado.Hours, ligado.Minutes) : $"{ligado.Minutes} min");
    }

    /// <summary>O que pede atenção, do mais grave ao mais leve. Vazio quando está tudo bem.</summary>
    public static List<string> Atencao(int memoria, double cpu, List<(string nome, int livre)> espaco, List<(string nome, int saude)> discos, bool reiniciar, double dias)
    {
        var l = new List<string>();
        foreach (var d in discos) if (d.saude is 1 or 2) l.Add("O disco {0} dá sinais de defeito: faça uma cópia dos seus arquivos".Tr(d.nome));
        foreach (var d in espaco) if (d.livre < 10) l.Add("Pouco espaço no disco {0}: restam {1}%".Tr(d.nome, d.livre));
        if (memoria >= 90) l.Add("Memória quase cheia: feche algum programa".Tr());
        if (cpu >= 90) l.Add("Processador no limite há alguns segundos".Tr());
        if (reiniciar) l.Add("O Windows precisa reiniciar para terminar uma atualização".Tr());
        else if (dias >= 14) l.Add("Ligado há {0} dias: reiniciar costuma ajudar".Tr((int)dias));
        return l;
    }

    /// <summary>A saúde que o próprio disco declara ao Windows: 0 boa, 1 alerta, 2 ruim.</summary>
    static List<(string, int)> Saude()
    {
        var l = new List<(string, int)>(); dynamic loc = Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator"));
        dynamic s = loc.ConnectServer(".", @"root\Microsoft\Windows\Storage");
        foreach (dynamic d in s.ExecQuery("SELECT FriendlyName, HealthStatus FROM MSFT_PhysicalDisk"))
            l.Add(((string)d.Properties_.Item("FriendlyName").Value ?? "Disco".Tr(), d.Properties_.Item("HealthStatus").Value is { } v ? Convert.ToInt32(v) : 5));
        return l;
    }
}
