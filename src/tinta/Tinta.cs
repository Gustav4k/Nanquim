using System.IO;
using System.Runtime.InteropServices;
using Vortice.D3DCompiler;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Vortice.Mathematics;
namespace Nanquim;

/// <summary>O fluido, na placa de vídeo. Quem desenha na tela é Mar; aqui só há contas, e dá para usar sem janela.</summary>
sealed class Fluido : IDisposable
{
    [StructLayout(LayoutKind.Sequential)] struct Dados { public float Sx, Sy, Cx, Cy, Dt, Prop, Tempo, Giro, Volta, Vento; public int N; public float _c, Ox, Oy, Letras, Perda; public float VX, VY, VMx, VMy, VR, VBx, VBy, VF; public Modos M; public float Bx, Ba, Bl, _d; }
    /// <summary>Pesos das quatro matérias.</summary>
    [StructLayout(LayoutKind.Sequential)] public struct Modos
    {
        public float Noite, Papel, Fumaca, Mercurio;
        public static Modos De(int i) => new() { Noite = i == 0 ? 1 : 0, Papel = i == 1 ? 1 : 0, Fumaca = i == 2 ? 1 : 0, Mercurio = i == 3 ? 1 : 0 };
        public Modos Rumo(Modos m, float k) => new() { Noite = Noite + (m.Noite - Noite) * k, Papel = Papel + (m.Papel - Papel) * k, Fumaca = Fumaca + (m.Fumaca - Fumaca) * k, Mercurio = Mercurio + (m.Mercurio - Mercurio) * k };
    }
    /// <summary>A gota de vidro, em pontos da tela.</summary>
    [StructLayout(LayoutKind.Sequential)] public struct Vidro { public float X, Y, Mx, My, R, Bx, By, Forca, Ox, Oa; }
    /// <summary>Um empurrão. Posição e raio em alturas de tela; tinta é quanto cobre (0 só mexe, acima de 1 é um disco) e valor é o tom que deixa.</summary>
    [StructLayout(LayoutKind.Sequential)] public struct Gota { public float X, Y, Vx, Vy, R, Tinta, Valor, _b; public Gota(double x, double y, double vx, double vy, double r, double tinta = 0, double valor = 1) { Valor = (float)valor; X = (float)x; Y = (float)y; Vx = (float)vx; Vy = (float)vy; R = (float)r; Tinta = (float)tinta; } }
    public const int MaxGotas = 32;
    public const double Fora = .08; // igual ao do sombreador
    sealed class Tex(ID3D11Texture2D t, ID3D11ShaderResourceView l, ID3D11UnorderedAccessView e) : IDisposable { public readonly ID3D11Texture2D T = t; public readonly ID3D11ShaderResourceView L = l; public readonly ID3D11UnorderedAccessView E = e; public void Dispose() { E?.Dispose(); L.Dispose(); T.Dispose(); } }

    public readonly ID3D11Device Dev; public readonly ID3D11DeviceContext Ctx;
    readonly int w, h, sw, sh, cw, ch; readonly List<IDisposable> meus = [];
    readonly Dictionary<string, ID3D11ComputeShader> contas = []; readonly ID3D11VertexShader vs; readonly ID3D11PixelShader ps;
    readonly ID3D11Buffer dados, gotas; readonly ID3D11ShaderResourceView gotasL; readonly ID3D11SamplerState amostra;
    Tex v0, v1, p0, p1, c0, c1; readonly Tex div, giro, bas; Tex letras;
    Random sorte; float ox, oy;
    public double Tempo; public float Volta, Vento = .05f, ComLetras; public Modos Modo = Modos.De(0); public Vidro Lente; public int Lado { get; private set; } public float Escala = 1;

