# Plano de Execução — Módulo de Edição Markdown Híbrida e Live Preview

Este documento serve como o plano de execução técnico e checklist estruturado para a implementação do **Modo de Edição com Live Preview** e **Busca/Substituição** no aplicativo WPF **MarkViewAfix**.

---

## 1. Escopo das Funcionalidades

O módulo de edição transforma o aplicativo de um leitor estático em um editor híbrido com suporte a:
1. **Modos de Visualização (Layout):** Alternância entre *Apenas Leitor*, *Apenas Editor* e *Modo Dividido (Lado a Lado)* com preview em tempo real.
2. **Edição Live Preview (Debounced):** Atualização do WebView2 a cada digitação com proteção de delay (300ms) para não travar a escrita.
3. **Painel de Busca/Substituição (Find & Replace):** Painel colapsável no rodapé do editor com busca de termos, substituição individual e substituição total com feedback estatístico.
4. **Atalhos do Teclado:** `Ctrl+S` (Salvar), `Ctrl+F` (Localizar), `Ctrl+H` (Substituir), `Ctrl+Z` (Desfazer), `Ctrl+Y` (Refazer).
5. **Ferramentas Extras de UX:**
   - Barra de Formatação Rápida (Negrito, Itálico, Link, Imagens, etc.)
   - Sincronização Inteligente de Rolagem (Scroll Sync)
   - Fechamento Automático de Parênteses e Símbolos (Smart Autopairing)
   - Estatísticas em tempo real na StatusBar (Palavras, Caracteres, Linhas)
   - Salvamento Automático (Auto-Save)
   - Modo Zen (Foco total no texto)

---

## 2. Estrutura de Arquivos e Alterações

### ViewModel
*   **`ViewModels/MainViewModel.cs`**
    *   Propriedades: `EditorText` (string), `IsEditMode` (bool), `IsFindReplaceVisible` (bool), `FindText` (string), `ReplaceText` (string), `MatchCase` (bool), `HasUnsavedChanges` (bool), `WordCount` (int), `CharCount` (int), `LineCount` (int), `IsAutoSaveEnabled` (bool), `IsZenMode` (bool).
    *   Comandos: `SaveFileCommand`, `ToggleEditModeCommand`, `FindNextCommand`, `ReplaceCommand`, `ReplaceAllCommand`, `ToggleAutoSaveCommand`, `ToggleZenModeCommand`, `InsertMarkdownCommand` (para botões da barra de formatação).
    *   Lógica de Live Preview: `DispatcherTimer` de 300ms vinculado ao setter da propriedade `EditorText`.

### View
*   **`Views/MainWindow.xaml`**
    *   Adicionar o Grid Layout com as 3 colunas: TOC, Editor (`TextBox`), Preview (`WebView2`).
    *   Inserir o menu suspenso "Visualizar" na barra superior para seleção de layout.
    *   Incluir o painel colapsável inferior de Busca e Substituição com cantos arredondados e cores institucionais (Azul `#182559` e Amarelo `#E4BA27`).
    *   Adicionar a Barra de Formatação Rápida logo acima do `TextBox`.
    *   Adicionar metadados e contadores na `StatusBar` inferior.
    *   Mapear `KeyBindings` de atalhos de janela para comandos do ViewModel.

---

## 3. Checklist de Implementação (Passo a Passo)

### FASE 1 — Infraestrutura de Edição e Salvamento
- [ ] **Propriedades Base:** Adicionar `EditorText`, `HasUnsavedChanges` e `IsEditMode` no `MainViewModel.cs`.
- [ ] **Carga de Texto:** Ajustar o método `OpenMarkdownFile` para também ler o conteúdo do arquivo e atribuir à propriedade `EditorText`.
- [ ] **Comando Salvar:** Criar o `SaveFileCommand` no ViewModel que grava o `EditorText` de volta no arquivo físico ativo e zera `HasUnsavedChanges`.
- [ ] **Estilo de Janela:** Atualizar o título da janela para exibir um asterisco `*` quando `HasUnsavedChanges` for `true`.
- [ ] **Atalho Salvar:** Adicionar `KeyBinding` no XAML para `Ctrl+S` ligado ao `SaveFileCommand`.

