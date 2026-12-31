using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
namespace Nanquim;

/// <summary>O desenho do dia como imagem: vai para o papel de parede do Windows (outros monitores, Visão de Tarefas) e para as miniaturas.</summary>
static class Papel
{
    /// <summary>Cada dia uma semente; "Outro desenho" soma. Uma palavra fixa a dela. O traço vai nos bits de cima.</summary>
    public static int Semente => Com(Config.Atual.Palavra.Trim() is { Length: > 0 } p ? De(p) : (int)(DateTime.Today - new DateTime(2020, 1, 1)).TotalDays * 31 + Config.Atual.Desenho * 7919, Math.Max(0, Array.FindIndex(Fluido.Tracos, t => t.id == Config.Atual.Traco)));
    public static int Com(int semente, int traco) => semente & 0xFFFFFFF | traco << 28;
    /// <summary>A mesma palavra dá a mesma semente em qualquer PC, com ou sem maiúsculas.</summary>
    public static int De(string palavra) { uint h = 2166136261; foreach (var c in palavra.Trim().ToLowerInvariant()) h = (h ^ c) * 16777619; return (int)(h & 0xFFFFFFF); }
    static readonly object trava = new();

    public static string Arquivo(Tema t, int semente, int w, int h)
    {
        string Nome(Tema x) => Path.Combine(Config.Pasta, $"papel-tinta-{x.Id}-{semente}-{w}x{h}.png");
        lock (trava)
        {
            if (Tema.Todos.All(x => File.Exists(Nome(x)))) return Nome(t);
            foreach (var velho in Directory.GetFiles(Config.Pasta, "papel-*.png")) File.Delete(velho);
            using var f = new Fluido(w, h); f.Pronto(semente);
            foreach (var x in Tema.Todos) { f.Modo = Fluido.Modos.De(x.Modo); Salvar(Imagem(f, w, h), Nome(x)); }
        }
        return Nome(t);
    }
    public static BitmapSource Imagem(Fluido f, int w, int h) { var b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, f.Foto(), w * 4); b.Freeze(); return b; }

    public static void Salvar(BitmapSource b, string arq)
    {
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(b));
        using (var f = File.Create(arq + ".tmp")) enc.Save(f);
        File.Move(arq + ".tmp", arq, true); // desligar no meio não deixa imagem pela metade
    }
}

/// <summary>Os widgets da 2.0: palavras dentro da água. Viram máscara: o sombreador inverte a cor delas contra a tinta.</summary>
static class Escrita
{
    public record Letra(string Id, string Nome, string Fonte, FontWeight Peso, double Tam, bool Empilha = false, bool Pontos = false);
    public static readonly Letra[] Todas =
    [
        new("bloco", "Bloco", "Segoe UI Variable Display, Segoe UI", FontWeights.Black, .46, Empilha: true),
        new("linha", "Linha", "Segoe UI Variable Display, Segoe UI", FontWeights.SemiBold, .40),
        new("pontos", "Pontos", "Segoe UI Variable Display, Segoe UI", FontWeights.Bold, .40, Pontos: true),
        new("livro", "Livro", "Sitka Banner, Georgia", FontWeights.Normal, .46),
    ];
    public static Letra Por(string id) => Todas.FirstOrDefault(l => l.Id == id) ?? Todas[0];