    T Meu<T>(T x) where T : IDisposable { meus.Add(x); return x; }
    public Fluido(int w, int h)
    {
        (this.w, this.h) = (w, h); sh = 320; sw = (int)Math.Round(sh * (double)w / h / 8) * 8;
        D3D11.D3D11CreateDevice(null, DriverType.Hardware, DeviceCreationFlags.BgraSupport, [FeatureLevel.Level_11_0], out Dev, out Ctx).CheckError();
        Meu(Dev); Meu(Ctx);
        using var fonte = new StreamReader(typeof(Fluido).Assembly.GetManifestResourceStream("tinta.hlsl")); var hlsl = fonte.ReadToEnd();
        ReadOnlyMemory<byte> Comp(string f, string alvo) => Compiler.Compile(hlsl, f, "tinta.hlsl", alvo, ShaderFlags.OptimizationLevel3);
        foreach (var f in new[] { "LevarVel", "Girar", "Enrolar", "Divergir", "Pressao", "Projetar", "LevarCor" }) contas[f] = Meu(Dev.CreateComputeShader(Comp(f, "cs_5_0").Span));
        vs = Meu(Dev.CreateVertexShader(Comp("Vertice", "vs_5_0").Span)); ps = Meu(Dev.CreatePixelShader(Comp("Pintar", "ps_5_0").Span));
        dados = Meu(Dev.CreateBuffer(new BufferDescription((uint)Marshal.SizeOf<Dados>(), BindFlags.ConstantBuffer)));
        gotas = Meu(Dev.CreateBuffer(new BufferDescription(32 * MaxGotas, BindFlags.ShaderResource, ResourceUsage.Default, CpuAccessFlags.None, ResourceOptionFlags.BufferStructured, 32)));
        gotasL = Meu(Dev.CreateShaderResourceView(gotas));
        amostra = Meu(Dev.CreateSamplerState(new SamplerDescription(Filter.MinMagMipLinear, TextureAddressMode.Clamp)));
        Tex N(int a, int b, Format f) { var t = Dev.CreateTexture2D(new Texture2DDescription(f, (uint)a, (uint)b, 1, 1, BindFlags.ShaderResource | BindFlags.UnorderedAccess)); return new(t, Dev.CreateShaderResourceView(t), Dev.CreateUnorderedAccessView(t)); }
        v0 = N(sw, sh, Format.R16G16_Float); v1 = N(sw, sh, Format.R16G16_Float); p0 = N(sw, sh, Format.R16_Float); p1 = N(sw, sh, Format.R16_Float); div = N(sw, sh, Format.R16_Float); giro = N(sw, sh, Format.R16_Float);
        (cw, ch) = ((int)(w * 1.19), (int)(h * 1.19)); c0 = N(cw, ch, Format.R16_Float); c1 = N(cw, ch, Format.R16_Float); bas = N(cw, ch, Format.R16_Float);
        Letras(new byte[w * h * 2]);
    }

    /// <summary>A máscara do que está escrito: dois bytes por ponto da tela, a letra e o respiro em volta dela.</summary>
    public unsafe void Letras(byte[] m)
    {
        letras?.Dispose();
        fixed (byte* p = m) { var t = Dev.CreateTexture2D(new Texture2DDescription(Format.R8G8_UNorm, (uint)w, (uint)h, 1, 1, BindFlags.ShaderResource), [new SubresourceData((IntPtr)p, (uint)w * 2)]); letras = new(t, Dev.CreateShaderResourceView(t), null); }
    }

    void Conta(string f, Tex sai, uint casa, ID3D11ShaderResourceView v, ID3D11ShaderResourceView a, ID3D11ShaderResourceView b, int lw, int lh)
    {
        Ctx.CSSetShader(contas[f]);
        Ctx.CSSetShaderResource(0, v); Ctx.CSSetShaderResource(1, a); Ctx.CSSetShaderResource(2, b);
        Ctx.CSSetUnorderedAccessView(casa, sai.E);
        Ctx.Dispatch((uint)(lw + 7) / 8, (uint)(lh + 7) / 8, 1);
        Ctx.CSSetUnorderedAccessView(casa, null);
        Ctx.CSSetShaderResource(0, null); Ctx.CSSetShaderResource(1, null); Ctx.CSSetShaderResource(2, null);
    }

    void Mandar(float dt, int n) { var d = new Dados { Sx = sw, Sy = sh, Cx = cw, Cy = ch, Dt = dt, Prop = (float)w / h, Tempo = (float)(Tempo % 3600), Giro = .12f, Volta = Volta, Vento = Vento, N = n, Ox = ox, Oy = oy, Letras = ComLetras, Perda = .55f, VX = Lente.X, VY = Lente.Y, VMx = Math.Max(1, Lente.Mx), VMy = Math.Max(1, Lente.My), VR = Lente.R, VBx = Lente.Bx, VBy = Lente.By, VF = Lente.Forca, M = Modo, Bx = Lente.Ox, Ba = Lente.Oa, Bl = 44 * Escala }; Ctx.UpdateSubresource(d, dados); }

