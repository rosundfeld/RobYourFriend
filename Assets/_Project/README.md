# Rob your Friend: guia do projeto

## Como jogar o M0
1. Abrir `Scenes/Game.unity` e apertar Play.
2. Segundo jogador: `Window > Multiplayer > Play Mode`, ativar um Virtual Player.
3. Em uma janela "Criar partida (Host)", na outra "Entrar".

Controles: WASD, mouse, Shift corre, Espaço pula, E pega/solta, Esc libera o cursor.

## Para o Game Designer
| O quê | Onde |
|---|---|
| Velocidade, pulo, gravidade, sensibilidade, alcance | `ScriptableObjects/PlayerSettings` |
| Cores dos jogadores | prefab `Player` > `PlayerVisual` |
| Máximo de jogadores, porta, pontos de nascimento | cena > `ConnectionManager` |
| Quais objetos nascem e onde | cena > `LootSpawner` |
| Ping simulado | cena > `NetworkManager` > `Network Simulator` (valores pequenos, ~15 ms, já pesam) |

## Arquitetura
```
Scripts/
  Input/        GameInput: único que conhece o Input System
  Player/       Player (raiz), PlayerMovement, PlayerCamera, PlayerInteraction, PlayerVisual
  Interaction/  IInteractable
  Loot/         GrabbableObject
  Managers/     ConnectionManager, LootSpawner
  Network/      OwnerNetworkTransform
  Settings/     PlayerSettingsSO
  UI/           ConnectionUI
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
`Window > General > Test Runner > PlayMode`: host e cliente disputando o mesmo objeto.
