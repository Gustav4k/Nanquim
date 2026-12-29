using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Vortice.Direct3D11;
using Vortice.DXGI;
namespace Nanquim;

/// <summary>
/// A área de trabalho: a tinta numa janela presa ao fundo de tudo, na sua própria thread. O clique atravessa.
/// Mouse, janelas e som mexem na água; ela sempre volta ao desenho do dia.
/// </summary>
static class Mar
{
    static readonly ConcurrentQueue<Fluido.Gota> fila = new();
    static readonly W.WndProc proc = Processo;
    static Thread fio; static int registrada; static volatile bool fechar, pausa; static volatile int semente, renascer; static volatile byte[] letras; static volatile bool mudouLetras, poe;
    static double prop = 16 / 9.0; static int lw, lh;
    /// <summary>Lida a cada quadro; quem escreve é a gota.</summary>
    public static Fluido.Vidro Vidro; public static volatile bool Pincel; public static volatile int Modo;
    /// <summary>Quanto a água obedece: 0 não reage a nada.</summary>
    static volatile float genio = 1; public static string Genio { set => genio = value switch { "calma" => 0, "tempestade" => 2.2f, _ => 1 }; }
    public static bool Aberto => fio is { IsAlive: true };
    /// <summary>Lado por onde a tinta entra: 1 direita, -1 esquerda. As letras ficam do outro.</summary>
    public static int LadoDe(int s) { var r = new Random(s); r.Next(1000); r.Next(1000); return r.Next(2) * 2 - 1; }

    public static void Abrir(int s, int modo, int x = 0)
    {
        Modo = modo; int w = W.GetSystemMetrics(0), h = W.GetSystemMetrics(1);
        if (Aberto && (w, h) == (lw, lh)) { if (s != semente) { semente = s; renascer = 1; } return; }
        Fechar();
        (semente, fechar, pausa, lw, lh, prop) = (s, false, false, w, h, (double)w / h);
        fio = new Thread(() =>
        {
            // Trocar o driver de vídeo ou dormir derruba o aparelho: recomeça algumas vezes antes de desistir.
            for (int i = 0; i < 4 && !fechar; i++)
            {
                var durou = Stopwatch.StartNew(); poe = true; // as letras voltam junto
                try { Rodar(x, w, h); return; } catch (Exception e) { Registro.Erro("tinta", e); if (durou.Elapsed.TotalMinutes > 1) i = -1; Thread.Sleep(1500); }
            }
        }) { IsBackground = true, Name = "tinta" };
        fio.SetApartmentState(ApartmentState.MTA); fio.Start();
    }
    public static void Fechar() { fechar = true; fio?.Join(2000); fio = null; }
    public static void Pausar(bool sim) => pausa = sim;
    /// <summary>Letras novas. Com derreter, as velhas se desfazem na água antes.</summary>
    public static void Escrever(byte[] m, bool derreter) { letras = m; if (derreter) mudouLetras = true; else if (!mudouLetras) poe = true; }

    /// <summary>Empurra a água num ponto da tela. Velocidade em alturas de tela por segundo.</summary>
    public static void Mexer(double px, double py, double vx, double vy, double r, double tinta = 0, double tom = 1)
    { if (Aberto && !pausa && fila.Count < 200 && (genio > 0 || tinta > 0)) fila.Enqueue(new((Fluido.Fora + px / lw * (1 - 2 * Fluido.Fora)) * prop, Fluido.Fora + py / lh * (1 - 2 * Fluido.Fora), vx * genio, vy * genio, r, tinta, tom)); }

    /// <summary>Uma gota cai: um pingo de tinta e um anel de redemoinhos.</summary>
    public static void Pingar(double px, double py, double forca = 1)
    {
        if (genio == 0) return;
        double g = Random.Shared.NextDouble() * 6;
        for (int i = 0; i < 5; i++) { double a = g + i * Math.Tau / 5; Mexer(px + Math.Cos(a) * lh * .035, py + Math.Sin(a) * lh * .035, Math.Cos(a + .7) * .9 * forca, Math.Sin(a + .7) * .9 * forca, .03 * forca); }
        Mexer(px, py, 0, 0, .035 * forca, .9); Mexer(px, py, 0, 0, .016 * forca, .9, 0);
    }