    static FormattedText Texto(string s, string fonte, FontWeight peso, double tam) => new(s, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily(fonte), FontStyles.Normal, peso, FontStretches.Normal), Math.Max(1, tam), Brushes.White, 1);

    /// <summary>O que vai escrito na água agora.</summary>
    public record Dados(DateTime Agora, string Letra, string[] Quais, string Tempo, string Musica, string Nota, int[] Maquina);
    public static readonly (string id, string nome)[] Escritos = [("hora", "Hora"), ("data", "Data"), ("tempo", "Tempo"), ("mes", "Régua do mês"), ("musica", "Música"), ("maquina", "Computador"), ("nota", "Nota")];

    // Pelo contorno real, não pela caixa da fonte: assim tudo alinha na mesma margem.
    static Geometry G(string s, double tam, FontWeight peso, string fonte = null) => Texto(s, fonte ?? T.Fonte.Source, peso, tam).BuildGeometry(new());

    /// <summary>Hora de um lado, o resto do outro, a régua do mês no alto. Lado 1: hora à esquerda.</summary>
    public static void Desenhar(DrawingContext dc, Dados d, double w, double h, int lado, bool semHora = false)
    {
        var l = Por(d.Letra); bool Tem(string id) => d.Quais.Contains(id); double margem = h * .085, corpo = h * .029;
        void Em(Geometry g, double topo, int onde) { var b = g.Bounds; if (b.IsEmpty) return; dc.PushTransform(new TranslateTransform((onde > 0 ? margem : w - margem - b.Width) - b.X, topo)); dc.DrawGeometry(Brushes.White, null, g); dc.Pop(); }

        // Hora, data e tempo
        var partes = !Tem("hora") ? [] : l.Empilha ? new[] { d.Agora.ToString("HH"), d.Agora.ToString("mm") } : [d.Agora.ToString("HH:mm")];
        var zero = G("0", h * l.Tam, l.Peso, l.Fonte).Bounds; double vao = h * .035, y = partes.Length == 0 ? h * .72 : (h - partes.Length * zero.Height - (partes.Length - 1) * vao - h * .09) / 2;
        foreach (var p in partes)
        {
            var g = G(p, h * l.Tam, l.Peso, l.Fonte);
            if (semHora) { }
            else if (l.Pontos) Pontilhar(dc, g, lado > 0 ? margem : w - margem - g.Bounds.Width, y, h * .0165); else Em(g, y - zero.Y, lado);
            y += Math.Max(zero.Height, g.Bounds.Bottom - zero.Y) + vao; // no Livro o 4 e o 7 descem da linha
        }
        y -= h * .012;
        if (Tem("data")) { var x = d.Agora.ToString("dddd, d 'de' MMMM".Tr(), Lingua.Cultura); Em(G(char.ToUpper(x[0]) + x[1..], corpo, FontWeights.SemiBold), y, lado); y += corpo * 1.45; }
        if (Tem("tempo") && d.Tempo != "") Em(G(d.Tempo, corpo, FontWeights.Normal), y, lado);

        // Régua do mês: um número por dia, hoje num disco
        if (Tem("mes"))
        {
            int n = DateTime.DaysInMonth(d.Agora.Year, d.Agora.Month); double passo = (w - 2 * margem) / (n - 1), t = h * .017, cy = h * .068;
            for (int i = 1; i <= n; i++)
            {
                var dia = new DateTime(d.Agora.Year, d.Agora.Month, i); bool hoje = i == d.Agora.Day, fds = dia.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday; double cx = margem + (i - 1) * passo;
                var g = G(i.ToString(), t, hoje ? FontWeights.Bold : FontWeights.SemiBold); var b = g.Bounds; g = Geometry.Combine(g, Geometry.Empty, GeometryCombineMode.Union, new TranslateTransform(cx - b.X - b.Width / 2, cy - b.Y - b.Height / 2));
                if (hoje) dc.DrawGeometry(Brushes.White, null, Geometry.Combine(new EllipseGeometry(new(cx, cy), t * 1.35, t * 1.35), g, GeometryCombineMode.Exclude, null));
                else { dc.PushOpacity(i < d.Agora.Day ? .5 : 1); dc.DrawGeometry(Brushes.White, null, g); dc.Pop(); if (fds) dc.DrawEllipse(Brushes.White, null, new(cx, cy + t * 1.5), h * .0018, h * .0018); }
            }
        }

        // Do outro lado, de baixo para cima
        double pe = h * .90, m = h * .022;
        void Linha(string s, FontWeight peso) { var f = Texto(s, T.Fonte.Source, peso, m); f.MaxTextWidth = w * .24; f.MaxLineCount = 6; f.Trimming = TextTrimming.CharacterEllipsis; f.TextAlignment = lado > 0 ? TextAlignment.Right : TextAlignment.Left; pe -= f.Height; dc.DrawText(f, new(lado > 0 ? w - margem - w * .24 : margem, pe)); }
        if (Tem("maquina") && d.Maquina is { } q)
        {
            string[] nomes = ["Processador".Tr(), "Memória".Tr(), "Disco".Tr()]; double larg = h * .24;
            for (int i = 2; i >= 0; i--)
            {
                double x = lado > 0 ? w - margem - larg : margem; dc.PushOpacity(.4); dc.DrawRectangle(Brushes.White, null, new(x, pe - h * .003, larg, h * .0012)); dc.Pop();
                dc.DrawRectangle(Brushes.White, null, new(x, pe - h * .005, larg * q[i] / 100, h * .005)); pe -= h * .013;
                var a = G(nomes[i], m * .85, FontWeights.Normal); var b = G(q[i] + "%", m * .85, FontWeights.SemiBold); double alt = G("P", m * .85, FontWeights.Normal).Bounds.Bottom;
                foreach (var (g, gx) in new[] { (a, x - a.Bounds.X), (b, x + larg - b.Bounds.Right) }) { dc.PushTransform(new TranslateTransform(gx, pe - alt)); dc.DrawGeometry(Brushes.White, null, g); dc.Pop(); }
                pe -= h * .032;
            }
            pe -= h * .012;
        }
        if (Tem("musica") && d.Musica != "") { var v = d.Musica.Split('\n'); if (v.Length > 1 && v[1] != "") Linha(v[1], FontWeights.Normal); Linha(v[0], FontWeights.SemiBold); pe -= h * .025; }
        if (Tem("nota") && d.Nota.Trim() != "") Linha(d.Nota.Trim(), FontWeights.Normal);
    }

    public static void Miniatura(DrawingContext dc, Letra l, double w, double h, Brush cor)
    {
        var g = G("14:27", h * .9, l.Peso, l.Fonte); var b = g.Bounds; double y = (h - b.Height) / 2;
        if (l.Pontos) { Pontilhar(dc, g, (w - b.Width) / 2, y, 3.1, cor); return; }
        if (l.Empilha) { double x = w / 2; foreach (var p in new[] { "14", "27" }) { var q = G(p, h * .64, l.Peso, l.Fonte); var c = q.Bounds; dc.PushTransform(new TranslateTransform(x - c.Width / 2 - c.X, (p == "14" ? 0 : h * .53) - c.Y)); dc.DrawGeometry(cor, null, q); dc.Pop(); } return; }
        dc.PushTransform(new TranslateTransform((w - b.Width) / 2 - b.X, y - b.Y)); dc.DrawGeometry(cor, null, g); dc.Pop();
    }

    // Retícula: cada ponto cresce com o quanto o algarismo cobre a sua casa.
    static void Pontilhar(DrawingContext dc, Geometry g, double x0, double y0, double passo, Brush cor = null)
    {
        var b = g.Bounds; int nx = (int)Math.Ceiling(b.Width / passo), ny = (int)Math.Ceiling(b.Height / passo); const int S = 8;
        var dv = new DrawingVisual(); using (var c = dv.RenderOpen()) { c.PushTransform(new ScaleTransform(S / passo, S / passo)); c.PushTransform(new TranslateTransform(-b.X, -b.Y)); c.DrawGeometry(Brushes.White, null, g); }
        var r = new RenderTargetBitmap(nx * S, ny * S, 96, 96, PixelFormats.Pbgra32); r.Render(dv); var px = new byte[nx * S * ny * S * 4]; r.CopyPixels(px, nx * S * 4, 0);
        for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++)
            {
                double s = 0; for (int v = 0; v < S; v++) for (int u = 0; u < S; u++) s += px[((j * S + v) * nx * S + i * S + u) * 4 + 3];
                s /= 255.0 * S * S; if (s > .12) { double raio = passo * .47 * Math.Sqrt(s); dc.DrawEllipse(cor ?? Brushes.White, null, new(x0 + (i + .5) * passo, y0 + (j + .5) * passo), raio, raio); }
            }
    }

    public static byte[] Mascara(Dados d, int w, int h, int lado)
    {
        byte[] Tirar(bool semHora)
        {
            var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) Desenhar(dc, d, w, h, lado, semHora);
            var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(dv);
            var px = new byte[w * h * 4]; r.CopyPixels(px, w * 4, 0);
            var a = new byte[w * h]; for (int i = 0; i < a.Length; i++) a[i] = px[i * 4 + 3];
            return a;
        }
        var tudo = Tirar(false); var x = Tirar(true); var y = new byte[w * h]; int raio = h / 90;
        // Duas médias móveis em cada direção: um borrão largo e barato em volta do texto miúdo.
        for (int v = 0; v < 2; v++) { int g = v == 0 ? 3 : 1; Borrar(x, y, w, h, 1, w, raio, g); Borrar(y, x, h, w, w, 1, raio, g); }
        var m = new byte[w * h * 2]; for (int i = 0; i < tudo.Length; i++) { m[i * 2] = tudo[i]; m[i * 2 + 1] = (byte)(x[i] * .9); }
        return m;
    }
    static void Borrar(byte[] de, byte[] para, int n, int linhas, int passo, int salto, int raio, int ganho) => Parallel.For(0, linhas, l =>
    {
        int o = l * salto, soma = 0, tam = 2 * raio + 1;
        for (int i = 0; i < raio; i++) soma += de[o + i * passo];
        for (int i = 0; i < n; i++)
        {
            if (i + raio < n) soma += de[o + (i + raio) * passo]; if (i - raio - 1 >= 0) soma -= de[o + (i - raio - 1) * passo];
            para[o + i * passo] = (byte)Math.Min(255, soma * ganho / tam);
        }
    });

    // ---------- Quem acompanha o mundo e reescreve ----------
    static readonly AutoResetEvent acorda = new(false); static Thread fio; static volatile bool chega;
    public static void Ligar() { chega = false; if (fio is { IsAlive: true }) { Reler(); return; } fio = new Thread(Rodar) { IsBackground = true, Name = "escrita", Priority = ThreadPriority.BelowNormal }; fio.SetApartmentState(ApartmentState.STA); fio.Start(); }
    public static void Desligar() { chega = true; acorda.Set(); }
    static volatile bool tudo; public static void Reler() { tudo = true; acorda.Set(); }

    static void Rodar()
    {
        string visto = null, maquina = null; long oc = 0, nu = 0, us = 0; int[] q = null; GlobalSystemMediaTransportControlsSessionManager ger = null; string musica = ""; int volta = 0;
        while (!chega)
        {
            try
            {
                var quais = Config.Atual.Escritos.ToArray(); if (tudo) { tudo = false; visto = null; }
                if (quais.Contains("musica") && volta % 2 == 0) try
                {
                    ger ??= GlobalSystemMediaTransportControlsSessionManager.RequestAsync().AsTask().GetAwaiter().GetResult();
                    var s = ger.GetCurrentSession(); musica = "";
                    if (s?.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing && s.TryGetMediaPropertiesAsync().AsTask().GetAwaiter().GetResult() is { } p) musica = p.Title + "\n" + p.Artist;
                }
                catch (Exception e) { ger = null; musica = ""; Registro.Nota("música na tinta: " + e.Message); } // sem o serviço de mídia, a hora continua andando
                if (quais.Contains("maquina") && volta % 4 == 0) q = Maquina(ref oc, ref nu, ref us);
                volta++;
                var a = DateTime.Now; var tempo = Clima.Agora is { } c ? "{0:0}° em {1}, {2}".Tr(c.Temp, c.Cidade, Clima.Nome(c.Codigo).ToLower()) : "";
                var d = new Dados(a, Config.Atual.Letra, quais, tempo, musica, Config.Atual.Nota ?? "", q);
                string chave = $"{a:yyyyMMddHHmm}|{d.Letra}|{string.Join(",", quais)}|{tempo}|{musica}|{d.Nota}|{Papel.Semente}", km = q == null ? "" : string.Join(",", q);
                // O número do processador muda toda hora: troca seco. O resto derrete.
                if (Mar.Aberto && (chave != visto || km != maquina)) { int w = W.GetSystemMetrics(0), h = W.GetSystemMetrics(1); Mar.Escrever(Mascara(d, w, h, Mar.LadoDe(Papel.Semente)), chave != visto); (visto, maquina) = (chave, km); }
            }
            catch (Exception e) { Registro.Erro("escrita", e); acorda.WaitOne(5000); }
            acorda.WaitOne(1000);
        }
    }

    static int[] Maquina(ref long oc, ref long nu, ref long us)
    {
        W.GetSystemTimes(out var o, out var n, out var u); long total = n - nu + u - us, livre = o - oc; int cpu = oc == 0 || total <= 0 ? 0 : (int)(100 * (total - livre) / total); (oc, nu, us) = (o, n, u);
        var m = new W.MEMORIA { Len = System.Runtime.InteropServices.Marshal.SizeOf<W.MEMORIA>() }; W.GlobalMemoryStatusEx(ref m);
        var hd = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); return [cpu, (int)m.Uso, (int)(100 - 100 * hd.AvailableFreeSpace / hd.TotalSize)];
    }
}

