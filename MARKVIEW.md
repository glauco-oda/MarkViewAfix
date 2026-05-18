# CLAUDE.md — MarkViewAfix
> Visualizador de arquivos Markdown para uso interno Afixcode  
> Stack: WPF (.NET 8) | MVVM | WebView2 | Markdig  
> Data do plano: 13/05/2026

---

## CONTEXTO DO PROJETO

Aplicativo desktop Windows (`.exe` self-contained) para visualização de arquivos Markdown com:
- Renderização rica via Markdig + WebView2 (Chromium embutido)
- Syntax highlighting com highlight.js
- TOC lateral automático com navegação por clique
- Tema claro/escuro (manual + detecção automática do Windows)
- Histórico de arquivos recentes (últimos 10, persistido em JSON)
- Exportação para HTML autocontido e PDF

**Destino:** Uso interno Afixcode para leitura de documentação técnica.

---

## STACK E PACOTES NUGET

```xml
<!-- Pacotes obrigatórios -->
<PackageReference Include="CommunityToolkit.Mvvm" Version="8.*" />
<PackageReference Include="Markdig" Version="0.*" />
<PackageReference Include="Microsoft.Web.WebView2" Version="1.*" />
<PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="8.*" />
```

**Target:** `net8.0-windows` com `<UseWPF>true</UseWPF>`

---

## ESTRUTURA DE PASTAS

```
MarkViewAfix/
├── CLAUDE.md                         ← este arquivo
├── MarkViewAfix.sln
└── MarkViewAfix/
    ├── App.xaml
    ├── App.xaml.cs                   ← DI setup aqui
    ├── Assets/
    │   ├── themes/
    │   │   ├── light.css
    │   │   └── dark.css
    │   └── highlight/
    │       └── highlight.min.js      ← baixar de https://highlightjs.org
    ├── Models/
    │   └── RecentFile.cs
    ├── Services/
    │   ├── IMarkdownService.cs
    │   ├── MarkdownService.cs
    │   ├── IExportService.cs
    │   ├── ExportService.cs
    │   ├── IRecentFilesService.cs
    │   └── RecentFilesService.cs
    ├── ViewModels/
    │   ├── BaseViewModel.cs
    │   └── MainViewModel.cs
    ├── Views/
    │   └── MainWindow.xaml
    │   └── MainWindow.xaml.cs
    └── Helpers/
        ├── ThemeHelper.cs
        └── TocBuilder.cs
```

---

## ARQUITETURA — MVVM ESTRITO

- **View** (XAML): zero lógica, apenas bindings e commands
- **ViewModel**: toda lógica de UI, usa `[ObservableProperty]` e `[RelayCommand]` do CommunityToolkit
- **Services**: lógica de negócio, injetados via construtor
- **Models**: DTOs simples, sem lógica

### Injeção de Dependências (App.xaml.cs)
```csharp
services.AddSingleton<IMarkdownService, MarkdownService>();
services.AddSingleton<IExportService, ExportService>();
services.AddSingleton<IRecentFilesService, RecentFilesService>();
services.AddSingleton<MainViewModel>();
services.AddSingleton<MainWindow>();
```

---

## LAYOUT DA JANELA PRINCIPAL

```
┌─────────────────────────────────────────────────────────┐
│  [☰ Abrir] [Exportar ▾] [◑ Tema] │ MarkViewAfix — arquivo.md │
├──────────────┬──────────────────────────────────────────┤
│  TOC         │                                          │
│  ─────────   │         WebView2 (Markdown renderizado)  │
│  # Título    │                                          │
│  ## Seção 1  │                                          │
│  ## Seção 2  │                                          │
│  ### Sub     │                                          │
│  [◄ recolher]│                                          │
└──────────────┴──────────────────────────────────────────┘
```

- Coluna TOC: `GridLength` fixo de 250px, recolhível (animar para 0)
- Coluna WebView2: `*` (ocupa o restante)
- Splitter entre as colunas: `GridSplitter`

---

## HTML TEMPLATE (injetado no WebView2)

```html
<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8">
  <style>{CSS_TEMA}</style>
  <link rel="stylesheet" href="{HIGHLIGHT_CSS}">
</head>
<body>
  {MARKDOWN_HTML}
  <script src="{HIGHLIGHT_JS}"></script>
  <script>hljs.highlightAll();</script>
</body>
</html>
```

> O WebView2 deve ser inicializado com `CoreWebView2InitializationCompleted` antes de qualquer `NavigateToString`.

---

## MÓDULOS — ORDEM DE IMPLEMENTAÇÃO

### ✅ FASE 0 — Setup
- [ ] Criar solução WPF .NET 8
- [ ] Instalar pacotes NuGet listados acima
- [ ] Configurar DI no `App.xaml.cs`
- [ ] Criar estrutura de pastas
- [ ] Baixar `highlight.min.js` e CSS padrão do highlightjs.org
- [ ] Criar `light.css` e `dark.css` base
- [ ] Configurar `Build Action = Resource` para os assets

