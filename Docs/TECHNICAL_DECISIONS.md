# Decisões técnicas

## HUD (31/12/2026)
- uGUI com `Text` legado, o que o projeto já usa; sem migrar para TextMeshPro nem UI Toolkit nesta etapa.
- Um prefab, um script por widget. O código não escreve posição, tamanho nem fonte.
- Widgets consultam o estado 20×/s; só a notificação usa eventos (`OnDeposit`, `OnLostGrip`, `OnHit`).
  Os sistemas de jogo não publicam eventos para o resto, e criá-los só para a HUD mexeria em regra de rede.
- Canvas em modo `Expand` sobre 1280x720: nada é cortado em 16:9 nem ultrawide.
- O dono passa a receber por escrito o alerta do motor que antes só ouvia.

## Tempos (31/12/2026)
| Espera | Antes | Depois | Tipo |
|---|---|---|---|
| Preparação | 30 s | 20 s | gameplay (o dono arma sinos) |
| Resultados | 20 s | 10 s | interface |
| Loja | 60 s | 35 s | interface/decisão |

Diferem do GDD (30 e 60 s). Ajuste em `ScriptableObjects/MatchSettings`. Nocaute, recuperação, prisão de 30 s,
recarga e carga da pá não mudaram. Carregamento técnico (Relay) não mudou; agora mostra o tempo passado.

## Descoberta sem instruções (31/12/2026)
- A HUD mostra controles (`[E]`, `[Segure E]`), nunca a solução. Pedido do usuário; vale sobre o texto de ajuda do GDD.
- Cavar: toda batida raspa, a certa soa funda e um tique marca a próxima. Sons só locais: o dono não ouve.
- Cabeçada ignora imunidade, cela e fase (`ServerKnockOut(..., thrownAtHead: true)`); pá, Shotgun e Kombi não.
- Preso desmaiado não pode ser carregado, senão sairia pela grade no ombro de um colega.

## Mapa sorteado (31/12/2026)
Só a seed vai pela rede; cada máquina monta construções e cobertura (não são objetos de rede). Saque continua criado pelo servidor. Posições sorteadas com vão mínimo e conferidas numa grade de 1 m.
Milho deita por código em cada tela (um componente por canteiro), sem rede. A carga da Kombi vem de uma lista de valores sincronizada pela área de entrega.
O porão é parte do prefab da casa. O chão da cena é substituído em tempo de execução por pedaços que contornam os recortes; a cela continua sendo o objeto de rede da cena e cada máquina a posiciona pela seed.

## POC (31/12/2026)
- Meta fixada no início de cada noite, -20% por ladrão ausente: sair no fim da noite não baixa a meta já valendo.
- Polícia com um só ladrão: 75 s, para dar tempo de cavar.
- Walkie-talkie: canal Vivox extra, transmitindo nos dois canais enquanto V está apertado.
- Carrinho como item de equipe da partida, sem física própria: objeto a mais na rede não mudaria a jogada.
- Reconexão: identidade pelo PlayerId no payload de conexão; suficiente para jogo entre amigos, não é antitrapaça.

## Fuga por valor mínimo (31/12/2026)
- Pedido do usuário; substitui "entregar todo o saque" (GDD M8). O `GDD.md` não foi alterado: proposta é atualizar o texto lá.
- Conta o saque entregue **na noite**, sem bônus de cesta. Acumulado da partida abriria a fuga já no início das noites 2 e 3.
- Recompensa extra: o `escapeBonus` que já existia (R$ 200 por fugitivo, no saque). Nenhum valor novo foi criado.
- O dono só entra na entrega com o motor ligado: com a liberação cedo, ele ficaria parado em cima da Kombi a noite toda.

## Estruturas extras do mapa (31/12/2026)
- Lista separada das construções obrigatórias: casa, garagem e celeiro mantêm as regras antigas; as extras só enchem o mapa.
- Uma por quadrado de uma grade 5×5, para não sobrar canto vazio.

## Correções da auditoria (01/01/2027)
- Balde: o prefab tinha salvo o mesmo `GlobalObjectIdHash` do caixote. O teste lê o arquivo, porque o Editor recalcula o valor em memória.
- `InspectorCheck`: um método único avisa campo `[SerializeField]` vazio (`OnValidate` em Player, CellEscape, MapGenerator e MatchManager).
  MapGenerator e MatchManager só avisam em cena, onde as referências são ligadas.
- Sessão nova reaproveita `ServerResetShop`: campo novo de loja ou armadilha se zera num lugar só.
- Comandos da Kombi: enviados quando mudam e reenviados a cada 0,05 s, o que cobre pacote perdido sem enviar a cada frame.
- Som do motor: `AudioSource` no prefab da Kombi (volume e alcance no Inspector); só o clipe continua gerado por código.

## Impacto do arremesso (01/01/2027)
- `ThrownImpact` (classe C# comum, só no servidor) cuida do voo: até quando é perigoso, onde tocou e quem acertou.
  `GrabbableObject` continua dono da rede e do som. Sem componente novo, para não mexer em nenhum prefab.

## Direção de arte: low poly estilo PS1 (02/01/2027)
- Quem decidiu: usuário.
- Decisão: low poly com efeitos retrô de PS1. Detalhes em `Agents/AGENT_CONFIG.md`.
- Por quê: identidade visual pretendida. O GDD diz "low poly quente"; proposta é acrescentar o estilo PS1 lá.
- Como verificar: capturas antes e depois de cada efeito, sem perder a leitura do saque e dos jogadores.

## PS1, efeito 1: baixa resolução (02/01/2027)
- `Assets/Settings/PC_RPAsset`: Render Scale 0,33 (cerca de 356 linhas em 1080p) e Upscaling Filter Point. Ajustável no Inspector, sem código.
- A interface é desenhada por cima, na resolução da tela, para o texto continuar nítido.
- Intensidade 0,33 aprovada pelo usuário (02/01/2027). Capturas: `Screenshots/ps1_resolucao_*`.

## PS1, efeito 2: texturas pixeladas (02/01/2027)
- `Textures/Grass`, `Soil`, `Planks`: 64x64, cinza, sem filtro, geradas por código. A cor vem do material.
- Shader `Shaders/PS1Triplanar`: projeta a textura pelo mundo, porque chão e caminhos são cubos esticados. Metros por repetição no material.
- Aplicado em `Floor`, `Dirt` e `CoopWood`. Só em cenário parado: em objeto que se move a textura escorrega.
- Aparência aprovada pelo usuário ao pedir o commit (02/01/2027). Capturas: `Screenshots/ps1_texturas_*`.

## Dia, noite e névoa (02/01/2027)
- Quem decidiu: usuário (ciclo e névoa leve). Valores aprovados pelo usuário ao pedir o commit.
- Decisão: `Scripts/Map/DayNightCycle.cs` na luz direcional. Só visual, sem rede: cada máquina calcula pela fase e por `SecondsLeft`.
- Horários: preparação anoitece; noite fechada, amanhecendo nos últimos 30 s; resultados e loja de dia; fora da partida vale `Free Time` (padrão: noite).
- Névoa: a do próprio URP (exponencial), sem partículas. Cores, altura da lua e densidade no Inspector.
- Como verificar: arrastar `Free Time` no Inspector; capturas em `Screenshots/ciclo_*`.
- Troncos usam `Materials/Bark`; o caixote do galpão usa `Materials/Crate`.