### FASE 2 — Layouts e Suporte Multitela
- [ ] **Opções de Layout:** Adicionar uma propriedade `LayoutMode` (Enum: `ReaderOnly`, `EditorOnly`, `Split`) no ViewModel.
- [ ] **Menu Visualizar:** Inserir o menu suspenso "Visualizar ▾" na Toolbar de `MainWindow.xaml` para selecionar o modo de tela.
- [ ] **Triggers de Layout:** Configurar `DataTriggers` em `MainWindow.xaml` para ocultar ou redimensionar dinamicamente as colunas do `TextBox` e do `WebView2` dependendo do `LayoutMode` selecionado.
- [ ] **Design do Editor:** Estilizar a caixa de texto (`TextBox`) no WPF com fonte TrueType Monospace (Consolas ou Fira Code), padding de `12`, margens suaves e borda integrada.

### FASE 3 — Live Preview Híbrido (Debounced)
- [ ] **DispatcherTimer:** Configurar um `System.Windows.Threading.DispatcherTimer` privado no `MainViewModel.cs` com delay de `300ms`.
- [ ] **Disparo do Preview:** No método parcial `OnEditorTextChanged`, reiniciar o timer sempre que o texto for alterado.
- [ ] **Tick do Timer:** No evento `Tick` do temporizador, chamar `MarkdownService.RenderToHtml(EditorText)` e atualizar `RenderedHtml` do WebView2.

### FASE 4 — Painel de Localizar e Substituir (UX Premium)
- [ ] **Desenho do Painel:** Adicionar uma `Border` (colapsável via `Visibility` vinculada à propriedade `IsFindReplaceVisible`) no final da coluna do editor em `MainWindow.xaml`.
- [ ] **Estilo Stitch:** Aplicar fundo cinza suave, cantos arredondados, campos de entrada de texto e botões refinados com o Azul Corporativo `#182559` e Amarelo `#E4BA27`.
- [ ] **Algoritmo de Busca:** Implementar o comando `FindNextCommand` usando a lógica de `Text.IndexOf(FindText, startIndex, MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase)`.
- [ ] **Destaque Visual:** Ao localizar, selecionar a palavra na `TextBox` usando `Select(index, length)` e chamar `Focus()` nela para centralizar a visão do usuário.
- [ ] **Substituições:** Criar os comandos `ReplaceCommand` (substitui termo selecionado e pula para o próximo) e `ReplaceAllCommand` (usa `Text.Replace` e mostra quantidade de trocas via pop-up).
- [ ] **Atalhos do Painel:** Configurar `Ctrl+F` (abre busca e foca campo) e `Ctrl+H` (abre substituição e foca campo) no XAML.

### FASE 5 — Barra de Formatação e Smart Autopairing
- [ ] **Barra de Atalhos:** Inserir um painel horizontal compacto acima da caixa de texto do editor no XAML com botões estilizados para atalhos Markdown.
- [ ] **Injeção de Markdown:** Implementar o comando `InsertMarkdownCommand(string syntax)` que insere tags (como `**` ou `*`) ao redor do texto atualmente selecionado no cursor da `TextBox`.
- [ ] **Autopairing no Code-Behind:** Adicionar um evento `PreviewTextInput` na `TextBox` do WPF para interceptar caracteres de abertura (como `(`, `[`, `{`, `"`) e inserir automaticamente o caractere correspondente de fechamento, recuando o cursor uma posição.

### FASE 6 — Contadores, Auto-Salvar e Modo Zen
- [ ] **Estatísticas na StatusBar:** Atualizar a barra inferior com elementos TextBlock amarrados a `WordCount`, `CharCount` e `LineCount`.
- [ ] **Cálculo de Palavras:** Atualizar os contadores a cada ciclo do live preview usando expressões regulares para separar e contar palavras.
- [ ] **Auto-Save:** Configurar um timer secundário ou acionar a gravação física automática no arquivo ativo se o usuário habilitar `IsAutoSaveEnabled` e pausar a digitação por 5 segundos.
- [ ] **Zen Mode:** Adicionar comando `ToggleZenModeCommand` que, ao ser ativado, oculta a barra de ferramentas, a barra TOC e a visualização à direita, expandindo a `TextBox` de edição com margens laterais largas ajustadas para foco total.