---

### FASE 1 — Janela Principal e WebView2
**Objetivo:** App abre, WebView2 inicializa, layout de 3 colunas funcional.

Arquivos a criar:
- `MainWindow.xaml` — layout Grid com TOC + WebView2 + GridSplitter
- `MainWindow.xaml.cs` — inicialização do WebView2
- `MainViewModel.cs` — propriedades: `TocItems`, `CurrentFileName`, `IsDarkTheme`
- `BaseViewModel.cs` — herda `ObservableObject` do CommunityToolkit

Critério de aceite: janela abre sem erros, WebView2 mostra uma página HTML estática de teste.

---

### FASE 2 — Abertura de Arquivo e Renderização
**Objetivo:** Abrir `.md` via diálogo, renderizar no WebView2.

Arquivos a criar/editar:
- `IMarkdownService.cs` + `MarkdownService.cs`
  - Método: `string RenderToHtml(string markdownContent)`
  - Usar Markdig com: `MarkdownExtensions.UseAdvancedExtensions()` (tabelas, GFM, autolinks, footnotes)
- `MainViewModel.cs` — comando `OpenFileCommand`
  - `OpenFileDialog` com filtro `*.md`
  - Lê arquivo, chama `MarkdownService.RenderToHtml()`
  - Injeta HTML no WebView2 via `NavigateToString()`

CSS base mínimo (light.css):
```css
body { font-family: -apple-system, 'Segoe UI', sans-serif; max-width: 860px; margin: 0 auto; padding: 2rem; line-height: 1.7; color: #1a1a1a; background: #ffffff; }
h1,h2,h3 { border-bottom: 1px solid #e0e0e0; padding-bottom: .3em; }
code { background: #f4f4f4; padding: 2px 6px; border-radius: 4px; font-size: .9em; }
pre { background: #f8f8f8; padding: 1rem; border-radius: 6px; overflow-x: auto; }
table { border-collapse: collapse; width: 100%; }
th, td { border: 1px solid #ddd; padding: 8px 12px; }
th { background: #f0f0f0; }
blockquote { border-left: 4px solid #ccc; margin: 0; padding-left: 1rem; color: #555; }
img { max-width: 100%; }
a { color: #0066cc; }
```

Critério de aceite: arquivo `.md` com headings, tabelas, código e links renderiza corretamente.

---

### FASE 3 — Syntax Highlighting
**Objetivo:** Blocos de código com colorização por linguagem.

- Incluir no HTML template o `highlight.min.js` e `atom-one-light.min.css` / `atom-one-dark.min.css`
- Chamar `hljs.highlightAll()` após render
- Usar assets locais (não CDN) — `ms-appx:///` ou virtual host no WebView2

> **Dica:** Configurar virtual host no WebView2:
> ```csharp
> webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
>     "assets.markview", assetsPath, CoreWebView2HostResourceAccessKind.Allow);
> ```
> Então referenciar como `http://assets.markview/highlight/highlight.min.js`

Critério de aceite: blocos C#, Python, JSON, SQL, YAML renderizam com highlight.

---

### FASE 4 — TOC Lateral Automático
**Objetivo:** Lista de headings na coluna esquerda, clique navega.

Arquivos a criar/editar:
- `TocBuilder.cs`
  - Recebe o HTML gerado pelo Markdig
  - Extrai todos `<h1>`, `<h2>`, `<h3>` com seus `id` de âncora
  - Retorna `List<TocItem>` com `{ Level, Title, AnchorId }`
- `Models/TocItem.cs`
- `MainWindow.xaml` — `ListView` na coluna esquerda com template por nível (indent via Margin)
- `MainViewModel.cs` — `TocNavigateCommand(TocItem item)`
  - Executa: `webView.CoreWebView2.ExecuteScriptAsync($"document.getElementById('{item.AnchorId}').scrollIntoView()")`

> Markdig com `AutoIdentifiers` extension gera IDs automáticos nos headings.

Critério de aceite: TOC reflete headings do arquivo, clique rola o conteúdo corretamente.

---

### FASE 5 — Tema Claro/Escuro
**Objetivo:** Toggle manual + detecção automática do Windows.

Arquivos a criar/editar:
- `ThemeHelper.cs`
  - Método estático: `bool IsWindowsDarkTheme()` — lê registry `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme`
  - Método: `string GetThemeCss(bool isDark)` — retorna conteúdo de `light.css` ou `dark.css`