    /// <summary>Uma janela andou: a água sai da frente dela.</summary>
    public static void Janela(RECT de, RECT para)
    {
        double dx = para.L + para.R - de.L - de.R, dy = para.T + para.B - de.T - de.B, d = Math.Sqrt(dx * dx + dy * dy) / 2;
        if (d < 2 || d > lh * .5) return;
        double k = 1.4 / Math.Max(d, 30), vx = dx * k, vy = dy * k; // direção com força limitada
        for (int i = 0; i < 3; i++) Mexer(dx == 0 ? (para.L + para.R) / 2.0 : dx > 0 ? para.R : para.L, para.T + para.H * (.2 + .3 * i), vx * .5, vy * .2, .07);
        for (int i = 0; i < 3; i++) Mexer(para.L + para.W * (.2 + .3 * i), dy == 0 ? (para.T + para.B) / 2.0 : dy > 0 ? para.B : para.T, vx * .2, vy * .5, .07);
    }

    /// <summary>Janela que nasce empurra a água para fora; a que some a puxa para dentro.</summary>
    public static void Onda(RECT r, double forca)
    {
        for (int i = 0; i < 12; i++)
        {
            double a = i * Math.Tau / 12, cx = Math.Cos(a), cy = Math.Sin(a), k = 1 / Math.Max(Math.Abs(cx), Math.Abs(cy));
            Mexer((r.L + r.R) / 2.0 + cx * k * r.W / 2, (r.T + r.B) / 2.0 + cy * k * r.H / 2, cx * forca, cy * forca, .06);
        }
    }

    static IntPtr Processo(IntPtr h, uint m, IntPtr w, IntPtr l)
    {
        if (m == 0x46) { var p = Marshal.PtrToStructure<W.WINDOWPOS>(l); if ((p.Flags & 4) == 0) { p.Depois = 1; Marshal.StructureToPtr(p, l, false); } }
        return W.DefWindowProcW(h, m, w, l);
    }

