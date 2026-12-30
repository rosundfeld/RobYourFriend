# Rob your Friend: guia do projeto

## Como jogar
1. Abrir `Scenes/Game.unity` e apertar Play.
2. Segundo jogador: `Window > Multiplayer > Play Mode`, ativar um Virtual Player.
3. Em uma janela "Criar partida (Host)", na outra "Entrar".

Marque "Jogar como Dono" antes de criar ou entrar (um dono por partida).

Controles: WASD, mouse, Shift corre, Espaço pula, E pega/solta/agarra, Esc libera o cursor (e mostra o botão "Desconectar").
Dono: botão esquerdo joga o chinelo, direito dá vassourada. Para agarrar um ladrão caído é preciso estar de mãos vazias.
Ladrão carregado: alterne A e D para escapar.
Cela (canto noroeste): o dono larga o ladrão dentro, sai e segura E na porta para trancar. Um ladrão livre, de mãos vazias, segura E na porta para soltar todos.
Fuga solo (preso): **E** no buraco pega a colher e cada clique no ritmo (0,8 s) cava; 60 s de trabalho, somados até amanhecer. Com o buraco aberto, E nele sai. **E** no cabo de rodo pesca a chave: leve o gancho até a argola com o mouse e puxe devagar para baixo; puxão brusco derruba a chave por 5 s. E de novo larga a atividade. O dono segura E no monte de terra para desfazer metade do buraco.
Partida: o host aperta **Enter**. São 3 noites com preparação (ladrões parados) e 7 min cada. Os ladrões vencem ao bater a meta; o dono, se as 3 noites acabarem antes. Sem apertar Enter o jogo fica livre.
Kombi (canto sudeste): saque solto inteiro na zona por 1 s é depositado e some. Meta: R$ 5.000. O dono não entra na zona.
Chinelo que ficar 10 s na zona da Kombi ou na cela trancada volta para a mão do dono.

Testar o Ragdoll sozinho: como ladrão e host, em Play, no componente `PlayerStun` do seu Player use o menu "Testar nocaute (host)".

## Para o Game Designer
| O quê | Onde |
|---|---|
| Velocidade, pulo, gravidade, sensibilidade, alcance | `ScriptableObjects/PlayerSettings` |
| Zonzeira, nocaute, chinelo, vassoura, carregar, debate | `ScriptableObjects/CombatSettings` |
| Tempo de trancar e resgatar, imunidade ao sair | `ScriptableObjects/CombatSettings` > Cela |
| Colher (tempo, ritmo, tapar) e chave (sensibilidade, puxão brusco) | `ScriptableObjects/CombatSettings` > Fuga solo |
| Posição do buraco, cabo, chave, mão (`PoleGrip`) e saída | prefab `Prison/Cell` |
| Forma da vareta e do gancho (a origem é o ponto que encaixa, +Z é a ponta) | prefab `Prison/FishingPole` |
| Forma da chave e onde o gancho pega (filho `Ring`) | prefab `Prison/Key` |
| Posição e tamanho da cela | cena > `Cell`; prefab `Prison/Cell` |
| Noites, durações, meta e tempo de depósito | `ScriptableObjects/MatchSettings` |
| Valor de cada saque (caixa 200, barril 400) | prefabs em `Prefabs/Loot` > `Value` |
| Posição e raio da zona da Kombi | cena > `Kombi` |
| Cores dos jogadores | prefab `Player` > `PlayerVisual` |
| Posição do corpo carregado no ombro | prefab `Player` > `CarryPoint` |
| Máximo de jogadores, porta, tempo de busca ao entrar, pontos de nascimento | cena > `ConnectionManager` |
| Quais objetos nascem e onde | cena > `LootSpawner` |
| Ping simulado | cena > `NetworkManager` > `Network Simulator` (valores pequenos, ~15 ms, já pesam) |

## Arquitetura
```
Scripts/
  Input/        GameInput: único que conhece o Input System
  Player/       Player (raiz), PlayerMovement, PlayerCamera, PlayerInteraction, PlayerVisual
  Stun/         PlayerStun (Zonzeira e condição), PlayerRagdoll (corpo mole), PlayerCarry
  Owner/        OwnerAttack, Slipper, BroomVisual
  Interaction/  IInteractable
  Loot/         GrabbableObject, Kombi (depósito)
  Prison/       Cell (trancar e resgatar)
  Managers/     ConnectionManager, LootSpawner, MatchManager (noites e vencedor)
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
`Window > General > Test Runner > PlayMode`: host e cliente disputando o mesmo objeto, nocaute, carregar e escapar, e a cela (trancar, resgatar, preso desconectando), a fuga solo, e a Kombi (depósito único, dono fora).