    public void Passo(float dt, List<Gota> g)
    {
        Tempo += dt; int n = Math.Min(g.Count, MaxGotas);
        if (n > 0) { var a = new Gota[MaxGotas]; g.CopyTo(0, a, 0, n); Ctx.UpdateSubresource(a, gotas); }
        Mandar(dt, n);
        Ctx.CSSetConstantBuffer(0, dados); Ctx.CSSetSampler(0, amostra); Ctx.CSSetShaderResource(4, gotasL);
        Conta("LevarVel", v1, 0, v0.L, null, null, sw, sh); (v0, v1) = (v1, v0);
        Conta("Girar", giro, 1, v0.L, null, null, sw, sh);
        Conta("Enrolar", v1, 0, v0.L, giro.L, null, sw, sh); (v0, v1) = (v1, v0);
        Conta("Divergir", div, 1, v0.L, null, null, sw, sh);
        for (int i = 0; i < 32; i++) { Conta("Pressao", p1, 1, null, p0.L, div.L, sw, sh); (p0, p1) = (p1, p0); }
        Conta("Projetar", v1, 0, v0.L, p0.L, null, sw, sh); (v0, v1) = (v1, v0);
        Conta("LevarCor", c1, 1, v0.L, c0.L, bas.L, cw, ch); (c0, c1) = (c1, c0);
    }

    /// <summary>O desenho de agora passa a ser aquele para onde a tinta volta.</summary>
    public void Fixar() => Ctx.CopyResource(bas.T, c0.T);

    /// <summary>A água passa a voltar para o vazio.</summary>
    public void Limpar() => Ctx.ClearUnorderedAccessView(bas.E, new Color4(0, 0, 0, 0));

    public void Pintar(ID3D11RenderTargetView alvo, int aw, int ah)
    {
        Mandar(0, 0);
        Ctx.OMSetRenderTargets(alvo); Ctx.RSSetViewport(0, 0, aw, ah); Ctx.IASetInputLayout(null); Ctx.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        Ctx.VSSetShader(vs); Ctx.PSSetShader(ps); Ctx.PSSetConstantBuffer(0, dados); Ctx.PSSetSampler(0, amostra); Ctx.PSSetShaderResource(0, v0.L); Ctx.PSSetShaderResource(1, c0.L); Ctx.PSSetShaderResource(3, letras.L);
        Ctx.Draw(3, 0);
        Ctx.PSSetShaderResource(0, null); Ctx.PSSetShaderResource(1, null); Ctx.PSSetShaderResource(3, null); Ctx.OMSetRenderTargets((ID3D11RenderTargetView)null);
    }

