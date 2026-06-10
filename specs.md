# Especificações de Contexto do Projeto — MarkViewAfix

Este arquivo rastreia o escopo, a stack e o status das funcionalidades do **MarkViewAfix**.

## Stack Tecnológica e Requisitos de Ambiente

- **Plataforma:** Windows Desktop (WPF)
- **Runtime:** .NET 8.0-windows
- **SDK Necessário:** .NET 8.0 SDK (ou superior)
- **IDEs Recomendadas:** Visual Studio 2022 ou JetBrains Rider
- **Dependência Nativa:** Microsoft Edge WebView2 Runtime instalado na máquina cliente (instalado por padrão no Win 10/11 atualizados).

## Pacotes NuGet Relevantes

| Pacote | Versão | Objetivo |
| :--- | :--- | :--- |
| `CommunityToolkit.Mvvm` | 8.4.2 | Padrão MVVM com Source Generators |
| `Microsoft.Web.WebView2` | 1.0.3967.48 | Renderização de HTML em Chromium embutido |
| `Markdig` | 1.2.0 | Extrator/parser de Markdown para HTML |
| `DiffPlex` | 1.9.0 | Algoritmo de diferenciação de arquivos |
| `Microsoft.Extensions.DependencyInjection` | 10.0.8 | Injeção de Dependências nativa |

---

## Recursos e Matriz de Implementação

| Funcionalidade | Status | Descrição |
| :--- | :---: | :--- |
| **Renderização Markdown básica** | ✅ Concluído | Tradução de Markdown para HTML via *Markdig*. |
| **Sumário Lateral (TOC)** | ✅ Concluído | Menu de títulos reativo com âncoras e navegação via clique. |
| **Estilização de Temas** | ✅ Concluído | Temas Claro e Escuro baseados em CSS locais. |
| **Live Preview com Debounce** | ✅ Concluído | Atualização da renderização debounced a 300ms na digitação. |
| **Barra de Atalhos de Formatação** | ✅ Concluído | Atalhos rápidos (negrito, itálico, etc.) acima do editor. |
| **Smart Autopairing** | ✅ Concluído | Fechamento automático inteligente de delimitadores (`(`, `[`, `{`, `"`, `` ` ``). |
| **Localizar e Substituir** | ✅ Concluído | Painel colapsável de busca, substituição e substituição global. |
| **Auto-Save** | ✅ Concluído | Salva as alterações fisicamente a cada 5 segundos de inatividade se ativo. |
| **Modo Zen** | ✅ Concluído | Foco total na edição ocultando menus e sumário lateral. |
| **Comparador de Arquivos (Diff)** | ✅ Concluído | Janela side-by-side de diferenças com navegação e destaque de sub-palavras. |
| **Exportação de Documentos** | ✅ Concluído | Gravação em HTML autônomo (assets inline) ou PDF (via WebView2). |
| **Associação de Arquivos (.md)** | ⚠️ Planejado | Associa a extensão do Windows ao executável compilado. |

---

## Comandos de Desenvolvimento Padrão

*   **Restaurar Pacotes:**
    ```bash
    dotnet restore
    ```
*   **Compilar o Projeto:**
    ```bash
    dotnet build
    ```
*   **Executar em Modo de Desenvolvimento:**
    ```bash
    dotnet run --project backend/MarkViewAfix/MarkViewAfix/MarkViewAfix.csproj
    ```
*   **Publicar Executável Self-Contained:**
    ```bash
    dotnet publish backend/MarkViewAfix/MarkViewAfix/MarkViewAfix.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ./publish
    ```

---

## Implementações Futuras e Sugestões

1.  **Leitura de Arquivos JSON (Prioridade Máxima)**: Adicionar uma nova funcionalidade para a leitura de arquivos do tipo JSON, com renderização estruturada e realce (highlight) de sintaxe para facilitar a análise de payloads de dados e configs.
2.  **Virtualização do Histórico no Menu**: A propriedade `RecentFiles` atualiza de forma reativa a UI do menu dropdown de forma simples. Pode-se implementar uma validação em tempo real em segundo plano para marcar visualmente como indisponíveis (em cinza ou vermelho com tooltip) arquivos que foram deletados do disco após o fechamento do app. (Parcialmente implementado: arquivos inexistentes exibem aviso ao tentar abrir).
3.  **Melhoria no Scroll Sync (Sincronização de Rolagem)**: Embora a UI atual ofereça visualização dividida, uma sincronização de rolagem entre o editor de texto e a janela do WebView2 (rolar um faz rolar o outro proporcionalmente) elevaria a usabilidade no modo de edição dividida (Split Mode).
4.  **Transição para Editor Avançado (AvalonEdit)**: O TextBox padrão do WPF atende muito bem aos propósitos atuais, mas carece de recursos como highlight de sintaxe Markdown nativo na área de digitação, auto-complete avançado e numeração nativa de linhas (atualmente gerenciada por um TextBox espelhado). A integração da biblioteca open-source AvalonEdit seria um upgrade de UX premium para a escrita técnica.