    static void Rodar(int x, int w, int h)
    {
        if (Interlocked.Exchange(ref registrada, 1) == 0) { var c = new W.WNDCLASS { Proc = Marshal.GetFunctionPointerForDelegate(proc), Nome = "NanquimTinta" }; W.RegisterClassW(ref c); }
        // Dono = área de trabalho: Win+D não a esconde. NonRudeHWND: o Explorer não a confunde com um jogo em tela cheia.
        var j = W.CreateWindowExW(0x80000 | 0x80 | 0x20 | 0x08000000, "NanquimTinta", "Fundo do Nanquim", 0x80000000, x, 0, w, h, W.FindWindow("Progman", null), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (j == IntPtr.Zero) throw new InvalidOperationException("sem janela");
        try
        {
            W.SetLayeredWindowAttributes(j, 0, 0, 2); int vista = 0; W.SetPropW(j, "NonRudeHWND", 1);
            using var f = new Fluido(w, h); using var som = new Pico();
            using var dx = f.Dev.QueryInterface<IDXGIDevice>(); using var placa = dx.GetAdapter(); using var fab = placa.GetParent<IDXGIFactory2>();
            using var tela = fab.CreateSwapChainForHwnd(f.Dev, j, new SwapChainDescription1 { Width = (uint)w, Height = (uint)h, Format = Format.B8G8R8A8_UNorm, SampleDescription = new(1, 0), BufferUsage = Usage.RenderTargetOutput, BufferCount = 2, SwapEffect = SwapEffect.FlipDiscard, AlphaMode = AlphaMode.Ignore });
            var g = new List<Fluido.Gota>(); var sorte = new Random();
            void Quadro(uint espera)
            {
                using (var t = tela.GetBuffer<ID3D11Texture2D>(0)) using (var a = f.Dev.CreateRenderTargetView(t)) f.Pintar(a, w, h);
                var r = tela.Present(espera, PresentFlags.None); if (r.Failure) r.CheckError();
                if (r.Code != 0) Thread.Sleep(150); // tela apagada ou bloqueada
            }
            int hz = Math.Max(60, W.Frequencia()); f.Modo = Fluido.Modos.De(Modo); f.Escala = (float)T.Dpi; f.Semear(semente); f.Vento = 0;
            Quadro(0); W.ShowWindow(j, 8); W.SetWindowPos(j, 1, 0, 0, 0, 0, 0x13);
            double nasce = 0, secando = 0, sobra = 0, calma = 0; bool nascendo = true, botao = false; float media = 0; W.GetCursorPos(out var antes);
            var rel = Stopwatch.StartNew(); double tq = 0; long quadros = 0;
            while (!fechar)
            {
                while (W.PeekMessage(out var m, IntPtr.Zero, 0, 0, 1)) W.DispatchMessage(ref m);
                if (pausa) { Thread.Sleep(120); tq = rel.Elapsed.TotalSeconds; W.GetCursorPos(out antes); fila.Clear(); continue; }
                double agora = rel.Elapsed.TotalSeconds, dt = Math.Clamp(agora - tq, 1 / 500.0, 1 / 25.0); tq = agora;
                if (vista < 255) W.SetLayeredWindowAttributes(j, 0, (byte)(vista = Math.Min(255, vista + (int)Math.Ceiling(dt * 420))), 2);
                f.Modo = f.Modo.Rumo(Fluido.Modos.De(Modo), (float)Math.Min(1, dt * 2.6)); f.Lente = Vidro;
                if (poe) { poe = false; if (letras is { } l0 && l0.Length == w * h * 2) f.Letras(l0); }
                if (mudouLetras) { if ((f.ComLetras -= (float)dt * 2.6f) <= 0) { f.ComLetras = 0; mudouLetras = false; if (letras is { } l && l.Length == w * h * 2) f.Letras(l); } }
                else if (nasce > 1.2 || !nascendo) f.ComLetras = Math.Min(1, f.ComLetras + (float)dt * 1.5f);

                g.Clear();
                if (renascer == 1) { renascer = 0; f.Limpar(); f.Volta = 2.2f; secando = 1.6; nascendo = false; }
                if (secando > 0 && (secando -= dt) <= 0) { f.Semear(semente); f.Volta = 0; f.Vento = 0; nasce = sobra = 0; nascendo = true; }
                if (nascendo)
                {
                    // Passo fixo: o mesmo dia dá o mesmo desenho em qualquer monitor.
                    for (sobra += dt; sobra >= 1 / 60.0 && nascendo; sobra -= 1 / 60.0, nasce += 1 / 60.0)
                    {
                        g.Clear(); f.Nascer(g, nasce); f.Passo(1 / 60f, g);
                        if (nasce >= Fluido.Nascimento) { nascendo = false; f.Fixar(); f.Volta = .22f; f.Vento = .012f; }
                    }
                    fila.Clear(); W.GetCursorPos(out antes);
                }
                else
                {
                    W.GetCursorPos(out var p); double mx = p.X - antes.X, my = p.Y - antes.Y, passo = Math.Sqrt(mx * mx + my * my) / h;
                    if (passo > .0015 && Pincel)
                    {
                        double n = Math.Clamp(Math.Ceiling(passo / .006), 1, 24); // pingos juntos o bastante para virar um traço
                        for (int i = 0; i < n; i++) Mexer(antes.X + mx * (i + .5) / n, antes.Y + my * (i + .5) / n, 0, 0, .011, .9);
                    }
                    if (passo > .0015 && genio > 0)
                    {
                        double vel = Math.Min(2.2, passo / dt) * .13, n = passo * h, partes = Math.Clamp(Math.Ceiling(passo / .04), 1, 6);
                        for (int i = 0; i < partes; i++) Mexer(antes.X + mx * (i + .5) / partes, antes.Y + my * (i + .5) / partes, mx / n * vel, my / n * vel, .045);
                    }
                    antes = p;
                    bool b = (W.GetAsyncKeyState(1) & 0x8000) != 0;
                    if (b && !botao && W.Classe(W.GetForegroundWindow()) is "Progman" or "WorkerW") Pingar(p.X, p.Y);
                    botao = b;
                    if (genio > 1 && sorte.NextDouble() < dt * .8) { double a = sorte.NextDouble() * Math.Tau; Mexer(sorte.NextDouble() * w, sorte.NextDouble() * h, Math.Cos(a) * .5, Math.Sin(a) * .5, .14); } // rajada
                    if (genio > 0 && som.Ler(agora) is var pico && pico > 0)
                    {
                        if (pico > media * 1.25f + .04f) { double a = sorte.NextDouble() * Math.Tau, k = Math.Min(1.1, (pico - media) * 3.2); Mexer(sorte.NextDouble() * w, sorte.NextDouble() * h, Math.Cos(a) * k, Math.Sin(a) * k, .09); }
                        media += (pico - media) * (float)Math.Min(1, dt * 6);
                    }
                    while (g.Count < Fluido.MaxGotas && fila.TryDequeue(out var q)) g.Add(q);
                    calma = g.Count > 0 ? 0 : calma + dt; if (secando <= 0) f.Vento = genio > 1 ? .05f : .012f;
                    f.Passo((float)dt, g);
                }
                // Mexeu, 60 quadros. Só a brisa, 30: ninguém vê a diferença e a placa descansa.
                Quadro((uint)Math.Max(1, hz / (calma > 3 ? 30 : 60))); quadros++;
            }
            if (App.Teste) Registro.Nota($"tinta: {quadros} quadros em {rel.Elapsed.TotalSeconds:0} s");
        }
        finally { W.DestroyWindow(j); }
    }
}
