using System.Diagnostics;
using System.Diagnostics.Tracing;
namespace Nanquim;

/// <summary>Só nos testes: anota quanta memória há em uso e quais tipos mais criam lixo.</summary>
sealed class Memoria : EventListener
{
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> tipos = new();
    static Memoria eu; static long antes; static readonly Stopwatch rel = Stopwatch.StartNew(); static double ultimo;
    public static void Ligar() => eu ??= new();
    protected override void OnEventSourceCreated(EventSource f) { if (f.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(f, EventLevel.Verbose, (EventKeywords)1); }
    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        // O .NET avisa a cada ~100 KB criados, com o tipo que passou da conta.
        if (e.EventName?.StartsWith("GCAllocationTick") == true && e.PayloadNames.IndexOf("TypeName") is >= 0 and var i)
            tipos.AddOrUpdate((string)e.Payload[i], 100, (_, v) => v + 100);
    }
    static readonly List<double> vaos = []; static TimeSpan quadro;
    /// <summary>Mede o intervalo entre os quadros da interface. Força o desenho contínuo, então o processador lido junto não vale.</summary>
    public static void Quadros() => System.Windows.Media.CompositionTarget.Rendering += (_, e) =>
    { var t = ((System.Windows.Media.RenderingEventArgs)e).RenderingTime; if (t == quadro) return; if (quadro != TimeSpan.Zero) vaos.Add((t - quadro).TotalMilliseconds); quadro = t; };
    public static void Anotar(string onde)
    {
        using var p = Process.GetCurrentProcess(); var g = GC.GetGCMemoryInfo(); long t = GC.GetTotalAllocatedBytes(); double s = rel.Elapsed.TotalSeconds; const double M = 1048576;
        Registro.Nota($"memória {onde}: privada {p.PrivateMemorySize64 / M:0} MB, em uso {p.WorkingSet64 / M:0} MB; .NET vivo {GC.GetTotalMemory(false) / M:0} reservado {g.TotalCommittedBytes / M:0} MB; lixo {(t - antes) / M / Math.Max(.1, s - ultimo):0.0} MB/s; limpezas {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}");
        if (!tipos.IsEmpty) Registro.Nota("  cria mais (KB): " + string.Join(", ", tipos.OrderByDescending(x => x.Value).Take(8).Select(x => $"{x.Key} {x.Value}")));
        if (vaos.Count > 0) { vaos.Sort(); Registro.Nota($"  quadros: {vaos.Count}, meio {vaos[vaos.Count / 2]:0} ms, 95% até {vaos[vaos.Count * 95 / 100]:0} ms, pior {vaos[^1]:0} ms"); vaos.Clear(); }
        tipos.Clear(); antes = t; ultimo = s;
    }
}
