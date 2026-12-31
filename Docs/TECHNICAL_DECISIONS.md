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
