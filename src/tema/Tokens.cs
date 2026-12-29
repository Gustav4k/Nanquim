using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
namespace Nanquim;

// Camada 1: valores crus. Só a camada 2 cita estes nomes. Preto, branco e transparência; nenhum matiz.
static class Primitivo
{
    public const string Branco = "#FFFFFF", Neve = "#F7F7F8", Gelo = "#5C5C61", Prata = "#B9B9BE", Preto = "#000000", Tinta = "#0B0B0C", Carvao = "#101012", Grafite = "#2A2A2D",
        Cinza = "#1E1E21", Fumo = "#3A3A3E", Bruma = "#D2D2D6", Aluminio = "#ECECEF", Chumbo = "#4A4A4F";
    public static string Claro(int pct) => $"#{pct * 255 / 100:X2}FFFFFF";
    public static string Escuro(int pct) => $"#{pct * 255 / 100:X2}000000";
}

// Camada 2: papéis. Cada tema preenche os mesmos papéis.
record Tema(string Id, int Modo, string Nome, string Frase, bool Claro,
    string Vidro,        // a gota aberta ou com uma janela atrás, sempre opaca; sobre a tinta quem faz o vidro é o sombreador
    string Solido,       // menus e dicas
    string Fio, string Texto, string TextoSuave, string Destaque, string SobreDestaque,
    string Hover, string Ativo, string Trilho, string BordaFrente, string BordaFundo)
{
    static string C(int p) => Primitivo.Claro(p);
    static string E(int p) => Primitivo.Escuro(p);
    public static readonly Tema[] Todos =
    [
        new("noite", 0, "Noite", "Água preta, tinta branca", false, "#FF0B0B0C", Primitivo.Carvao, C(14),
            Primitivo.Branco, Primitivo.Prata, Primitivo.Branco, Primitivo.Tinta, C(13), C(22), C(16), Primitivo.Branco, Primitivo.Grafite),
        new("papel", 1, "Papel", "Papel branco, tinta preta", true, "#FFF7F7F8", Primitivo.Neve, E(12),
            Primitivo.Tinta, Primitivo.Gelo, Primitivo.Tinta, Primitivo.Branco, E(7), E(13), E(12), Primitivo.Tinta, Primitivo.Prata),
        new("fumaca", 2, "Fumaça", "Véus cinza, sem nenhuma borda", false, "#FF1C1C1F", Primitivo.Cinza, C(16),
            Primitivo.Branco, Primitivo.Bruma, Primitivo.Bruma, Primitivo.Tinta, C(11), C(20), C(15), Primitivo.Prata, Primitivo.Fumo),
        new("mercurio", 3, "Mercúrio", "Metal líquido, reflexos fortes", true, "#FFE9E9EC", Primitivo.Aluminio, E(16),
            Primitivo.Preto, Primitivo.Chumbo, Primitivo.Preto, Primitivo.Branco, E(9), E(16), E(14), Primitivo.Preto, Primitivo.Prata),
    ];
    public static Tema Por(string id) => Todos.FirstOrDefault(t => t.Id == id) ?? Todos[id == "branco" ? 1 : 0]; // "preto" e "branco" são da 1.x
}

// Camada 3: componentes. As telas usam só isto.
static class T
{
    public static Tema Atual = Tema.Todos[0];

    public static Color Cor(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    public static SolidColorBrush Tinta(string hex) { var b = new SolidColorBrush(Cor(hex)); b.Freeze(); return b; }

    public static bool Retrato; // fotos de desenvolvimento, fora da tela

    public static Brush SolidoFundo => Tinta(Atual.Solido);
    public static Brush Fio => Tinta(Atual.Fio);
    public const string PecaFundo = "#00808080";
    public static string PecaHover => Atual.Hover;
    public static string PecaAtiva => Atual.Ativo;
    public static Brush Trilho => Tinta(Atual.Trilho);
    public static Brush Texto => Tinta(Atual.Texto);
    public static Brush TextoSuave => Tinta(Atual.TextoSuave);
    public static Brush Destaque => Tinta(Atual.Destaque);
    public static Brush SobreDestaque => Tinta(Atual.SobreDestaque);

    // Espaço (base 4), raio, tamanho
    public const double Vao = 4, Margem = 6;
    public const double RaioPeca = 14, RaioGota = 30;
    // Rodapé que as janelas maximizadas deixam livre: o de uma barra comum. A doca aberta, com ícone levantado e onda, tem de caber nele.
    public const double BarraReserva = 48;
    public const double PecaAltura = 36;
    public const double Celula = 96;
    public static double Celulas(double n) => n * (Celula + Vao) - Vao;

    // Tipografia: peso e tamanho fazem a hierarquia
    public static readonly FontFamily Fonte = new("Segoe UI Variable Text, Segoe UI");
    public static readonly FontFamily FonteGrande = new("Segoe UI Variable Display, Segoe UI");
    public static readonly FontFamily FonteIcone = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    public const double TxtP = 12, TxtM = 14, TxtG = 18, TxtXG = 28;

    // Movimento
    public static TimeSpan Curto => Dur(140);
    public static TimeSpan Medio => Dur(260);
    public static TimeSpan Longo => Dur(520);
    static TimeSpan Dur(int ms) => TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? ms : 1);

    public static double Dpi = 1;

    public static void AplicarRecursos(ResourceDictionary r)
    {
        r["Menu.Fundo"] = SolidoFundo; r["Menu.Texto"] = Texto; r["Menu.Borda"] = Trilho;
        r["Menu.ItemHover"] = Destaque; r["Menu.ItemHoverTexto"] = SobreDestaque;
        r["Rolagem.Peca"] = TextoSuave; r["Foco"] = Destaque; r["Cursor.Cheio"] = Destaque; r["Cursor.Trilho"] = Trilho; r["Raio.Puxador"] = new CornerRadius(3); r["Raio.Cursor"] = new CornerRadius(8);
        r["Raio.Foco"] = new CornerRadius(RaioPeca); r["Raio.Dica"] = new CornerRadius(9); r["Raio.Menu"] = new CornerRadius(16);
        r["Dica.Fundo"] = SolidoFundo; r["Dica.Texto"] = Texto;
    }

    public static double Contraste(string a, string b)
    {
        static double L(string h)
        {
            var c = Cor(h);
            static double F(byte v) { var s = v / 255.0; return s <= .03928 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4); }
            return .2126 * F(c.R) + .7152 * F(c.G) + .0722 * F(c.B);
        }
        var (x, y) = (L(a), L(b));
        return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
    }
}
