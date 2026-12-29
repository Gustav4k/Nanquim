using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Nanquim;

/// <summary>
/// Um recorte só para todos os ícones. Placa pronta (quadrado, círculo) cresce até encher a forma e as cores da borda se estendem
/// pelos cantos; símbolo solto ganha uma placa que contrasta com ele. Todos saem com o mesmo tamanho, a mesma curva e o mesmo fio.
/// </summary>
static class Icones
{
    const int N = 144, Sub = 3;

    public static BitmapSource Recortar(BitmapSource b)
    {
        if (b.Format != PixelFormats.Pbgra32) b = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0);
        int w = b.PixelWidth, h = b.PixelHeight; var p = new byte[w * h * 4]; b.CopyPixels(p, w * 4, 0);
        int A(int x, int y) => p[(y * w + x) * 4 + 3];
        // O que é desenho de verdade, sem a margem vazia e sem sombra.
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (A(x, y) > 110) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        if (x1 < x0) return b;
        double bw = x1 - x0 + 1, bh = y1 - y0 + 1, cx = (x0 + x1 + 1) / 2.0, cy = (y0 + y1 + 1) / 2.0, prop = bw / bh;

        // Placa: quase quadrada e com a borda preenchida. Mede num anel redondo logo por dentro do contorno.
        int cheios = 0; double soma = 0, cor = 0; const int V = 96;
        for (int i = 0; i < V; i++) { double a = i * Math.Tau / V; if (A((int)Math.Clamp(cx + Math.Cos(a) * bw * .455, 0, w - 1), (int)Math.Clamp(cy + Math.Sin(a) * bh * .455, 0, h - 1)) > 235) cheios++; }
        bool placa = prop is > .9 and < 1.11 && cheios >= V * .97;
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { int k = (y * w + x) * 4; soma += p[k + 3] / 255.0; cor += (p[k] * .114 + p[k + 1] * .587 + p[k + 2] * .299) / 255; }
        double claro = cor / Math.Max(1, soma); bool placaClara = claro < .30;

        void Ler(double x, double y, Span<double> c)
        {
            x = Math.Clamp(x - .5, 0, w - 1.001); y = Math.Clamp(y - .5, 0, h - 1.001); int i = (int)x, j = (int)y; double fx = x - i, fy = y - j;
            for (int k = 0; k < 4; k++)
            {
                int q = (j * w + i) * 4 + k, d = i + 1 < w ? 4 : 0, l = j + 1 < h ? w * 4 : 0;
                c[k] = (p[q] * (1 - fx) + p[q + d] * fx) * (1 - fy) + (p[q + l] * (1 - fx) + p[q + l + d] * fx) * fy;
            }
        }
        var o = new byte[N * N * 4];
        // Ícone que só existe pequeno não é esticado além do razoável.
        double escala = placa ? Math.Min(bw, bh) * .985 / N : Math.Max(Math.Max(bw, bh) / (N * .64), .34);
        Parallel.For(0, N, j =>
        {
            Span<double> c = stackalloc double[4];
            for (int i = 0; i < N; i++)
            {
                double sb = 0, sg = 0, sr = 0, sa = 0;
                for (int v = 0; v < Sub; v++) for (int u = 0; u < Sub; u++)
                    {
                        double x = i + (u + .5) / Sub - N / 2.0, y = j + (v + .5) / Sub - N / 2.0, f = Math.Pow(Math.Abs(x) / (N * .49), 4.6) + Math.Pow(Math.Abs(y) / (N * .49), 4.6);
                        if (f > 1) continue;
                        double qx = x * escala, qy = y * escala, B, G, R;
                        if (placa)
                        {
                            // Fora do desenho: vale a cor mais próxima no caminho até o centro.
                            Ler(cx + qx, cy + qy, c); for (double k = .985; c[3] < 252 && k > .7; k -= .012) Ler(cx + qx * (k - .02), cy + qy * (k - .02), c);
                            double a = Math.Max(1, c[3]) / 255; (B, G, R) = (c[0] / a, c[1] / a, c[2] / a);
                        }
                        else
                        {
                            double t = .5 + y / N, g = placaClara ? 252 - 22 * t : 84 - 34 * t; (B, G, R) = (g, g, g + (placaClara ? 0 : -1));
                            if (Math.Abs(qx) < bw / 2 + 1 && Math.Abs(qy) < bh / 2 + 1) { Ler(cx + qx, cy + qy, c); double a = c[3] / 255; (B, G, R) = (B * (1 - a) + c[0], G * (1 - a) + c[1], R * (1 - a) + c[2]); }
                        }
                        // Fio de luz por dentro da borda, mais forte em cima.
                        double fio = Math.Clamp((f - .885) / .115, 0, 1); fio *= fio * (y < 0 ? .42 : .20);
                        sb += B + (255 - B) * fio; sg += G + (255 - G) * fio; sr += R + (255 - R) * fio; sa++;
                    }
                int s = (j * N + i) * 4; const double T2 = Sub * Sub;
                (o[s], o[s + 1], o[s + 2], o[s + 3]) = ((byte)Math.Clamp(sb / T2, 0, 255), (byte)Math.Clamp(sg / T2, 0, 255), (byte)Math.Clamp(sr / T2, 0, 255), (byte)(255 * sa / T2));
            }
        });
        var r = BitmapSource.Create(N, N, 96, 96, PixelFormats.Pbgra32, null, o, N * 4); r.Freeze(); return r;
    }

    /// <summary>Preto e branco com contraste: estica os tons do próprio ícone em vez de só tirar a cor.</summary>
    public static BitmapSource Cinza(BitmapSource b)
    {
        int w = b.PixelWidth, h = b.PixelHeight; var p = new byte[w * h * 4]; b.CopyPixels(p, w * 4, 0);
        var l = new double[w * h]; var tons = new List<double>(w * h);
        for (int i = 0; i < l.Length; i++) { double a = p[i * 4 + 3] / 255.0; if (a < .02) continue; l[i] = (p[i * 4] * .10 + p[i * 4 + 1] * .52 + p[i * 4 + 2] * .38) / 255 / a; if (a > .9) tons.Add(l[i]); }
        if (tons.Count == 0) return b;
        tons.Sort(); double lo = tons[tons.Count / 50], hi = tons[tons.Count - 1 - tons.Count / 50], faixa = Math.Max(.35, hi - lo), meio = (lo + hi) / 2;
        for (int i = 0; i < l.Length; i++)
        {
            double a = p[i * 4 + 3] / 255.0, t = Math.Clamp((l[i] - meio) / faixa + .5, 0, 1); t = .5 * l[i] + .5 * (.13 + .85 * t); t = Math.Clamp(t + .35 * (t - .5) * (1 - Math.Abs(2 * t - 1)), 0, 1);
            p[i * 4] = p[i * 4 + 1] = p[i * 4 + 2] = (byte)(255 * t * a);
        }
        var c = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, p, w * 4); c.Freeze(); return c;
    }
}
