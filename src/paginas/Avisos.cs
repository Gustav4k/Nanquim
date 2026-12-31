using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
namespace Nanquim;

/// <summary>Notificações. Entra no lugar da central do Windows.</summary>
class Avisos : DockPanel
{
    const int Maximo = 40; // shortcut: as mais antigas ficam só na central do Windows, paginar se alguém sentir falta
    record Aviso(uint Id, AppRef App, string Titulo, string Texto, DateTime Quando);

    readonly StackPanel lista = new(); readonly TextBlock conta = U.Txt("Notificações".Tr(), T.TxtG, peso: FontWeights.SemiBold), vazio = U.Txt("Nada novo por aqui".Tr(), T.TxtM, T.TextoSuave);
    readonly Dictionary<uint, Border> linhas = []; readonly Peca limpar; bool lendo;

    public Avisos()
    {
        conta.Margin = new(12, 0, 0, 0);
        // Limpar não tem volta: pede um segundo clique, como o Desligar do lançador.
        var tl = U.Txt("Limpar tudo".Tr(), 13); bool certo = false;
        limpar = new Peca(tl, "Limpar todas as notificações".Tr(), () =>
        {
            if (!certo) { certo = true; tl.Trocar("Confirmar".Tr()); limpar.Cores(T.PecaAtiva, T.PecaAtiva); return; }
            UserNotificationListener.Current.ClearNotifications(); Ler();
        }) { Height = 40, Padding = new(14, 0, 14, 0), Visibility = Visibility.Collapsed };
        limpar.MouseLeave += (_, _) => { certo = false; tl.Trocar("Limpar tudo".Tr()); limpar.Cores(T.PecaFundo, T.PecaHover); };
        var topo = new DockPanel { Height = 44, Margin = new(0, 0, 0, T.Vao) };
        DockPanel.SetDock(limpar, Dock.Right); topo.Children.Add(limpar); topo.Children.Add(conta);

        vazio.HorizontalAlignment = HorizontalAlignment.Center; vazio.Margin = new(16, 22, 16, 26); vazio.TextWrapping = TextWrapping.Wrap; vazio.Visibility = Visibility.Collapsed;
        var pe = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new(0, 0, -T.Vao, 0), Children = {
            Pagina.Pe("\uE713", "Ajustar avisos".Tr(), () => Pagina.Uri("ms-settings:notifications")), Pagina.Pe("\uE8A7", "Central do Windows".Tr(), () => { Pagina.Fechar(); W.Teclas(0x5B, 'N'); }) } };
        var risco = Pagina.Risco(); SetDock(topo, Dock.Top); SetDock(pe, Dock.Bottom); SetDock(risco, Dock.Bottom);
        foreach (var e in new UIElement[] { topo, pe, risco, new Grid { Children = { new Rolo { Content = lista }, vazio } } }) Children.Add(e);
    }

    static List<Aviso> Exemplos()
    {
        var a = DateTime.Now; AppRef N(string n) => new(n, "exemplo." + n, null);
        return [new(1, N("Correio"), "Reunião de quinta", "O horário mudou para as 15h. Confirme se funciona para você e avise o resto da equipe até amanhã, por favor.", a),
            new(2, N("Loja"), "Seu pedido saiu para entrega", "Chega hoje até as 18h.", a.AddMinutes(-12)), new(3, N("Tarefas"), "Um título bem comprido que não cabe inteiro em uma linha só do painel", "", a.AddHours(-3)),
            new(4, N("Backup"), "Cópia concluída", "Todos os arquivos estão em dia.", a.AddDays(-1)), new(5, N("Agenda"), "Aniversário", "Amanhã", a.AddDays(-4))];
    }

    public async void Ler()
    {
        if (T.Retrato && Environment.GetEnvironmentVariable("NANQUIM_REAL") == null) { var ex = Exemplos(); if (Environment.GetEnvironmentVariable("NANQUIM_MUITOS") != null) ex = [.. Enumerable.Range(0, 4).SelectMany(v => ex.Select(e => e with { Id = e.Id + (uint)(10 * v) }))]; Mostrar(ex); return; }
        if (lendo) return;
        lendo = true;
        try
        {
            var l = UserNotificationListener.Current;
            if (await l.RequestAccessAsync() != UserNotificationListenerAccessStatus.Allowed) { Mostrar([], "O Windows não deixou o Nanquim ler as notificações. Dá para liberar em Ajustar avisos.".Tr()); return; }
            var r = System.Diagnostics.Stopwatch.StartNew();
            var avisos = await Task.Run(async () => Colher(await l.GetNotificationsAsync(NotificationKinds.Toast))); // cada campo é uma ida ao Windows: na tela, travaria
            long leu = r.ElapsedMilliseconds; bool nova = linhas.Count == 0; Mostrar(avisos);
            if (nova && (App.Teste || T.Retrato)) { Registro.Nota($"avisos: {avisos.Count}, leitura {leu} ms, montagem {r.ElapsedMilliseconds - leu} ms"); }
        }
        catch (Exception e) { Registro.Erro("avisos", e); Mostrar([], "Não consegui ler as notificações agora."); }
        finally { lendo = false; }
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<uint, Aviso> lidos = new();
    static List<Aviso> Colher(IReadOnlyList<UserNotification> todas)
    {
        foreach (var velho in lidos.Keys.Except(todas.Select(n => n.Id)).ToList()) lidos.TryRemove(velho, out _);
        foreach (var n in todas.Where(n => !lidos.ContainsKey(n.Id)))
            try
            {
                var t = n.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric)?.GetTextElements().Select(x => x.Text.Trim()).Where(x => x != "").ToList() ?? [];
                lidos[n.Id] = new(n.Id, new(n.AppInfo.DisplayInfo.DisplayName, n.AppInfo.AppUserModelId, null), t.FirstOrDefault() ?? "Nova notificação".Tr(), string.Join("\n", t.Skip(1)), n.CreationTime.LocalDateTime);
            }
            catch (Exception e) when (e is System.Runtime.InteropServices.COMException or NullReferenceException) { } // o app dono já foi desinstalado
        return [.. lidos.Values.OrderByDescending(x => x.Quando).Take(Maximo)];
    }

    // Só entra e sai o que mudou: a lista não pisca nem perde o lugar da rolagem.
    void Mostrar(List<Aviso> avisos, string recado = null)
    {
        foreach (var id in linhas.Keys.Except(avisos.Select(a => a.Id)).ToList()) Tirar(id);
        int i = 0; bool primeira = lista.Children.Count == 0;
        foreach (var a in avisos)
        {
            if (!linhas.TryGetValue(a.Id, out var b))
            {
                linhas[a.Id] = b = Linha(a); lista.Children.Insert(Math.Min(i, lista.Children.Count), b);
                if (!primeira) b.Mexer().t.Anima(TranslateTransform.XProperty, 0, T.Longo, U.Mola, 80);
            }
            i = lista.Children.IndexOf(b) + 1;
        }
        if (primeira) Mov.Cascata(lista.Children.Cast<UIElement>().Take(8), 35, 18);
        conta.Trocar(avisos.Count switch { 0 => "Notificações".Tr(), 1 => "1 notificação".Tr(), Maximo => "{0} mais recentes".Tr(Maximo), var n => "{0} notificações".Tr(n) });
        vazio.Text = recado ?? "Nada novo por aqui".Tr(); vazio.Visibility = avisos.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        limpar.Visibility = avisos.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    void Tirar(uint id)
    {
        if (!linhas.Remove(id, out var b)) return;
        b.IsHitTestVisible = false; b.Height = b.ActualHeight;
        b.Mexer().t.Anima(TranslateTransform.XProperty, 120, T.Medio); b.Anima(OpacityProperty, 0, T.Curto);
        b.Anima(HeightProperty, 0, T.Medio, fim: () => lista.Children.Remove(b));
    }

    Border Linha(Aviso a)
    {
        var img = new Image { Width = 28, Height = 28, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 2, 12, 0) }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        Catalogo.Icone(a.App, b => img.Source = Config.Atual.IconesPB ? Icones.Cinza(b) : b);
        var quem = U.Txt($"{a.App.Nome}, {Faz(a.Quando, DateTime.Now)}", T.TxtP, T.TextoSuave); quem.Margin = new(0, 0, 30, 0);
        var tx = U.Coluna(2, quem, U.Txt(a.Titulo, T.TxtM, peso: FontWeights.SemiBold));
        if (a.Texto != "") { var c = U.Txt(a.Texto, 13, T.TextoSuave); c.TextWrapping = TextWrapping.Wrap; c.MaxHeight = 36; tx.Children.Add(c); }
        var d = new DockPanel(); DockPanel.SetDock(img, Dock.Left); d.Children.Add(img); d.Children.Add(tx);
        var p = new Peca(d, $"{a.App.Nome}: {a.Titulo}", () => Ir(a)) { HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new(12, 10, 12, 10) };
        var x = new Peca(U.Ico("\uE711", 11), "Dispensar".Tr(), () => { UserNotificationListener.Current.RemoveNotification(a.Id); Ler(); }) { Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(4), Opacity = 0, ToolTip = "Dispensar".Tr() };
        var g = new Grid { Children = { p, x }, Margin = new(0, 0, 0, T.Vao) };
        void Ver() => x.Anima(OpacityProperty, g.IsMouseOver || g.IsKeyboardFocusWithin ? 1 : 0, T.Curto);
        g.MouseEnter += (_, _) => Ver(); g.MouseLeave += (_, _) => Ver(); g.IsKeyboardFocusWithinChanged += (_, _) => Ver();
        return new Border { Child = g };
    }

    // O Windows não deixa outro programa acionar a notificação em si: abre o app dono dela.
    void Ir(Aviso a)
    {
        Pagina.Fechar();
        if (Janelas.Listar().FirstOrDefault(j => j.App.Id == a.App.Id) is { } j) App.Gota.Ativar(j.H);
        else if (Catalogo.Apps.FirstOrDefault(x => x.Id == a.App.Id) is { } app) Catalogo.Abrir(app);
        else W.Teclas(0x5B, 'N');
    }

    public static string Faz(DateTime q, DateTime agora)
    {
        var d = agora - q;
        return d.TotalMinutes < 1 ? "agora".Tr() : d.TotalMinutes < 60 ? "há {0} min".Tr((int)d.TotalMinutes) : q.Date == agora.Date ? "há {0} h".Tr((int)d.TotalHours) : q.Date == agora.Date.AddDays(-1) ? "ontem".Tr() : q.ToString("d MMM".Tr(), Lingua.Cultura).Replace(".", "");
    }
}
