# Rob your Friend: guia do projeto

## Como jogar
1. Abrir `Scenes/Game.unity` e apertar Play.
2. Segundo jogador: `Window > Multiplayer > Play Mode`, ativar um Virtual Player.
3. Em uma janela "Criar partida (Host)", na outra cole o código da sala e clique em "Entrar" (o código é copiado sozinho ao criar e aparece no canto superior esquerdo). Precisa de internet.

Marque "Jogar como Dono" antes de criar ou entrar (um dono por partida).

Controles: WASD, mouse, Shift corre, Espaço pula, E pega/solta/agarra; com um objeto: segurar o botão esquerdo carrega o arremesso, **R** + mouse gira, roda do mouse aproxima ou afasta. Esc libera o cursor (e mostra o botão "Desconectar").
Combate: **um golpe válido nocauteia** (5 s caído, 1 s levantando, 1 s de imunidade). Quem cai solta o que segura. O dono também cai, mas não é carregado.
- **Ferramentas do dono:** **1** pá, **2** Shotgun. São permanentes: ninguém rouba, larga ou deposita. Somem da mão enquanto ele está nocauteado, carregando alguém ou segurando um objeto (trocar de slot solta o objeto).
- **Pá:** segure o esquerdo para carregar (1,5 s) e solte para golpear na horizontal. Só a carga completa nocauteia; incompleta só empurra.
- **Shotgun:** esquerdo atira, **R** recarrega (3 s). Um tiro por recarga; trocar de ferramenta ou cair no meio perde a recarga e não devolve munição. Recomeça carregada a cada noite.
- **Objeto arremessado:** na cabeça **sempre** nocauteia: qualquer um, inclusive quem jogou (ricochete ou para cima), mesmo imune, preso ou levantando, até o objeto parar. No corpo só o primeiro toque conta, e só com 5 kg ou mais (os leves empurram).
- **Descoberta:** a tela não explica soluções. Nada de texto novo dizendo como fugir ou carregar; a pista vai no cenário (`Clues` no prefab `Prison/Cell`, `TireTracks` na cena) e a resposta vem em som e movimento.
- Corpo (**F**): empurra quem está à frente; num colega caído, o tapa tira 1,5 s do nocaute (um a cada 2 s, não soma entre colegas); preso, puxa o pé do dono pela grade e o derruba (recarga 20 s).
**Ctrl** ou **C** agacha (sino não toca, cachorro só percebe a menos de 3 m). Ladrões têm fôlego para correr (5 s; barra na tela).
Walkie-talkie (ladrões): segure **V** para falar com os colegas a qualquer distância; preso não tem.
Barril é frágil: cada pancada forte tira 25% do valor (até sobrar 25%).
Para agarrar um ladrão caído, o dono só precisa estar sem objeto na mão.
Ladrão carregado: alterne A e D para escapar.
Cela (canto noroeste): o dono larga o ladrão dentro, sai e segura E na porta para trancar. Um ladrão livre, de mãos vazias, segura E na porta para soltar todos.
Fuga solo (preso): **E** no buraco pega a colher e cada clique no ritmo (0,8 s) cava; 60 s de trabalho, somados até amanhecer. Com o buraco aberto, E nele sai. **E** no cabo de rodo pesca a chave: leve o gancho até a argola com o mouse e puxe devagar para baixo; puxão brusco derruba a chave por 5 s. E de novo larga a atividade. O dono segura E no monte de terra para desfazer metade do buraco.
Partida: o host aperta **Enter**. São 3 noites com preparação (20 s, ladrões parados) e 7 min cada. A meta é conferida **no fim da noite** (fuga ou amanhecer): os ladrões vencem se o saque acumulado a alcançou; o dono, se a 3ª noite acabar antes. Sem apertar Enter o jogo fica livre.
Kombi (canto sudeste): saque solto inteiro na zona por 1 s é depositado e some. Arremesso cujo **primeiro toque** é dentro da zona é cesta: fica preso na zona e ganha bônus pela distância (>3 m 5%, >8 m 10%, >15 m 20%). Meta: R$ 5.000. O dono não entra na zona.
Saque: 10 objetos somando R$ 3.000. **Pequeno** (caixa, 150) não atrasa; **médio** (barril, 350) deixa a 80%; **grande** (cofre, 600) arrasta a 30% sozinho e, com um segundo ladrão segurando E, levanta a 60%. Na última noite nasce o **Galo de Ouro** (2.000, grande), que canta a cada 20 s.