/// <summary>A marca do app: nove pontos. No lançador eles ondulam quando o mouse passa.</summary>
class Marca : FrameworkElement
{
    readonly ScaleTransform[] esc = [.. Enumerable.Range(0, 9).Select(_ => new ScaleTransform(1, 1))];
    readonly Brush cor;
    public Marca(double lado, Brush cor) { Width = Height = lado; this.cor = cor; VerticalAlignment = VerticalAlignment.Center; HorizontalAlignment = HorizontalAlignment.Center; }
    protected override void OnRender(DrawingContext dc)
    {
        double r = ActualWidth * .115;
        for (int i = 0; i < 9; i++)
        {
            var c = new Point(ActualWidth * (.16 + i % 3 * .34), ActualHeight * (.16 + i / 3 * .34));
            esc[i].CenterX = c.X; esc[i].CenterY = c.Y;
            dc.PushTransform(esc[i]); dc.DrawEllipse(cor, null, c, r, r); dc.Pop();
        }
    }
    public void Ondular()
    {
        for (int i = 0; i < 9; i++)
        {
            var e = TimeSpan.FromMilliseconds((i % 3 + (2 - i / 3)) * 45);
            esc[i].Anima(ScaleTransform.ScaleXProperty, 1, T.Longo, U.Mola, .25, e); esc[i].Anima(ScaleTransform.ScaleYProperty, 1, T.Longo, U.Mola, .25, e);
        }
    }

