using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
namespace Nanquim;

record AppRef(string Nome, string Id, string Exe);

class Config
{
    public string Tema { get; set; } = "noite";
    public string Letra { get; set; } = "bloco"; // bloco | linha | pontos | livro
    public List<string> Escritos { get; set; } = ["hora", "data", "tempo", "mes", "musica", "nota"];
    public int Desenho { get; set; } // quantas vezes pediram outro desenho
    public bool TintaCalma { get; set; }
    public bool DocaFixa { get; set; }
    public bool TrocarPapel { get; set; } = true;
    public bool EsconderIcones { get; set; } = true;
    public bool Bordas { get; set; } = true;
    public string Efeito { get; set; } = "escorrer"; // escorrer | redemoinho | windows
    public bool IconesPB { get; set; } = true;
    public string Cidade { get; set; } = "Brasília";
    public string Nota { get; set; } = "";
    public string AdiadaVersao { get; set; } = ""; public DateTime AdiadaAte { get; set; }
    public int BuildAvisada { get; set; } // versão do Windows em que já avisamos que falta testar
    public List<AppRef> Fixados { get; set; }
    public List<string> Ordem { get; set; } = []; // lugar de cada app na barra, fixado ou não
    public Dictionary<string, int> Usos { get; set; } = [];

    public static readonly string Pasta = Environment.GetEnvironmentVariable("NANQUIM_DADOS")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NanquimDados");
    static string Arquivo => Path.Combine(Pasta, "config.json");
    static readonly JsonSerializerOptions Op = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    public static Config Atual = new();

    public static void Carregar()
    {
        Directory.CreateDirectory(Pasta);
        if (!File.Exists(Arquivo)) return;
        try { Atual = JsonSerializer.Deserialize<Config>(File.ReadAllText(Arquivo)) ?? new(); if (Atual.Efeito is "funil" or "pecas") Atual.Efeito = "escorrer"; Atual.Tema = Nanquim.Tema.Por(Atual.Tema).Id; } // nomes da 1.x
        catch (JsonException) { File.Copy(Arquivo, Arquivo + ".quebrado", true); }
    }

    public static void Salvar()
    {
        // Antivírus ou cópia de segurança podem segurar o arquivo por um instante: a mudança pedida vale assim mesmo e é salva na próxima vez.
        try { Gravar(Arquivo, JsonSerializer.Serialize(Atual, Op)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Registro.Erro("salvar", e); }
    }

    public static void Gravar(string arq, string texto)
    {
        File.WriteAllText(arq + ".tmp", texto);
        File.Move(arq + ".tmp", arq, true); // troca inteira: queda de luz não deixa arquivo pela metade
    }
}

static class Registro
{
    static readonly string Arq = Path.Combine(Config.Pasta, "nanquim.log");
    static readonly object Trava = new();
    public static void Erro(string onde, Exception e) => Nota($"{onde}: {e.GetType().Name}: {e.Message} {e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}");
    public static void Nota(string s)
    {
        lock (Trava)
            try
            {
                if (File.Exists(Arq) && new FileInfo(Arq).Length > 512_000) File.Delete(Arq);
                File.AppendAllText(Arq, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {s}\n");
            }
            catch (IOException) { }
    }
}
