# Testes

## 31/12/2026 — HUD (`feat/ui-ux-overhaul`), Unity 6000.3.14f1, modo batch numa cópia do projeto
- Antes das mudanças: 16/16 PlayMode.
- Depois: 17/17 PlayMode (16 anteriores + `ShoppingCartTests`). Host e cliente no mesmo processo; nenhum teste cobre a HUD.
- Capturas: cena real, só o host, estados forçados no servidor, Canvas renderizado pela câmera (não é foto da
  janela). 21 cenários em 1280x720, 1366x768, 1920x1080 e 2560x1080. O botão Desconectar (Esc) foi escondido.
  O código de captura e de montagem do prefab foi de uso único e não está no repositório.
- Revisão independente (GameUIUXSpecialist, subagente):
  - auditoria da UI antiga: reprovada;
  - 1ª revisão: reprovada (prefab fora do projeto, Enter enganoso, prompts não mostrados, painel de preso);
  - 2ª revisão: aprovada com ressalvas; itens corrigidos e recapturados depois, sem 3ª revisão.
- **Não testado:** partida jogada, segundo jogador vendo a HUD, ping, sala Relay e voz com a HUD nova.

## Capturas
`Screenshots/`: `NOME_LARGURAxALTURA.jpg`; `antes_*` é a interface anterior.

## Descoberta e cabeçada (31/12/2026)
17/17 PlayMode numa cópia do projeto, com cabeçada em imune, em preso e na própria cabeça.
Pistas conferidas em renders do editor. Sons, textos novos e ricochete **não testados jogando**.

## Galinheiro e balde (31/12/2026)
18/18 PlayMode numa cópia do projeto. Galinheiro conferido em render. **Não testado jogando**: fuga perto de parede, ritmo de captura, escorregão com jogador remoto e ping, loja com 3 itens na tela.

## Balde arremessável e galinha resistente (31/12/2026)
18/18 PlayMode numa cópia do projeto: balde derrama no chão e escorrega quem entra; galinha foge, se debate, voa menos de
4,5 m, bica, desmaia sem resistência nem contra-ataque, continua desmaiada na noite seguinte e volta na partida nova.
**Sem teste automático:** poça em rampa e contra parede, tiro e pá na galinha, puxão lateral no movimento, animação.
**Não testado jogando** nem com ping.

**Validação (31/12/2026):** galinheiro, balde e galinha testados e validados jogando, segundo o usuário.

## Mapa 100×100 e carga da Kombi (31/12/2026)
21/21 PlayMode numa cópia: mesma seed repete o mapa; 300 seeds com rota a pé até as portas, rota para o veículo até pátio e portão, espaçamento mínimo, saque longe da entrega e perto da cela; milho sem colisor, deita e levanta; carga sincroniza no cliente. Conferido em render.
**Não testado jogando:** dirigir, desempenho, tempo de transporte, defesa do dono, segundo jogador montando o mapa.

## Porão com a cela (31/12/2026)
22/22 PlayMode numa cópia: um CharacterController igual ao do jogador desce pelo alçapão e sai pela entrada externa, e volta, nas quatro rotações da casa; a cela acompanha a casa; o térreo não conta como cela; 300 seeds com cela dentro da casa e recorte do chão correto.
**Sem teste automático:** prender, resgatar, cavar e pescar com a cela no porão em jogo; dono carregando alguém na escada; dois jogadores.

## Cachorro de guarda (31/12/2026, `feat/p1-guard-dog`)
23/23 PlayMode numa cópia do projeto: persegue e derruba o ladrão, descansa, fica no colo, morde o dono se arremessado perto, volta ao posto; compra só do dono, uma vez. **Não testado jogando** nem com ping; painel da loja com 4 itens não conferido visualmente; sem teste para latido, mudança de posto e contorno de construções.

## POC (31/12/2026, `integration/full-game-POC`)
26/26 PlayMode em modo batch numa cópia do projeto (host e cliente no mesmo processo).
Novos: empurrão, puxar o pé, tapa, agachar, objeto frágil, recaptura na reconexão.
**Sem teste:** rádio (precisa de microfone), carrinho e galinha de borracha em jogo, ping, 3 ou mais jogadores, desempenho.
**Não jogado** por pessoas: diversão, sensação e balanceamento não validados.

## HUD, Kombi e mapa (31/12/2026, `fix/hud-kombi-map-POC`)
- 26/26 PlayMode numa cópia: fuga fechada abaixo do mínimo e aberta exatamente nele; bônus pago uma vez; atalho da galinha, pegar e arremessar; 300 seeds com pelo menos 16 estruturas sem sobreposição e com rotas.
- HUD do ladrão como **cliente**, em duas instâncias da Unity (host e cliente, conexão direta): painéis ativos e com texto na preparação e na noite, sem exceções. O sumiço relatado **não foi reproduzido**.
- Imagens: painel do ladrão em 1280×720, 1920×1080, 2560×1080 e 800×600 (só o host, jogo livre).
- **Sem teste:** sala via Relay, rádio com microfone, FPS com o mapa mais cheio, jogo com pessoas.

## 01/01/2027 — correções da auditoria (`fix/audit-hardening`), Unity 6000.3.14f1, modo batch no próprio projeto
- Antes das mudanças: 26/26 PlayMode. Depois: 31/31 PlayMode.
- Novos testes (`PrefabValidationTests`): hash de rede salvo único, prefabs sem script ausente, referências do Player, Cell e Van.
  `ShopTests` passou a conferir que uma sessão nova zera loja e armadilhas.
- **Sem teste automático:** E e pulo ignorados com o cursor solto, taxa de envio dos comandos da Kombi, recusa de NaN na pesca,
  mensagem do MatchManager sem referência.
- **Não testado:** partida jogada, som da Kombi de ouvido, ping, build (inclusive o balde com o hash novo num build).

## 01/01/2027 — extração do `ThrownImpact` (`refactor/thrown-impact`), modo batch
31/31 PlayMode, sem alterar testes. **Não testado:** partida jogada nem ping.