Testar o Ragdoll sozinho: como ladrão e host, em Play, no componente `PlayerStun` do seu Player use o menu "Testar nocaute (host)".

## HUD
Prefab `Prefabs/UI/HUD` (na cena, sob o nome `HUD`). Cada widget é um objeto com um filho `Panel` desligado: ligue o `Panel` para editar posição, cor e fonte no prefab; o código só liga, desliga e escreve o texto. `HudRoot` segue o jogador local e atualiza os widgets 20× por segundo.

| Widget | Onde | Mostra |
|---|---|---|
| Objective | topo | papel, noite, relógio, objetivo, saque (ladrão), presos |
| Room | topo esquerdo | sala, voz e quem entrou (só antes e depois da partida) |
| Notifications | topo direito | entregas, acertos, fuga, motor |
| Alert | acima da mira | nocaute, carregado, preso, polícia, preparação |
| Prompt | abaixo da mira | a ação disponível e seu progresso |
| Charge | abaixo da mira | força do arremesso e da pá |
| HeldItem | embaixo | valor, peso e controles do objeto |
| Equipment | inferior direito | dono: pá, Shotgun, armadilhas, recarga. Ladrão: fôlego, rádio, compras da equipe |
| Vehicle | inferior direito | motor, marcha, velocidade, portão |
| Results | topo, entre noites | resultado, loja, tempo até a próxima etapa |

## Loja (P1)

Entre uma noite e outra, depois do placar, há 35 s de loja. Cada lado tem um caixa próprio (não mexe no saque), que zera a cada partida. Tecla **1** compra (o dono compra o sino com **2**). Os ladrões compram a galinha de borracha com **2** e o carrinho com **3**.

| Lado | Item | R$ | Efeito |
|---|---|---|---|
| Ladrões | Colher de sopa | 250 | Vale a noite seguinte; o primeiro preso que cavar cava 2× mais rápido |
| Ladrões | Galinha de borracha (máx. 2) | 100 | Entregue na noite seguinte; grita ao bater, serve de distração |
| Ladrões | Carrinho de mão | 400 | Vale a partida; um ladrão sozinho leva objeto grande no ritmo da dupla, fazendo barulho |
| Dono | Cadeado reforçado | 250 | Vale a partida; o resgate pela porta leva 7 s em vez de 4 |
| Dono | Sino no barbante (até 4) | 100 | **3** arma à frente; toca quando um ladrão passa em pé; fica a partida inteira |
| Dono | Cachorro de guarda (1) | 350 | **5** solta à frente; ali fica o posto, a partida inteira |

O desenho, a área que dispara (BoxCollider) e o alcance do som (AudioSource) se ajustam em `Prefabs/Traps/Bell`.

Renda por noite: ladrões 200 + 35% do roubado; dono 300 + 15% do que sobrou + 5% do roubado + 50 por ladrão preso. Quem está atrás do ritmo da meta ganha +150. Código em `MatchManager.Shop.cs`; números em `MatchSettings`.

## Fuga de Kombi
Entregar **R$ 1.200** em saque na noite (`MatchSettings` > Fuga > `Escape Unlock Loot`, sem contar bônus) libera a Kombi; dá para continuar saqueando (no jogo livre, sem Enter, ela não abre). O dono só entra na zona de entrega com a fuga liberada **e o motor ligado**. Fugir encerra a noite para todos. A saída é o portão do muro norte; a pé ninguém passa.
- **E** entra (só ladrão, de mãos vazias) e desce (parada). O primeiro vai ao volante.
- Motorista: segure **F** por 2,5 s para ligar; **1** primeira, **N** ponto morto, **R** ré; **W** acelera, **S** freia, **A/D** vira.
- Passageiro: **F** assume o volante se estiver vago ou com o motorista desmaiado (os dois trocam de banco).
- Nocauteado desmaia no banco, sem comandos; a Kombi perde velocidade sozinha. O motor e a marcha continuam.
- **E** no desmaiado (o dono também pode mirar na lataria) tira do banco e põe no ombro, como um corpo no chão: dá para levar à cela.
- O motor é o alerta do dono: som 3D, ouvido até 60 m. Com a fuga liberada e o motor ligado o dono pode entrar na zona de entrega.
- Atravessar a saída encerra a noite e soma R$ 200 por ocupante ao saque. Quem ficou não ganha.
- Testar sem entregar tudo: como host, na noite, menu "Liberar fuga (host)" no componente `MatchManager`.

