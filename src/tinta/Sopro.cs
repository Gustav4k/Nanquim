using System.Diagnostics;
using System.Runtime.InteropServices;
namespace Nanquim;

/// <summary>
/// Minimizar e restaurar. A janela real vira várias miniaturas ao vivo do DWM (uma por peça) numa camada transparente,
/// então a placa de vídeo faz tudo e nada é capturado nem injetado.
/// </summary>
static class Sopro
{
    static readonly W.WndProc proc = W.DefWindowProcW;
    static int registrada, tocando;

    public static bool Tocar(IntPtr h, RECT icone, bool volta, string efeito, Action fim = null)
    {
        if (efeito == "windows" || Interlocked.CompareExchange(ref tocando, 1, 0) != 0) return false;
        var de = Retangulo(h);
        var t = new Thread(() =>
        {
            try { Rodar(h, de, icone, volta, efeito, () => { if (fim != null) App.Ui(fim); fim = null; }); }
            catch (Exception e) { Registro.Erro("sopro", e); }
            finally { tocando = 0; if (fim != null) App.Ui(fim); }
        }) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        t.Start();
        return true;
    }

    static RECT Retangulo(IntPtr h)
    {
        var p = new W.WINDOWPLACEMENT { Len = Marshal.SizeOf<W.WINDOWPLACEMENT>() };
        W.GetWindowPlacement(h, ref p);
        if ((p.Flags & 2) == 0 && p.Show != 3) return p.Normal;
        var a = W.Monitor(h).Trabalho;
        return new RECT(a.L - 8, a.T - 8, a.R + 8, a.B + 8);
    }

    static double Suave(double x) => x < .5 ? 4 * x * x * x : 1 - Math.Pow(-2 * x + 2, 3) / 2;

    static void Rodar(IntPtr h, RECT de, RECT icone, bool volta, string efeito, Action quaseFim)
    {
        if (Interlocked.Exchange(ref registrada, 1) == 0)
        {
            var c = new W.WNDCLASS { Proc = Marshal.GetFunctionPointerForDelegate(proc), Nome = "NanquimSopro" };
            W.RegisterClassW(ref c);
        }
        int tw = W.GetSystemMetrics(0), th = W.GetSystemMetrics(1);
        // Sem superfície própria (0x200000): só as miniaturas aparecem. Clique atravessa.
        var tela = W.CreateWindowExW(0x200000 | 0x80 | 0x8 | 0x20 | 0x80000 | 0x08000000, "NanquimSopro", null, 0x80000000, 0, 0, tw, th, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        W.SetLayeredWindowAttributes(tela, 0, 255, 2);
        var ids = new List<IntPtr>();
        try
        {
            bool escorre = efeito != "redemoinho";
            int cols = escorre ? 48 : 10, lins = escorre ? 1 : 6, n = cols * lins;
            for (int i = 0; i < n; i++)
            {
                if (W.DwmRegisterThumbnail(tela, h, out var id) != 0) return;
                ids.Add(id);
            }
            W.DwmQueryThumbnailSourceSize(ids[0], out var s);
            if (s.W < 2 || s.H < 2) return;
            double ix = (icone.L + icone.R) / 2.0, iy = (icone.T + icone.B) / 2.0;
            var sorte = new Random(n); double pingo = sorte.NextDouble() * 6;
            var atraso = Enumerable.Range(0, n).Select(i =>
            {
                double x = (i % cols + .5) / cols;
                // Escorrer: cada fio tem a sua pressa, os vizinhos parecidas, como tinta numa parede.
                if (escorre) return .22 * (.5 + .28 * Math.Sin(x * 11 + pingo) + .22 * Math.Sin(x * 27 + pingo * 2)) + sorte.NextDouble() * .03;
                double dx = x - .5, dy = (i / cols + .5) / lins - .5;
                return .34 * (1 - Math.Min(1, Math.Sqrt(dx * dx + dy * dy) * 1.4)); // a borda entra primeiro na espiral
            }).ToArray();
            double janela = escorre ? .75 : .66;

            void Quadro(double t)
            {
                for (int i = 0; i < n; i++)
                {
                    int c = i % cols, l = i / cols;
                    double p = Suave(Math.Clamp((t - atraso[i]) / janela, 0, 1));
                    double x0 = de.L + (double)de.W * c / cols, x1 = de.L + (double)de.W * (c + 1) / cols;
                    double y0 = de.T + (double)de.H * l / lins, y1 = de.T + (double)de.H * (l + 1) / lins;
                    double cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, mw = (x1 - x0) / 2, mh = (y1 - y0) / 2;
                    if (escorre)
                    {
                        // A ponta de baixo desce antes, o fio afina e só então é puxado para a gota.
                        double b = Suave(Math.Min(1, p * 1.7)), a = Suave(Math.Clamp((p - .3) / .7, 0, 1)), lado = Suave(Math.Clamp((p - .38) / .62, 0, 1));
                        double topo = Lerp(y0, iy, a), fundo = Lerp(y1, iy, b); cy = (topo + fundo) / 2; mh = Math.Max(1, Math.Abs(fundo - topo) / 2);
                        cx = Lerp(cx, ix, lado); mw = Math.Max(1, mw * (1 - .72 * lado) + (p < .02 ? .5 : 0));
                    }
                    else
                    {
                        double dx = cx - ix, dy = cy - iy, gira = p * p * 3.6, raio = 1 - p, co = Math.Cos(gira), se = Math.Sin(gira);
                        cx = ix + (dx * co - dy * se * .55) * raio; cy = iy + (dy * co + dx * se * .55) * raio; mw = Math.Max(1, mw * (1 - p * .88)); mh = Math.Max(1, mh * (1 - p * .88));
                    }
                    var th2 = new W.THUMB
                    {
                        Flags = 0x1 | 0x2 | 0x4 | 0x8 | 0x10, Visivel = 1,
                        Dest = new((int)Math.Round(cx - mw), (int)Math.Round(cy - mh), (int)Math.Round(cx + mw), Math.Max((int)Math.Round(cy - mh) + 1, (int)Math.Round(cy + mh))),
                        Src = new(s.W * c / cols, s.H * l / lins, s.W * (c + 1) / cols, s.H * (l + 1) / lins),
                        Opac = (byte)(p > .8 ? 255 * (1 - p) / .2 : 255),
                    };
                    W.DwmUpdateThumbnailProperties(ids[i], ref th2);
                }
            }
            static double Lerp(double a, double b, double t) => a + (b - a) * t;

            Quadro(volta ? 1 : 0);
            W.ShowWindow(tela, 8);
            double dur = volta ? 380 : 520;
            var rel = Stopwatch.StartNew();
            int quadros = 0;
            while (true)
            {
                double t = Math.Min(1, rel.Elapsed.TotalMilliseconds / dur);
                Quadro(volta ? 1 - t : t);
                quadros++;
                W.DwmFlush();
                while (W.PeekMessage(out var m, IntPtr.Zero, 0, 0, 1)) W.DispatchMessage(ref m);
                if (t >= 1) break;
            }
            if (volta) { quaseFim(); Thread.Sleep(70); } // a cópia segura a imagem até a janela real aparecer
            if (App.Teste) Registro.Nota($"sopro {efeito} volta={volta}: {quadros} quadros em {rel.ElapsedMilliseconds} ms");
        }
        finally
        {
            foreach (var id in ids) W.DwmUnregisterThumbnail(id);
            W.DestroyWindow(tela);
        }
    }
}
