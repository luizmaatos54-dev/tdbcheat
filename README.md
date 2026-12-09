# TDB CHEAT — Tropa do Balla

Aplicativo WPF (.NET 8) com tema preto e vermelho, menu lateral animado e dois laboratórios
de treino que rodam **dentro do próprio programa** (nenhum jogo ou processo externo é tocado).

- **Aim Lab** — Flick, Tracking e Precisão, com HUD, reação média, recordes e mira personalizável.
- **Visual Lab** — arena própria com bots e ESP demonstrativo (caixa, nome, vida, distância, linhas, esqueleto).
- **Configurações** — tom de vermelho, animações, menu compacto, tamanho/velocidade dos alvos, duração, mira, cor do ESP, bots.
- **Atalhos** — F1–F4 navegação · F5 iniciar/reiniciar · Esc parar · Ctrl+B menu · Ctrl+S salvar.
- **Salvamento automático** — `%AppData%\TDBCheat\settings.json` (a cada alteração + ao fechar).

## Gerar o executável (Windows)
1. Instale o **.NET 8 SDK**.
2. Dê dois cliques em `publish.bat` → `publish\TDBCheat.exe` (arquivo único, não precisa de .NET para rodar).
   - Só compilar/testar: `build.bat` ou `dotnet run`.

Sem Windows/SDK? Suba a pasta para um repositório no GitHub: o workflow em
`.github/workflows/build.yml` gera o `TDBCheat.exe` em *Actions → Artifacts*.