Limitações: mapa plano (sem WheelCollider, altura travada); a Kombi ignora o corpo dos personagens e só empurra o dono abaixo de 3 m/s e o nocauteia acima disso; sons gerados por código; sons e HUD provisórios; não testado com ping (o motorista cliente sente o atraso de ida e volta).

## Atropelamento e polícia
- Kombi a partir de 3 m/s (velocidade relativa) contra o dono nocauteia, um nocaute por contato; devagar só empurra. Parada não faz nada. Ajustes em `VanSettings` > Atropelamento.
- Quando **todos** os ladrões estão presos na noite, começa uma contagem única de 30 s (75 s quando há um só ladrão). Se um escapar (chave ou buraco), ela é cancelada. Se acabar, a polícia leva todos. Com alguém solto não há prazo. Ajustes em `CombatSettings` > Polícia.
- Todos os ladrões sob custódia da polícia encerram a noite. A meta continua valendo: se o saque já a alcançou, os ladrões vencem.
- Cavar leva 60 s: dentro da contagem a colher só resolve com progresso feito antes (vale a noite toda).

## Sala e voz (M3)
Configuração única, por quem é dono do projeto na Unity:
1. `Edit > Project Settings > Services`: entrar na conta e ligar o projeto a um projeto da Unity Cloud.
2. No painel (cloud.unity.com), ativar o **Vivox** nesse projeto.

- A sala usa Lobby + Relay (`MultiplayerService`, sessões): não há mais conexão por IP. Os testes PlayMode continuam em 127.0.0.1, sem os serviços.
- A voz é um canal posicional do Vivox por sala (`VoiceChat`): microfone sempre aberto, sem abafamento por parede, sem grito. O walkie-talkie é um segundo canal não posicional, só dos ladrões (sem chiado no cenário).
- Se a voz falhar, o jogo continua e a HUD mostra "Voz: indisponível".

## Manipulação física
- O objeto continua com física no servidor. `PhysicsHold` é um controlador PD (mola e amortecimento) com teto de força e torque; o dono do personagem só envia direção, distância e rotação (`PlayerGrabber`).
- Sem juntas: rigidez igual para todos, então a massa do Rigidbody define atraso, balanço, se levanta (massa x 9,81 < força máxima) e a velocidade do arremesso (impulso / massa).
- Atraso maior que `holdBreakDistance` por `holdBreakSeconds` (parede no meio, puxão, peso): o objeto escapa.
- Sons são tons gerados em `Sfx` (provisórios).

### Limitações
- Cliente vê o próprio objeto com atraso de ida e volta (sem predição). Não testado com ping.
- Cliente não colide direito com objetos em movimento (cópia cinemática) e não empurra objetos soltos.
- Carga em dupla: o servidor puxa o ponto médio das duas miras, com o dobro da força; se as miras se afastam demais, o ajudante solta. Arrasto e dupla não testados jogando.
- A Kombi não tem caçamba modelada, a "abertura" é a zona no chão.
- Sem contorno (o objeto mirado clareia) e sem som por material.

## Combate
- Todo ataque chama `PlayerStun.ServerKnockOut`; não há vida nem dano acumulado. A vassoura, o chinelo e a Zonzeira saíram.
- Cabeça é o topo da cápsula (acima de `headHeight`), a mesma região para tiro e objeto. Objeto arremessado tem o trajeto testado contra ela a cada passo de física, sem olhar a massa.
- Shotgun: hitscan com chumbos no servidor. Pá: arco varrido no servidor, uma vez por alvo; a carga completa é conferida pelo tempo do servidor.
- Pá e Shotgun são componentes do Player (`OwnerInventory`), com os visuais em `ShovelPivot` e `ShotgunView`.
- Diferente do GDD atual (8, M3): dono nocauteável, sem Zonzeira, sem chinelo e vassoura. A pá é só do dono: os ladrões atacam arremessando objetos.