    /// <summary>ICO com PNG dentro: uma gota branca num quadrado preto.</summary>
    public static void GerarIcone(string arq)
    {
        int[] tam = [16, 24, 32, 48, 64, 128, 256];
        var pngs = tam.Select(n =>
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRoundedRectangle(T.Tinta(Primitivo.Tinta), new Pen(T.Tinta(Primitivo.Grafite), n / 64.0), new Rect(n / 128.0, n / 128.0, n - n / 64.0, n - n / 64.0), n * .24, n * .24);
                dc.PushTransform(new ScaleTransform(n / 100.0, n / 100.0));
                dc.DrawGeometry(Brushes.White, null, Geometry.Parse("M50,15 C50,15 76,45 76,61 A26,26 0 0 1 24,61 C24,45 50,15 50,15 Z"));
                dc.Pop();
            }
            var b = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32);
            b.Render(dv);
            var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(b));
            using var ms = new MemoryStream(); enc.Save(ms); return ms.ToArray();
        }).ToArray();
        using var w = new BinaryWriter(File.Create(arq));
        w.Write((short)0); w.Write((short)1); w.Write((short)tam.Length);
        int pos = 6 + 16 * tam.Length;
        for (int i = 0; i < tam.Length; i++)
        {
            w.Write((byte)tam[i]); w.Write((byte)tam[i]); w.Write((short)0); w.Write((short)1); w.Write((short)32);
            w.Write(pngs[i].Length); w.Write(pos); pos += pngs[i].Length;
        }
        foreach (var p in pngs) w.Write(p);
    }
}
