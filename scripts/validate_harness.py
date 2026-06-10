import os
import sys
import re

def main():
    # O diretório raiz é um nível acima da pasta do script (scripts/)
    root_dir = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
    
    required_files = ['AGENTS.md', 'CLAUDE.md', 'GEMINI.md', 'specs.md']
    errors = []
    
    print("Iniciando validação do Harness...")
    
    # 1. Verificar arquivos necessários
    for f in required_files:
        path = os.path.join(root_dir, f)
        if not os.path.exists(path):
            errors.append(f"Erro: Arquivo obrigatório não encontrado na raiz: {f}")
            
    if errors:
        for err in errors:
            print(err, file=sys.stderr)
        sys.exit(1)
        
    # 2. Validar se AGENTS.md, CLAUDE.md e GEMINI.md contêm a seção de anti-padrões
    guideline_files = ['AGENTS.md', 'CLAUDE.md', 'GEMINI.md']
    for gf in guideline_files:
        gf_path = os.path.join(root_dir, gf)
        try:
            with open(gf_path, 'r', encoding='utf-8') as f_obj:
                content = f_obj.read()
                if "[ANTI-PADRÕES E LIÇÕES APRENDIDAS]" not in content:
                    errors.append(f"Erro: {gf} deve conter a seção '[ANTI-PADRÕES E LIÇÕES APRENDIDAS]' no final.")
        except Exception as e:
            errors.append(f"Erro ao ler {gf}: {str(e)}")

    if errors:
        print("\nFalha na validação do Harness:", file=sys.stderr)
        for err in errors:
            print(f" - {err}", file=sys.stderr)
        sys.exit(1)
        
    print("\nValidação concluída com sucesso! Todos os arquivos do Harness estão corretos.")
    sys.exit(0)

if __name__ == '__main__':
    main()
