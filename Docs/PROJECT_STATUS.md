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