- `MainViewModel.cs`
  - Propriedade `IsDarkTheme` — ao mudar, reinjecta HTML com novo CSS
  - Comando `ToggleThemeCommand`
  - Salvar preferência em `settings.json` em `%AppData%\MarkViewAfix\`
- dark.css base:
```css
body { background: #1e1e1e; color: #d4d4d4; }
h1,h2,h3 { border-color: #444; }
code { background: #2d2d2d; }
pre { background: #252525; }
th { background: #2a2a2a; }
th, td { border-color: #444; }
blockquote { border-color: #555; color: #aaa; }
a { color: #4da6ff; }
```

Critério de aceite: alternância imediata sem recarregar arquivo; persiste entre sessões.

---

### FASE 6 — Histórico de Arquivos Recentes
**Objetivo:** Últimos 10 arquivos acessíveis via menu.

Arquivos a criar/editar:
- `Models/RecentFile.cs` — `{ string Path, DateTime LastOpened }`
- `IRecentFilesService.cs` + `RecentFilesService.cs`
  - Persiste em `%AppData%\MarkViewAfix\recent.json`
  - Métodos: `Add(path)`, `GetAll()`, `Remove(path)`
  - Limite: 10 itens, rotação FIFO
- `MainViewModel.cs`
  - Propriedade `RecentFiles` — popula menu dropdown
  - `OpenRecentCommand(RecentFile file)` — verifica se arquivo existe antes de abrir
  - Arquivos inexistentes: exibir com ícone de aviso, remover ao tentar abrir

Critério de aceite: histórico persiste entre sessões; arquivo deletado é sinalizado.

---

### FASE 7 — Exportação HTML e PDF
**Objetivo:** Exportar o documento renderizado.

Arquivos a criar/editar:
- `IExportService.cs` + `ExportService.cs`

**ExportHtml(string html, string cssContent, string outputPath)**
- Gera HTML autocontido: CSS inline no `<style>`, `highlight.js` inline no `<script>`
- Resultado: arquivo `.html` que abre em qualquer browser sem dependências

**ExportPdf(WebView2 webView, string outputPath)**
- Usa `webView.CoreWebView2.PrintToPdfAsync(outputPath, printSettings)`
- `PrintSettings`: A4, margens normais, sem cabeçalho/rodapé padrão

- `MainViewModel.cs` — `ExportHtmlCommand`, `ExportPdfCommand`
- Feedback visual: `IsBusy = true` durante exportação, messagebox de sucesso

Critério de aceite: HTML abre em Chrome/Edge sem erros; PDF em A4 com formatação preservada.

---

### FASE 8 — Polish e Empacotamento
- [ ] Ícone `.ico` no projeto (propriedade `ApplicationIcon`)
- [ ] Título da janela dinâmico: `MarkViewAfix — {nome-do-arquivo.md}`
- [ ] Tratar exceções: arquivo não encontrado, sem permissão de leitura, WebView2 não instalado
- [ ] Arrastar e soltar arquivo `.md` na janela (DragDrop)
- [ ] Associação de extensão `.md` opcional (registro no Windows — apenas documentar, não automatizar)

**Comando de publicação:**
```bash
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o ./publish
```

> **Atenção:** WebView2 Runtime deve estar instalado na máquina alvo (já vem pré-instalado no Windows 11 e Windows 10 atualizado). Para garantir em máquinas antigas, usar o instalador Evergreen WebView2.

---

## PADRÕES OBRIGATÓRIOS

### Nomenclatura
- ViewModels: sufixo `ViewModel`
- Services: interface `IXxxService` + implementação `XxxService`
- Commands: sufixo `Command` — usar `[RelayCommand]` do CommunityToolkit
- Properties observáveis: usar `[ObservableProperty]` — gera `PropertyChanged` automaticamente

### Tratamento de Erros
- Nunca deixar exceção não tratada chegar à UI
- Exibir `MessageBox.Show()` com mensagem amigável
- Logar no `Debug.WriteLine()` para diagnóstico

### Assets
- Todos os assets (CSS, JS) com `Build Action = Resource`
- Acessados via `Application.GetResourceStream(new Uri("pack://application:,,,/Assets/..."))`
- OU via virtual host do WebView2 (preferível para arquivos grandes)

---

## COMANDOS ÚTEIS

```bash
# Restaurar pacotes
dotnet restore

# Build
dotnet build

# Rodar
dotnet run --project MarkViewAfix

# Publicar (exe único)
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ./publish
```

---

## ORDEM DE EXECUÇÃO PARA O CLAUDE CODE

Ao receber este arquivo, execute na seguinte ordem:
1. Confirme a estrutura de pastas existente
2. Verifique se os pacotes NuGet estão instalados
3. Implemente **uma fase por vez**
4. Após cada fase: `dotnet build` para confirmar zero erros
5. Só avance para a próxima fase com build limpo
6. Pergunte antes de tomar decisões arquiteturais não previstas aqui
