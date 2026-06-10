# MarkViewAfix — Visualizador & Editor de Markdown

Aplicativo desktop Windows desenvolvido em WPF (.NET 8) para consumo, edição e comparação de documentações técnicas no formato Markdown (`.md`).

---

## Recursos Principais
- **Visualização Rica**: Renderização em tempo real utilizando engine Chromium embutida via *Microsoft WebView2* e parsing Markdown do *Markdig*.
- **Live Preview Debounced**: Edição com proteção de tempo (300ms) para não comprometer a performance de digitação.
- **TOC Reativo**: Sumário lateral atualizado automaticamente que permite rolagem suave até a seção ao ser clicado.
- **Smart Autopairing**: Fechamento inteligente de delimitadores como aspas, chaves, colchetes e backticks.
- **Janela de Diff Dedicada**: Comparação lado a lado (Side-by-Side) de arquivos usando o motor do *DiffPlex* com suporte a destaque de sub-palavras.
- **Exportação Independente**: Exportação do Markdown ativo para HTML autônomo (com assets inline) ou PDF A4.

---

## Primeiros Passos

### Pré-requisitos
- .NET 8.0 SDK instalado.
- Dependência de sistema: Microsoft Edge WebView2 Runtime.

### Como Compilar e Executar
```bash
# Compilar projeto
dotnet build

# Executar a aplicação
dotnet run --project backend/MarkViewAfix/MarkViewAfix/MarkViewAfix.csproj
```

---

## Histórico de Atualizações

### [09/06/2026] — Implantação do Harness Context Layer e Sugestões de Melhorias
- **Implementação:**
  1. Criação e configuração da camada de contexto do Harness para orquestração automática do repositório por agentes de Inteligência Artificial, gerando o script de validação `scripts/validate_harness.py`, `specs.md` e especializando os arquivos `AGENTS.md`, `CLAUDE.md` e `GEMINI.md`.
  2. Adição de sugestões de implementações futuras no arquivo `specs.md`, incluindo suporte para leitura de arquivos JSON (prioridade máxima), sincronização aprimorada de rolagem, virtualização do histórico de arquivos e transição para o editor AvalonEdit.
- **Objetivo/Impacto:** Documentar o roteiro de melhorias e novas funcionalidades do projeto e prover suporte a agentes inteligentes de forma centralizada.

