using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
namespace Nanquim;

record Dia(DateTime Data, int Codigo, double Min, double Max);
record Tempo(string Cidade, double Temp, int Codigo, bool Dia, List<Dia> Dias);

/// <summary>Previsão do Open-Meteo (sem chave). Só o nome da cidade sai do computador.</summary>
static class Clima
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(12) };
    static DateTime quando; static string cidade; static bool buscando;
    public static Tempo Agora; public static string Erro;
    public static event Action Mudou;

    public static async Task Buscar()
    {
        var c = Config.Atual.Cidade.Trim();
        if (buscando || c == "" || (c == cidade && DateTime.Now - quando < TimeSpan.FromMinutes(20))) return;
        buscando = true;
        try
        {
            // A busca fica em português nos dois idiomas: assim acha tanto Londres quanto London. Em inglês vale o nome que a pessoa escreveu.
            using var g = JsonDocument.Parse(await http.GetStringAsync($"https://geocoding-api.open-meteo.com/v1/search?count=1&language=pt&name={Uri.EscapeDataString(c)}"));
            if (!g.RootElement.TryGetProperty("results", out var rs)) { Erro = "Não achei a cidade “{0}”".Tr(c); Agora = null; cidade = c; quando = DateTime.Now; return; }
            var r = rs[0];
            string N(string p) => r.GetProperty(p).GetDouble().ToString(CultureInfo.InvariantCulture);
            using var d = JsonDocument.Parse(await http.GetStringAsync($"https://api.open-meteo.com/v1/forecast?latitude={N("latitude")}&longitude={N("longitude")}&current=temperature_2m,weather_code,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=5"));
            var a = d.RootElement.GetProperty("current"); var dd = d.RootElement.GetProperty("daily");
            var dias = Enumerable.Range(0, dd.GetProperty("time").GetArrayLength()).Select(i => new Dia(DateTime.Parse(dd.GetProperty("time")[i].GetString(), CultureInfo.InvariantCulture),
                dd.GetProperty("weather_code")[i].GetInt32(), dd.GetProperty("temperature_2m_min")[i].GetDouble(), dd.GetProperty("temperature_2m_max")[i].GetDouble())).ToList();
            Agora = new(Lingua.Ingles ? c : r.GetProperty("name").GetString(), a.GetProperty("temperature_2m").GetDouble(), a.GetProperty("weather_code").GetInt32(), a.GetProperty("is_day").GetInt32() == 1, dias);
            Erro = null; cidade = c; quando = DateTime.Now;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        { Erro = "Sem previsão agora. Tento de novo em instantes."; Registro.Nota("clima: " + e.Message); }
        finally { buscando = false; Mudou?.Invoke(); }
    }

    public static string Nome(int c) => c switch
    {
        0 => "Céu limpo".Tr(), 1 => "Quase limpo".Tr(), 2 => "Parcialmente nublado".Tr(), 3 => "Nublado".Tr(), 45 or 48 => "Neblina".Tr(), >= 51 and <= 57 => "Garoa".Tr(),
        61 or 80 => "Chuva fraca".Tr(), 63 or 81 => "Chuva".Tr(), 65 or 82 => "Chuva forte".Tr(), 66 or 67 => "Chuva gelada".Tr(), (>= 71 and <= 77) or 85 or 86 => "Neve".Tr(), >= 95 => "Trovoada".Tr(), _ => "Tempo variável".Tr()
    };
}

/// <summary>Símbolo do tempo em formas chapadas, em preto e branco.</summary>
class Ceu : FrameworkElement
{
    int codigo = 3; bool dia = true; readonly double fase = Random.Shared.NextDouble() * 9; double S => Vivo.S + fase; readonly Brush sol, nuvem;
    public Ceu(double lado, Brush sol, Brush nuvem, bool sempre = true) { Width = Height = lado; this.sol = sol; this.nuvem = nuvem; VerticalAlignment = VerticalAlignment.Center; if (sempre) Vivo.Pulsar(this, InvalidateVisual); }
    public void Ser(int c, bool d) { codigo = c; dia = d; InvalidateVisual(); }
    static readonly Geometry Nuvem = Geometry.Parse("M.22,.80 A.17,.17 0 0 1 .22,.46 A.22,.22 0 0 1 .62,.38 A.21,.21 0 0 1 .78,.80 Z");
    static readonly Geometry Lua = Geometry.Parse("M.62,.12 A.38,.38 0 1 0 .88,.62 A.32,.32 0 0 1 .62,.12 Z");
    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(ActualWidth, ActualHeight));
        bool limpo = codigo <= 1, parcial = codigo == 2, chuva = codigo is >= 51 and <= 67 or >= 80 and <= 82, raio = codigo >= 95, neve = codigo is >= 71 and <= 77 or 85 or 86;
        void Astro(double x, double y, double r)
        {
            if (!dia) { dc.PushTransform(new TransformGroup { Children = { new RotateTransform(Math.Sin(S * .9) * 9, .5, .5), new TranslateTransform(x - .5, y - .5) } }); dc.DrawGeometry(sol, null, Lua); dc.Pop(); return; }
            dc.DrawEllipse(sol, null, new(x, y), r, r);
            for (int i = 0; i < 8; i++)
            {
                dc.PushTransform(new RotateTransform(i * 45 + S * 14, x, y));
                dc.DrawRectangle(sol, null, new Rect(x - .035, y - r * (1.72 + .08 * Math.Sin(S * 2.4 + i * Math.PI)), .07, r * .42));
                dc.Pop();
            }
        }
        if (limpo) Astro(.5, .5, .25);
        else
        {
            if (parcial) Astro(.66, .34, .17);
            double sobe = chuva || raio || neve ? -.16 : 0;
            dc.PushTransform(new TranslateTransform(Math.Sin(S * .8) * .035, sobe)); dc.DrawGeometry(nuvem, null, Nuvem); dc.Pop();
            if (chuva || neve) for (int i = 0; i < 3; i++)
                {
                    double q = (S * (neve ? .45 : 1.1) + i * .37) % 1, y = .66 + q * .3; // cada gota nasce na nuvem, cai e some
                    dc.PushOpacity(Math.Min(1, Math.Min(q, 1 - q) * 5));
                    if (neve) dc.DrawEllipse(sol, null, new(.3 + i * .2 + Math.Sin(S * 2 + i) * .03, y), .045, .045);
                    else dc.DrawLine(new Pen(sol, .07), new(.33 + i * .2 - q * .05, y - .02), new(.29 + i * .2 - q * .05, y + .1));
                    dc.Pop();
                }
            if (raio) dc.PushOpacity(S % 2.6 is < .12 or (> .22 and < .8) ? 1 : .3);
            if (raio) dc.DrawGeometry(sol, null, Geometry.Parse("M.55,.55 L.36,.80 L.49,.80 L.42,1 L.68,.72 L.54,.72 L.62,.55 Z"));
            if (raio) dc.Pop();
        }
        dc.Pop();
    }
}
