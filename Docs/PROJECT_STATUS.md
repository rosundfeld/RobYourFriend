# Estado do projeto (31/12/2026)

Branch `feat/ui-ux-overhaul`, saída de `feat/multiplayer-p1` (`f6fc532`, no remote).
Branch atual `feat/p1-gameplay`: galinheiro e balde ensaboado, testados e validados jogando pelo usuário (31/12/2026).
Branch `feat/discovery-ux`: descoberta sem instruções e cabeçada sem exceção; não validada jogando.

- **Implementado:** HUD em widgets (`Prefabs/UI/HUD`), menu reorganizado, contador de conexão, esperas menores,
  contratos da loja física.
- **Testado:** suíte PlayMode (ver TEST_RESULTS.md).
- **Validado visualmente:** capturas em `Docs/Screenshots`, com estados forçados e só o host.
- **Falta:** jogar com duas ou mais pessoas e validar a HUD no uso real.
- **Planejado, não implementado:** loja física (STORE_PLAN.md).

Branch `feat/map-procedural`: mapa 100×100 sorteado por partida e saque visível na Kombi, não validados jogando.

Cela movida para o porão da casa (31/12/2026); não validada jogando.

Branch `feat/p1-guard-dog` (saída de `feat/map-procedural`): cachorro de guarda no lugar do ganso, testado só por testes automáticos.

## POC (31/12/2026), branch `integration/full-game-POC`
- **Implementado:** empurrão, tapa, puxar o pé, agachar, fôlego, objeto frágil, walkie-talkie, galinha de borracha, carrinho (simplificado), recaptura na reconexão, correções de justiça e softlock, Kombi low poly.
- **Testado:** 26/26 PlayMode numa cópia do projeto. **Não jogado** por pessoas, sem ping, sem microfone; HUD nova não vista.
- **Não implementado:** canecas, janela dos fundos, fuga pelo telhado, corda com gancho (ver KNOWN_ISSUES), P2.

Branch `fix/audit-hardening` (01/01/2027, saída de `integration/full-game-POC`, sem push): correções da auditoria,
31/31 PlayMode, **não validadas jogando**. Falta o teste com pessoas e a medição no Profiler.