## Para o Game Designer
| O quê | Onde |
|---|---|
| Velocidade, pulo, gravidade, sensibilidade, alcance | `ScriptableObjects/PlayerSettings` |
| Nocaute, cabeça, pá, shotgun, carregar, debate | `ScriptableObjects/CombatSettings` |
| Tempo de trancar e resgatar, imunidade ao sair | `ScriptableObjects/CombatSettings` > Cela |
| Colher (tempo, ritmo, tapar) e chave (sensibilidade, puxão brusco) | `ScriptableObjects/CombatSettings` > Fuga solo |
| Posição do buraco, cabo, chave, mão (`PoleGrip`) e saída | prefab `Prison/Cell` |
| Forma da vareta e do gancho (a origem é o ponto que encaixa, +Z é a ponta) | prefab `Prison/FishingPole` |
| Forma da chave e onde o gancho pega (filho `Ring`) | prefab `Prison/Key` |
| Posição e tamanho da cela | cena > `Cell`; prefab `Prison/Cell` |
| Noites, durações, meta, tempo de depósito e loja | `ScriptableObjects/MatchSettings` |
| Valor, classe e canto de cada saque | prefabs em `Prefabs/Loot` > `Value`, `Size`, `Crow Seconds` |
| Velocidade carregando médio e grande | `ScriptableObjects/PlayerSettings` > Velocidade carregando |
| Posição e raio da zona da Kombi | cena > `Kombi` |
| Peso de cada objeto | prefabs em `Prefabs/Loot` > Rigidbody `Mass` |
| Força, mola, distância, rotação, arremesso e curva de carga | `ScriptableObjects/PlayerSettings` > Manipulação e Arremesso |
| Ignição, velocidades, direção e som do motor | `ScriptableObjects/VanSettings` |
| Bônus por fuga | `ScriptableObjects/MatchSettings` > Fuga |
| Bancos e pontos de descida | prefab `Van/Van` |
| Posição da Kombi e da saída | cena > `Van` e `EscapeExit` |
| Faixas e bônus de cesta | `ScriptableObjects/MatchSettings` > Cesta na Kombi |
| Cores dos jogadores | prefab `Player` > `PlayerVisual` |
| Posição do corpo carregado no ombro | prefab `Player` > `CarryPoint` |
| Máximo de jogadores, pontos de nascimento | cena > `ConnectionManager` |
| Alcance e queda do volume da voz | cena > `ConnectionManager` > Voz |
| Quais objetos nascem e onde | cena > `LootSpawner` |
| Ping simulado | cena > `NetworkManager` > `Network Simulator` (valores pequenos, ~15 ms, já pesam) |

## Arquitetura
```
Scripts/
  Input/        GameInput: único que conhece o Input System
  Player/       Player (raiz), PlayerMovement, PlayerCamera, PlayerInteraction, PlayerGrabber, PlayerVisual
  Stun/         PlayerStun (nocaute de um golpe e condição), PlayerRagdoll (corpo mole), PlayerCarry
  Weapons/      OwnerInventory, Shovel, Shotgun
  Interaction/  IInteractable, ITool
  Loot/         GrabbableObject, PhysicsHold, Sfx, Kombi (depósito e cesta)
  Prison/       Cell (trancar e resgatar)
  Van/          Van (assentos, ignição, marcha, direção), EscapeExit
  Managers/     ConnectionManager, VoiceChat, LootSpawner, MatchManager (noites e vencedor)
  Network/      OwnerNetworkTransform
  Settings/     PlayerSettingsSO
  UI/           ConnectionUI, Hud/ (um script por widget)
```

## Regras
- Um script por responsabilidade; o objeto principal leva o script com o mesmo nome.
- Lógica na raiz do prefab, aparência em filhos (`Visual`).
- **Autoridade:** o dono move o próprio personagem; o servidor decide todo o resto
  (quem segura o quê). O cliente pede, o servidor valida.
- Estado que quem entra depois precisa ver vai em `NetworkVariable`, não em RPC.
- Coisa nova que se usa com a tecla E implementa `IInteractable`.
- Número de balanceamento vai em ScriptableObject, nunca fixo no código.
- Prefab de rede novo entra em `ScriptableObjects/NetworkPrefabs`.

