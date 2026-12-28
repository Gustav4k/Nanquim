using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace Nanquim;

/// <summary>O que aparece quando a gota cresce. Fica pronta desde o começo e só trabalha enquanto está à vista.</summary>
abstract class Pagina(string id) : Border
{
    public readonly string Id = id; readonly List<DispatcherTimer> relogios = [];
    public virtual void AoAbrir() { }
    protected void Cada(double seg, Action a) => relogios.Add(App.Relogio(seg, () => { if (IsVisible) a(); }));
    public void Parar() { foreach (var r in relogios) r.Stop(); }
    public static void Fechar() => App.Gota?.Recolher();
    public static void Uri(string u) { Fechar(); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u) { UseShellExecute = true })?.Dispose(); }
    public static UIElement Risco() => new Border { Height = 1, Background = T.Trilho, Margin = new(0, 0, 0, T.Vao) };
    public static Peca Pe(string ico, string nome, Action a) => new(U.Linha(10, U.Ico(ico, 15), U.Txt(nome, 13)), nome, a) { Height = 44, Margin = new(0, 0, T.Vao, 0) };
}

/// <summary>Agora: de um lado música, rede, som e calendário; do outro, os avisos.</summary>
class Agora : Pagina
{
    readonly Rapido rapido = new(); readonly Avisos avisos = new();
    public Agora() : base("agora")
    {
        Padding = new(14, 14, 14, 2);
        var g = new Grid(); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = new(21) }); g.ColumnDefinitions.Add(new());
        g.Children.Add(new Rolo { Content = rapido }.Em(0, 0)); g.Children.Add(new Border { Width = 1, Background = T.Trilho, Margin = new(0, 6, 0, 6) }.Em(1, 0)); g.Children.Add(avisos.Em(2, 0));
        Child = g; Cada(2, rapido.Ler); Cada(3, avisos.Ler);
    }
    public override void AoAbrir()
    {
        rapido.Ler(); avisos.Ler();
        Mov.Cascata(rapido.Children.Cast<UIElement>(), 35, 26, 60);
    }
}
