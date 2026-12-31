using System.Globalization;
namespace Nanquim;

/// <summary>O app é escrito em português; em inglês, cada texto passa por este dicionário. testes/lingua.py acusa o que faltar.</summary>
static class Lingua
{
    public static bool Ingles => Config.Atual.Idioma switch { "en" => true, "pt" => false, _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "pt" };
    /// <summary>Datas e números no idioma do app, com o jeito do país da pessoa quando ele é do mesmo idioma.</summary>
    public static CultureInfo Cultura => CultureInfo.CurrentCulture.TwoLetterISOLanguageName == (Ingles ? "en" : "pt") ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(Ingles ? "en-US" : "pt-BR");
    public static string Tr(this string s) => Ingles && En.TryGetValue(s, out var e) ? e : s;
    public static string Tr(this string s, params object[] v) => string.Format(Cultura, s.Tr(), v);

    static readonly Dictionary<string, string> En = new()
    {
        // Barra
        ["Abrir apps"] = "Open apps", ["Apps e busca (Alt+Espaço)"] = "Apps and search (Alt+Space)", ["Apps e busca"] = "Apps and search",
        ["Apps escondidos"] = "Hidden apps", ["Apps que rodam escondidos, perto do relógio"] = "Apps running in the background, next to the clock",
        ["Agora"] = "Now", ["Música, rede, avisos e calendário. Role para mudar o volume."] = "Music, network, notifications and calendar. Scroll to change the volume.",
        ["Teclado"] = "Keyboard", ["Teclado: "] = "Keyboard: ", [". Win+Espaço troca."] = ". Win+Space switches.", ["{0}, teclado {1}"] = "{0}, {1} keyboard",
        ["Ajustes"] = "Settings", ["Ajustes do Nanquim"] = "Nanquim settings", ["Energia"] = "Power", ["Bloquear"] = "Lock", ["Suspender"] = "Sleep", ["Reiniciar"] = "Restart", ["Desligar"] = "Shut down",
        ["Desligar, reiniciar, suspender ou bloquear"] = "Shut down, restart, sleep or lock", ["Gerenciador de tarefas"] = "Task Manager", ["Voltar ao Windows original"] = "Back to the original Windows",
        [", {0} janela(s)"] = ", {0} window(s)", ["Desafixar da barra"] = "Unpin from the bar", ["Fixar na barra"] = "Pin to the bar", ["Nova janela"] = "New window", ["Abrir"] = "Open",
        ["Mover para a esquerda"] = "Move left", ["Mover para a direita"] = "Move right", ["Fechar"] = "Close", ["Fechar todas"] = "Close all", ["Fechar "] = "Close ",
        ["Este app não entregou o menu dele. Clique para abrir."] = "This app did not share its menu. Click to open it.", ["Botão direito: opções do app"] = "Right-click: app options", ["Nenhum app escondido agora"] = "No hidden apps right now",
        ["ddd d MMM"] = "ddd, MMM d", ["d MMM"] = "MMM d", ["dddd, d 'de' MMMM"] = "dddd, MMMM d", ["DSTQQSS"] = "SMTWTFS",
        // Agora
        ["Próximo mês"] = "Next month", ["Mês anterior"] = "Previous month", ["Mês atual"] = "Current month",
        ["Nada tocando"] = "Nothing playing", ["Dê play em qualquer app"] = "Press play in any app", ["Anterior"] = "Previous", ["Tocar ou pausar"] = "Play or pause", ["Próxima"] = "Next",
        ["Ligado"] = "On", ["Desligado"] = "Off", ["Silenciar"] = "Mute", ["Ativar o som"] = "Unmute", ["Saídas de som"] = "Sound outputs", ["Escolher a saída de som"] = "Choose the sound output",
        ["Configurações"] = "Windows settings", ["Painel do Windows"] = "Windows panel", ["Não conectado"] = "Not connected", ["Ver "] = "See ", ["Ver as redes"] = "See networks", ["Ver os aparelhos"] = "See devices", ["Abrir ajustes"] = "Open settings",
        ["Notificações"] = "Notifications", ["Nada novo por aqui"] = "Nothing new here", ["Limpar tudo"] = "Clear all", ["Limpar todas as notificações"] = "Clear all notifications", ["Confirmar"] = "Confirm",
        ["Ajustar avisos"] = "Notification settings", ["Central do Windows"] = "Windows center", ["Dispensar"] = "Dismiss", ["Nova notificação"] = "New notification", ["1 notificação"] = "1 notification", ["{0} notificações"] = "{0} notifications", ["{0} mais recentes"] = "{0} most recent",
        ["O Windows não deixou o Nanquim ler as notificações. Dá para liberar em Ajustar avisos."] = "Windows did not let Nanquim read notifications. You can allow it in Notification settings.", ["Não consegui ler as notificações agora."] = "Could not read notifications right now.",
        ["agora"] = "now", ["há {0} min"] = "{0} min ago", ["há {0} h"] = "{0} h ago", ["ontem"] = "yesterday",
        // Apps
        ["Procurar apps"] = "Search apps", ["Todos"] = "All", ["Jogos"] = "Games", ["Windows e criação"] = "Windows and creative", ["Utilidades"] = "Utilities", ["{0}, {1} apps"] = "{0}, {1} apps", [", em uso"] = ", in use",
        ["Vazio. Botão direito num app o move para cá"] = "Empty. Right-click an app to move it here", ["Os mais usados primeiro"] = "Most used first", ["1 app encontrado"] = "1 app found", ["{0} apps encontrados"] = "{0} apps found",
        ["Adicionar jogo"] = "Add game", ["Buscar na web"] = "Search the web", ["Escolha o arquivo que abre o jogo"] = "Choose the file that opens the game", ["Programas (*.exe)|*.exe"] = "Programs (*.exe)|*.exe", ["Mover para "] = "Move to ", ["Tirar da lista"] = "Remove from the list",
        // Ajustes
        ["Geral"] = "General", ["Idioma"] = "Language", ["Idioma: "] = "Language: ", ["Idioma do Nanquim"] = "Nanquim language", ["Igual ao Windows"] = "Same as Windows",
        ["Os nomes dos apps e os menus deles continuam no idioma do Windows ou de cada app."] = "App names and their own menus stay in the language of Windows or of each app.",
        ["Situação do PC"] = "PC status", ["Matéria"] = "Material", ["Desenho da tinta"] = "Ink pattern", ["Temperamento da tinta"] = "Ink temperament", ["Forma da barra"] = "Bar shape", ["Letra da hora"] = "Clock typeface", ["Escrito na água"] = "Written on the water", ["Ao minimizar uma janela"] = "When minimizing a window", ["Comportamento"] = "Behavior",
        ["Tema "] = "Theme ", ["Letra "] = "Typeface ", ["Ao minimizar: "] = "On minimize: ", ["Traço "] = "Pattern ", ["Temperamento: "] = "Temperament: ", ["Forma: "] = "Shape: ",
        ["Noite"] = "Night", ["Água preta, tinta branca"] = "Black water, white ink", ["Papel"] = "Paper", ["Papel branco, tinta preta"] = "White paper, black ink", ["Fumaça"] = "Smoke", ["Véus cinza, sem nenhuma borda"] = "Gray veils, no edges", ["Mercúrio"] = "Mercury", ["Metal líquido, reflexos fortes"] = "Liquid metal, bold reflections",
        ["Correnteza"] = "Current", ["Anéis"] = "Rings", ["Cascata"] = "Cascade", ["Redemoinho"] = "Whirlpool", ["Escorrer"] = "Drip", ["Do Windows"] = "Windows default",
        ["Palavra que vira desenho"] = "Word that becomes a pattern", ["Seu nome, por exemplo. A mesma palavra dá sempre o mesmo desenho. Vazia, volta a nascer um por dia"] = "Your name, for example. The same word always gives the same pattern. Leave it empty for a new one every day", ["Outro desenho"] = "Another pattern", ["Todo dia nasce um novo; este botão adianta"] = "A new one is born every day; this button skips ahead",
        ["Calma"] = "Calm", ["Viva"] = "Lively", ["Tempestade"] = "Storm", ["Gota"] = "Drop", ["Pedra"] = "Stone", ["Lâmina"] = "Blade", ["Bloco"] = "Block", ["Linha"] = "Line", ["Pontos"] = "Dots", ["Livro"] = "Book",
        ["Hora"] = "Time", ["Data"] = "Date", ["Tempo"] = "Weather", ["Régua do mês"] = "Month ruler", ["Música"] = "Music", ["Computador"] = "Computer", ["Nota"] = "Note", ["Cidade"] = "City", ["Escreva e tecle Enter: a nota aparece na água"] = "Type and press Enter: the note appears on the water",
        ["Tinta na área de trabalho"] = "Ink on the desktop", ["Desligada, volta o seu papel de parede"] = "Turn off to get your wallpaper back", ["O mouse pinta"] = "The mouse paints", ["O rastro se desfaz na água"] = "The trail dissolves in the water",
        ["Tema acompanha o dia"] = "Theme follows the day", ["Claro das 6h às 18h, escuro à noite"] = "Light from 6:00 to 18:00, dark at night", ["Doca sempre aberta"] = "Dock always open", ["A gota não encolhe quando o mouse sai"] = "The drop does not shrink when the mouse leaves",
        ["Ícones em preto e branco"] = "Black and white icons", ["A cor aparece no app em uso"] = "Color shows on the app in use", ["Esconder ícones da área de trabalho"] = "Hide desktop icons", ["Nada é apagado: voltam ao desligar"] = "Nothing is deleted: turn off to bring them back",
        ["Contorno nas janelas"] = "Window outlines", ["Mais forte na janela em uso"] = "Stronger on the active window", ["Abrir junto com o Windows"] = "Open with Windows", ["Ctrl+Alt+Q faz o mesmo de qualquer lugar"] = "Ctrl+Alt+Q does the same from anywhere",
        [", ligado"] = ", on", [", desligado"] = ", off", ["Instalar atualização"] = "Install update", ["Instalar o Nanquim {0}"] = "Install Nanquim {0}", ["Procurar atualização"] = "Check for updates", ["Você está na {0}"] = "You have {0}",
        // Situação
        ["Processador"] = "Processor", ["Memória"] = "Memory", ["Disco"] = "Disk", ["Disco {0}"] = "Disk {0}", ["Verificando"] = "Checking", ["{0} núcleos lógicos"] = "{0} logical cores", ["{0} de {1} em uso"] = "{0} of {1} in use", ["{0} livres de {1}"] = "{0} free of {1}",
        ["Está tudo bem com o PC"] = "Your PC is doing fine", ["Verificando a saúde dos discos"] = "Checking disk health", ["O Windows não informou a saúde dos discos"] = "Windows did not report disk health", ["saudável"] = "healthy", ["em alerta"] = "warning", ["com defeito"] = "failing", ["saúde não informada"] = "health not reported",
        ["{0}. Ligado há {1}."] = "{0}. On for {1}.", ["{0} d e {1} h"] = "{0} d {1} h", ["{0} h e {1} min"] = "{0} h {1} min",
        ["O disco {0} dá sinais de defeito: faça uma cópia dos seus arquivos"] = "Disk {0} shows signs of failure: back up your files", ["Pouco espaço no disco {0}: restam {1}%"] = "Low space on disk {0}: {1}% left", ["Memória quase cheia: feche algum programa"] = "Memory almost full: close a program",
        ["Processador no limite há alguns segundos"] = "Processor at its limit for a few seconds", ["O Windows precisa reiniciar para terminar uma atualização"] = "Windows needs to restart to finish an update", ["Ligado há {0} dias: reiniciar costuma ajudar"] = "On for {0} days: a restart usually helps",
        // Tempo
        ["Não achei a cidade “{0}”"] = "Could not find the city “{0}”", ["{0:0}° em {1}, {2}"] = "{0:0}° in {1}, {2}", ["Céu limpo"] = "Clear sky", ["Quase limpo"] = "Mostly clear", ["Parcialmente nublado"] = "Partly cloudy", ["Nublado"] = "Cloudy", ["Neblina"] = "Fog", ["Garoa"] = "Drizzle", ["Chuva fraca"] = "Light rain", ["Chuva"] = "Rain", ["Chuva forte"] = "Heavy rain", ["Chuva gelada"] = "Freezing rain", ["Neve"] = "Snow", ["Trovoada"] = "Thunderstorm", ["Tempo variável"] = "Changing weather",
        // Avisos do próprio Nanquim
        ["Procurando"] = "Checking", ["Você já tem a mais nova"] = "You have the latest version", ["Saiu a "] = "New version: ", ["Sem resposta do GitHub"] = "No answer from GitHub", ["Atualização do Nanquim"] = "Nanquim update", ["Saiu o Nanquim "] = "New version: Nanquim ",
        ["Saiu uma versão nova. Você está na {0}."] = "A new version is out. You have {0}.", ["O que há de novo"] = "What's new", ["O que foi corrigido"] = "What was fixed", ["Melhorias gerais"] = "General improvements", ["O Nanquim fecha, se atualiza e abre de novo sozinho."] = "Nanquim closes, updates and reopens by itself.",
        ["Instalar agora"] = "Install now", ["Deixar para depois"] = "Later", ["Lembro de novo amanhã. Enquanto isso, ela espera no topo dos Ajustes."] = "I will remind you tomorrow. Until then, it waits at the top of Settings.", ["Baixando, {0}%"] = "Downloading, {0}%", ["Instalando. A barra do Windows aparece por alguns segundos até o Nanquim voltar."] = "Installing. The Windows taskbar shows for a few seconds until Nanquim is back.",
        ["O arquivo chegou com defeito e foi descartado. Tente de novo."] = "The file arrived damaged and was discarded. Try again.", ["Não consegui baixar. Veja a internet e tente de novo."] = "Could not download. Check your connection and try again.", ["Tentar de novo"] = "Try again",
        ["Aviso do Nanquim"] = "Nanquim notice", ["Voltar ao Windows"] = "Back to Windows", ["Continuar"] = "Continue", ["Windows ainda não testado"] = "Windows version not tested yet",
        ["O seu Windows é a build {0}, em que o Nanquim ainda não foi testado. Ele deve funcionar, mas alguma parte pode aparecer errada.\n\nSe isso acontecer, Ctrl+Alt+Q traz o Windows original de volta na hora."] = "Your Windows is build {0}, where Nanquim has not been tested yet. It should work, but something may look wrong.\n\nIf that happens, Ctrl+Alt+Q brings the original Windows back right away.",
    };
}
