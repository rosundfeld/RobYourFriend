# Rob your Friend: guia do projeto

## Como jogar
1. Abrir `Scenes/Game.unity` e apertar Play.
2. Segundo jogador: `Window > Multiplayer > Play Mode`, ativar um Virtual Player.
3. Em uma janela "Criar partida (Host)", na outra cole o código da sala e clique em "Entrar" (o código é copiado sozinho ao criar e aparece no alto do texto do HUD). Precisa de internet.

Marque "Jogar como Dono" antes de criar ou entrar (um dono por partida).

Controles: WASD, mouse, Shift corre, Espaço pula, E pega/solta/agarra; com um objeto: segurar o botão esquerdo carrega o arremesso, **R** + mouse gira, roda do mouse aproxima ou afasta. Esc libera o cursor (e mostra o botão "Desconectar").
Combate: **um golpe válido nocauteia** (3 s caído, 1 s levantando, 1 s de imunidade). Quem cai solta o que segura. O dono também cai, mas não é carregado.
- **Ferramentas do dono:** **1** pá, **2** Shotgun. São permanentes: ninguém rouba, larga ou deposita. Somem da mão enquanto ele está nocauteado, carregando alguém ou segurando um objeto (trocar de slot solta o objeto).
- **Pá:** segure o esquerdo para carregar (1,5 s) e solte para golpear na horizontal. Só a carga completa nocauteia; incompleta só empurra.
- **Shotgun:** esquerdo atira, **R** recarrega (3 s). Um tiro por recarga; trocar de ferramenta ou cair no meio perde a recarga e não devolve munição. Recomeça carregada a cada noite.
- **Objeto arremessado:** na cabeça sempre nocauteia; no corpo só se pesar 5 kg ou mais (os leves empurram). Só o primeiro toque depois do arremesso conta.
- Para agarrar um ladrão caído, o dono só precisa estar sem objeto na mão.
Ladrão carregado: alterne A e D para escapar.
Cela (canto noroeste): o dono larga o ladrão dentro, sai e segura E na porta para trancar. Um ladrão livre, de mãos vazias, segura E na porta para soltar todos.
Fuga solo (preso): **E** no buraco pega a colher e cada clique no ritmo (0,8 s) cava; 60 s de trabalho, somados até amanhecer. Com o buraco aberto, E nele sai. **E** no cabo de rodo pesca a chave: leve o gancho até a argola com o mouse e puxe devagar para baixo; puxão brusco derruba a chave por 5 s. E de novo larga a atividade. O dono segura E no monte de terra para desfazer metade do buraco.
Partida: o host aperta **Enter**. São 3 noites com preparação (ladrões parados) e 7 min cada. Os ladrões vencem ao bater a meta; o dono, se as 3 noites acabarem antes. Sem apertar Enter o jogo fica livre.
Kombi (canto sudeste): saque solto inteiro na zona por 1 s é depositado e some. Arremesso cujo **primeiro toque** é dentro da zona é cesta: fica preso na zona e ganha bônus pela distância (>3 m 5%, >8 m 10%, >15 m 20%). Meta: R$ 5.000. O dono não entra na zona.

Testar o Ragdoll sozinho: como ladrão e host, em Play, no componente `PlayerStun` do seu Player use o menu "Testar nocaute (host)".

## Sala e voz (M3)
Configuração única, por quem é dono do projeto na Unity:
1. `Edit > Project Settings > Services`: entrar na conta e ligar o projeto a um projeto da Unity Cloud.
2. No painel (cloud.unity.com), ativar o **Vivox** nesse projeto.

- A sala usa Lobby + Relay (`MultiplayerService`, sessões): não há mais conexão por IP. Os testes PlayMode continuam em 127.0.0.1, sem os serviços.
- A voz é um canal posicional do Vivox por sala (`VoiceChat`): microfone sempre aberto, sem abafamento por parede, sem grito e sem walkie-talkie.
- Se a voz falhar, o jogo continua e o HUD mostra "Voz: indisponível".

## Manipulação física
- O objeto continua com física no servidor. `PhysicsHold` é um controlador PD (mola e amortecimento) com teto de força e torque; o dono do personagem só envia direção, distância e rotação (`PlayerGrabber`).
- Sem juntas: rigidez igual para todos, então a massa do Rigidbody define atraso, balanço, se levanta (massa x 9,81 < força máxima) e a velocidade do arremesso (impulso / massa).
- Atraso maior que `holdBreakDistance` por `holdBreakSeconds` (parede no meio, puxão, peso): o objeto escapa.
- Sons são tons gerados em `Sfx` (provisórios).

### Limitações
- Cliente vê o próprio objeto com atraso de ida e volta (sem predição). Não testado com ping.
- Cliente não colide direito com objetos em movimento (cópia cinemática) e não empurra objetos soltos.
- Sem carga em dupla; sem classe "média" (hoje caixa 2 kg e barril 18 kg); a Kombi não tem caçamba modelada, a "abertura" é a zona no chão.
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
| Noites, durações, meta e tempo de depósito | `ScriptableObjects/MatchSettings` |
| Valor de cada saque (caixa 200, barril 400) | prefabs em `Prefabs/Loot` > `Value` |
| Posição e raio da zona da Kombi | cena > `Kombi` |
| Peso de cada objeto | prefabs em `Prefabs/Loot` > Rigidbody `Mass` |
| Força, mola, distância, rotação, arremesso e curva de carga | `ScriptableObjects/PlayerSettings` > Manipulação e Arremesso |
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
  Managers/     ConnectionManager, VoiceChat, LootSpawner, MatchManager (noites e vencedor)
  Network/      OwnerNetworkTransform
  Settings/     PlayerSettingsSO
  UI/           ConnectionUI, PlayerHUD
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
