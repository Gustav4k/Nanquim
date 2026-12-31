using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
namespace Nanquim;

/// <summary>Em que versões do Windows o Nanquim já foi testado. Nas outras ele abre, mas diz isso uma vez.</summary>
static class Compativel
{
    /// <summary>Só entra aqui a build em que os testes de testes/README.md passaram num PC de verdade. A tabela do README acompanha.</summary>
    static readonly int[] testadas = [26300];
    public static int Build => Environment.OSVersion.Version.Build;
    public static bool Avisa(int build, int avisada) => !testadas.Contains(build) && build != avisada;
    public static void Conferir()
    {
        if (!Avisa(Build, Config.Atual.BuildAvisada)) return;
        Registro.Nota($"Windows {Build} ainda não testado"); new AvisoWindows(Build).Show();
    }
}

class AvisoWindows : Balao
{
    public AvisoWindows(int build)
    {
        Title = "Aviso do Nanquim".Tr(); AutomationProperties.SetName(this, Title);
        var marca = new Marca(30, T.Texto);
        var texto = U.Txt("O seu Windows é a build {0}, em que o Nanquim ainda não foi testado. Ele deve funcionar, mas alguma parte pode aparecer errada.\n\nSe isso acontecer, Ctrl+Alt+Q traz o Windows original de volta na hora.".Tr(build), 14);
        texto.TextWrapping = TextWrapping.Wrap; texto.TextTrimming = TextTrimming.None; texto.LineHeight = 20; texto.Margin = new(0, 18, 0, 20);
        var voltar = new Peca(Rotulo("Voltar ao Windows".Tr()), "Voltar ao Windows original".Tr(), App.Sair, T.PecaHover, T.PecaAtiva) { Height = 48, Margin = new(0, 0, T.Vao, 0) };
        var certo = Rotulo("Continuar".Tr()); certo.Foreground = T.Tinta(T.Atual.SobreDestaque);
        var continuar = new Peca(certo, "Continuar".Tr(), () => { Config.Atual.BuildAvisada = build; Config.Salvar(); Sumir(); }, T.Atual.Destaque, T.Atual.Destaque) { Height = 48 };
        Montar(marca, U.Linha(16, marca, U.Txt("Windows ainda não testado".Tr(), 22, peso: FontWeights.SemiBold, grande: true)), texto,
            new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Children = { voltar, continuar } });
    }
}