## Testes
`Window > General > Test Runner > PlayMode`: host e cliente disputando o mesmo objeto, nocaute, carregar e escapar, e a cela (trancar, resgatar, preso desconectando), a fuga solo, a Kombi (depósito único, dono fora) e a manipulação (peso, parede, escapar, impacto e cesta).

## Galinheiro e balde ensaboado
- **Galinhas:** nascem nos `ChickenPoint` do objeto `Coop` da cena (`LootSpawner`). Fuga e valor no prefab `Loot/Chicken`. Não contam para liberar a Kombi.
- **Balde (dono):** **3** na loja compra, **4** põe na mão, arremessar derrama no chão. A poça (`Traps/SoapPuddle`, desenhada com raio 1) derruba quem entrar nela; raio, tempo caído, camada de chão, preço e limite em `MatchSettings` > Loja.
- **Galinha acordada:** no colo do ladrão se debate (mais lento e puxando para os lados), voa pouco e bica quem arremessou. **Tiro ou pá do dono:** desmaia até a partida acabar. Ajustes no prefab `Loot/Chicken` (Chicken Resistance, Arremesso e bicada).

## Cachorro de guarda
`GuardDog` (prefab `Traps/GuardDog`, criado por `MatchManager.Dog.cs`): persegue ladrão em pé na área, derruba e descansa; no colo do ladrão late; arremessado, morde o dono se pousar perto. Levado pelo dono e solto, muda de posto. Raio, velocidades, descanso e desenho no prefab; preço em `MatchSettings` > Loja. Limitação: anda em linha reta com desvio simples, sem navegação: não sobe a escada do porão e pode demorar a contornar construções (volta ao posto sozinho após 10 s preso).

## Mapa sorteado
**Kombi** é o veículo (`Van`); a classe `Kombi` é o círculo de entrega.
`ScriptableObjects/MapSettings`: seed (`fixedSeed`), tamanho e posições fixas, espaçamento, pátio, distâncias do saque, prefabs e pesos. Mudou tamanho ou posição: objeto `Map` > "Ajustar cena ao tamanho" e salvar a cena. Peças em `Prefabs/Map`; a carga visível é o `VanCargo` no prefab `Van/Van`.
A cela fica no porão: o prefab `Prefabs/Map/House` tem o térreo, o porão, as duas escadas, `CellAnchor` (onde a cela vai) e `Ground Holes` (recortes do chão). Se mover parede ou escada, ajuste os dois. Anda-se na `Ramp`; os degraus são só visuais.

## Regras de justiça (POC)
- Partida exige dono e pelo menos um ladrão; se um dos lados sai, ela é cancelada.
- A meta cai 20% por ladrão que falta (de 4) e é fixada no começo de cada noite.
- Saque que passa o muro volta ao lugar de origem. O dono não entra a menos de 8 m da entrega (até a fuga abrir) e não põe armadilha ali.
- Vigiar a cela sem ladrão livre por perto faz o preso cavar 2× mais rápido.
- Quem sai preso e volta na mesma noite volta para a cela.

## Testar sem jogar a partida inteira (host, em Play)
Selecione o `MatchManager` na Hierarchy e abra o menu do componente:
- **Testar galinha de borracha (host):** põe uma na frente de cada ladrão. **E** pega, segurar o botão esquerdo arremessa; ela grita ao bater.
- **Liberar fuga (host):** abre a Kombi (durante a noite).

Walkie-talkie: precisa de sala online (Criar/Entrar), dois ladrões e microfone. O painel do ladrão mostra `RÁDIO: segure V` e, apertado, `NO AR`.

## Densidade do mapa
`ScriptableObjects/MapSettings`: `Density` (0 a 2) multiplica as estruturas e a cobertura; `Structures` diz quais prefabs e quantos;
`Structure Gap` é o vão mínimo; `Structure Grid` espalha uma por quadrado. Prefabs em `Prefabs/Map` (Shed, HayStack, Fence, Well, Tractor).

## Agentes
`Agents/AGENTS.md` (papéis) e `Agents/AGENT_CONFIG.md` (para preencher).

## Dia e noite
`DayNightCycle`, na luz direcional da cena: sol ou lua, céu, luz ambiente e névoa, conforme a fase. Arraste **Free Time** (0 dia, 1 noite) para conferir o cenário; as três aparências são ajustáveis no Inspector.