    /// <summary>A imagem de agora, em BGRA, sem precisar de janela.</summary>
    public byte[] Foto()
    {
        using var t = Dev.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)w, (uint)h, 1, 1, BindFlags.RenderTarget)); using var a = Dev.CreateRenderTargetView(t);
        Pintar(a, w, h);
        using var c = Dev.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)w, (uint)h, 1, 1, BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));
        Ctx.CopyResource(c, t);
        var m = Ctx.Map(c, 0, MapMode.Read); var r = new byte[w * h * 4];
        for (int y = 0; y < h; y++) Marshal.Copy(m.DataPointer + y * (int)m.RowPitch, r, y * w * 4, w * 4);
        Ctx.Unmap(c, 0);
        return r;
    }

    // ---------- O desenho do dia ----------
    record Jato(double X, double Y, double Ang, double Curva, double Forca, double R, double De, double Ate, double Listras, double Fase, double Tinta = .55);
    record Pingo(double De, double Ate, Func<double, Gota> Onde); // o caminho, de 0 a 1
    public static readonly (string id, string nome)[] Tracos = [("correnteza", "Correnteza"), ("aneis", "Anéis"), ("cascata", "Cascata"), ("redemoinho", "Redemoinho")];
    List<Jato> jatos; List<Pingo> pingos;
    public const double Nascimento = 6;
    /// <summary>Jatos que florescem ao abrir, alternando claro e escuro: as camadas se dobram umas nas outras. A mesma semente dá sempre o mesmo desenho.</summary>
    public void Semear(int semente)
    {
        sorte = new(semente); ox = sorte.Next(1000); oy = sorte.Next(1000); Tempo = 0;
        double prop = (double)w / h; jatos = []; pingos = [];
        double S(double a, double b) => a + sorte.NextDouble() * (b - a);
        int lado = Lado = sorte.Next(2) * 2 - 1, n = sorte.Next(2, 4);
        double Do(double x) => (lado > 0 ? 1 - x : x) * prop; // distância da borda por onde a tinta entra
        switch (semente >> 28)
        {
            case 1: // anéis: tinta e água pingadas no mesmo ponto, como no suminagashi, e um pente que passa no fim
                for (int i = 0; i < n + 1; i++) { double x = Do(S(.10, .46)), y = (i + S(.2, .8)) / (n + 1), r = S(.18, .36); int m = sorte.Next(7, 13); pingos.Add(new(i * .4, i * .4 + 2.4, k => new(x, y, 0, 0, r * (1 - k * .95), 4, (int)(k * m) % 2 == 0 ? 1 : 0))); }
                for (int i = 0; i < 3; i++) jatos.Add(new(Do(S(.08, .5)), i % 2, i % 2 == 0 ? Math.PI / 2 : -Math.PI / 2, S(-.5, .5), S(.9, 1.4), S(.05, .09), 3.9, 4.8, 0, 0, 0));
                return;
            case 2: // cascata: fios que escorrem do alto, cada um com o seu fôlego
                for (int i = 0; i < 17; i++) { double x = Do(.02 + i * .032 + S(-.012, .012)), ate = S(.35, 1.0), r = S(.003, .017), o = S(0, 6), de = S(0, 1.5); pingos.Add(new(de, de + S(2.6, 3.8), k => new(x + Math.Sin(k * 5 + o) * .012, ate * k, Math.Cos(k * 9 + o) * .012, .035, r * (1 + 1.1 * k * k), 4))); }
                return;
            case 3: // redemoinho: braços que se enrolam até o centro
                double cx = Do(S(.24, .32)), cy = S(.44, .56), g = S(0, 6), voltas = S(1.2, 1.9) * (sorte.Next(2) * 2 - 1); int b = sorte.Next(2, 5);
                for (int i = 0; i < b; i++) { double a0 = g + i * Math.Tau / b, r = S(.022, .05); pingos.Add(new(0, 4.4, q => { double k = 1 - Math.Sqrt(1 - q), a = a0 + k * voltas * Math.Tau, d = .52 * (1 - k) + .01, v = Math.Sign(voltas) * .03; return new(cx + Math.Cos(a) * d, cy + Math.Sin(a) * d, -Math.Sin(a) * v, Math.Cos(a) * v, r * (1 - k * .8), 4); })); }
                return;
        }
        for (int i = 0; i < n; i++)
        {
            double y = (i + S(.25, .75)) / n;
            jatos.Add(new((lado > 0 ? .97 : .03) * prop, y, (lado > 0 ? Math.PI : 0) + S(-.35, .35) + (y - .5) * lado * .8, S(-.9, .9), S(1.0, 1.7), S(.07, .15), i * .5, i * .5 + S(1.8, 3.0), S(9, 17), S(0, 6)));
        }
        jatos.Add(new(S(.3, .7) * prop, lado > 0 ? .98 : .02, lado > 0 ? -Math.PI / 2 : Math.PI / 2, S(-.8, .8), S(.8, 1.2), S(.05, .09), 1.0, 2.6, S(9, 14), 0));
    }
    public void Nascer(List<Gota> g, double t)
    {
        foreach (var p in pingos) if (t >= p.De && t < p.Ate) g.Add(p.Onde((t - p.De) / (p.Ate - p.De)));
        foreach (var j in jatos) if (t >= j.De && t < j.Ate)
        {
            double k = (t - j.De) / (j.Ate - j.De), a = j.Ang + j.Curva * Math.Sin(k * 3), f = j.Forca * .10 * (1 - k * .6), onda = .5 + .5 * Math.Sin(t * j.Listras + j.Fase);
            g.Add(new(j.X, j.Y, Math.Cos(a) * f, Math.Sin(a) * f, j.R, j.Tinta * Math.Min(1, (1 - k) * 4), onda * onda * (3 - 2 * onda)));
        }
    }

    public void Dispose() { foreach (var t in new[] { v0, v1, p0, p1, c0, c1, div, giro, bas, letras }) t.Dispose(); meus.Reverse(); foreach (var m in meus) m.Dispose(); }

    /// <summary>Faz o desenho inteiro de uma vez, sem mostrar.</summary>
    public void Pronto(int semente)
    {
        Semear(semente); var g = new List<Gota>();
        for (int i = 0; i < Nascimento * 60; i++) { g.Clear(); Nascer(g, i / 60.0); Passo(1 / 60f, g); }
        Fixar();
    }
}
