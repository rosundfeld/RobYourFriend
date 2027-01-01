# ROB YOUR FRIEND (na v1: "Ladrão de Galinha")
## GDD: primeira versão (v1) e revisão crítica

> **Este arquivo é histórico.** Para implementar, use somente `GDD.md` (versão consolidada). A v1 fica aqui para mostrar o que a revisão mudou e por quê.

**Marcadores:** **[D]** definido no briefing · **[S]** sugestão de design · **[H]** hipótese a testar · **[P]** decisão técnica pendente

---

# Parte A: primeira versão

## 1. Visão geral
| Item | Definição |
|---|---|
| Gênero | Multiplayer assimétrico 4 contra 1, comédia física [D] |
| Câmera | Primeira pessoa [D] |
| Visual | Cartoon / low poly [D] |
| Cenário | Sítio no interior do Brasil [S] |
| Partida | 3 noites, cerca de 30 min [H] |
| Plataforma | PC [S] |

## 2. High Concept
"Quatro trapalhões invadem um sítio à noite. Um dono armado de chinelo tenta impedir. Ninguém tem coordenação motora."

## 3. Pilares
1. **Todo erro vira história.** Falhar precisa ser tão engraçado quanto acertar.
2. **Controle responde, corpo exagera.** O input é preciso; a consequência é física.
3. **Barulho é informação.** Voz, objetos e animais entregam posições.
4. **Ninguém assiste.** Preso, caído ou carregado, sempre há algo a fazer.
5. **O dono é esperto, não superpoderoso.**

## 4. Público-alvo
Grupos de amigos de 16 a 30 anos que jogam party/co-op no PC, sessões de 20 a 40 min, e criadores de conteúdo. [H] Secundário: desconhecidos via lobby.

## 5. Gameplay Loop
- **Momento (segundos):** mover, pegar, ouvir, fugir, cair, levantar.
- **Noite (minutos):** invadir, roubar, ser perseguido, capturar/resgatar, contar o saque.
- **Partida:** 3 noites com loja entre elas, rumo à meta cumulativa.

## 6. Estrutura das partidas
| Etapa | Duração [H] | Motivo |
|---|---|---|
| Loja | 60 s | Decidir sem esfriar o ritmo |
| Preparação (dono arma, ladrões observam de fora) | 30 s | Cria plano e antecipação |
| Noite (invasão, roubo, defesa, captura, resgate) | 8 min | Espaço para 2 ou 3 ondas de tensão |
| Encerramento e recompensas | 20 s | Replay dos momentos e placar |

## 7. Mecânicas principais
Correr, pular, agachar, pegar, arremessar, carregar em dupla, empurrar, abrir/trancar, nocautear, carregar gente, prender, resgatar.

## 8. Física e Ragdoll
Cápsula responsiva para andar; Ragdoll só em eventos (golpe, queda, armadilha, objeto pesado). Medidor de **Zonzeira** de 0 a 100: ao encher, nocaute de **10 s**. [H]

## 9. Roubo
Objetos com valor, peso e fragilidade. Conta quando entra na **Kombi** dos ladrões, parada fora da porteira. Dano reduz o valor.

## 10. Captura e prisão
Dono usa **chinelo arremessável** (precisa buscar de volta) e **vassoura**. Nocauteado pode ser agarrado, carregado (um por vez) e trancado no quartinho. Fuga por resgate externo, por grampo escondido ou automática após **90 s**. [H]

## 11. Economia
Dinheiro da meta (o que foi roubado) é separado do dinheiro de compras.
- Ladrões, por noite: `200 + 35% do roubado`
- Dono, por noite: `300 + 15% do que ficou + 5% do roubado (seguro) + 50 por ladrão capturado (1ª vez na noite)`

O dono sempre ganha menos a cada real roubado (−0,10), então deixar roubar nunca compensa.

## 12. Melhorias
Seis por lado, com limite de slots (detalhe no `GDD.md`).

## 13. Condições de vitória
Ladrões vencem se somarem **R$ 5.000** em 3 noites; senão vence o dono. Se os 4 ficarem presos ao mesmo tempo, **a noite acaba na hora**.

## 14. Level design
Sítio de cerca de 80×80 m: casa, celeiro, galinheiro, garagem, depósito, horta, 3 entradas, cela ao lado da casa, Kombi fora.

## 15. Experiência multiplayer
Voz por proximidade para todos. Ladrões podem combinar por fora (Discord). Reconexão em 90 s.

## 16. Direção artística
Low poly quente, proporções de boneco de pano, noite azul com luzes amarelas.

## 17. MVP
Movimento, rede para 5, objetos, Ragdoll, chinelo, carregar, cela, resgate, 3 noites, loja.

## 18. Especificações
Servidor autoritativo com host; detalhes no `GDD.md`.

## 19. Testes
5 jogadores, sessões de 2 partidas, medir taxa de vitória, tempo preso e risadas.

## 20. Riscos e balanceamento
Física em rede, proprietário sobrecarregado, cela frustrante.

---

# Parte B

## 21. Revisão crítica (Game Design Director)

**Veredito: aprovado com cortes e correções. A v1 não deve ser implementada como está.**

| Pergunta | Avaliação |
|---|---|
| É divertido? | Potencial alto, ainda não provado. A diversão está em carregar, resgatar e gritar; testar isso primeiro. |
| É original? | O gênero não é novo (4×1 e co-op de saque físico existem). O que diferencia: sítio brasileiro, chinelo, animais dedo-duro, preso que puxa pé. |
| Dono tem chance justa? | Incerto. Contra 4 vozes e 4 rotas, falta informação. |
| Ladrões cooperam? | Sim, se objetos pesados e resgate exigirem dupla. |
| Prisão frustra? | Sim na v1: 90 s é tempo demais parado. |
| Física contribui? | Sim, se for consequência; não se tirar controle o tempo todo. |
| Economia tem exploit? | Fórmula monotônica, mas a meta pode ficar decidida antes da noite 3. |
| Estratégia dominante? | Dono acampar a Kombi ou a cela. |
| Repetitivo? | Após 5 a 10 partidas, sem variação de saque e rota. |
| Escopo do protótipo? | Grande demais: loja e 12 melhorias não validam a diversão central. |

### Os dez maiores riscos
Gravidade (G) e probabilidade (P): A = alta, M = média, B = baixa.

| # | Risco | G | P | Impacto | Solução | Como validar |
|---|---|---|---|---|---|---|
| 1 | Física e Ragdoll dessincronizados | A | A | "Peguei e não peguei"; quebra confiança | Sincronizar só o quadril; membros locais; agarrar validado no servidor | Teste com 120 ms e 2% de perda: erro do corpo < 0,5 m |
| 2 | Cela tira o jogador do jogo | A | A | Abandono | Resgate com várias rotas; chave na parede, colher, puxar o pé | Preso em média < 30% da noite |
| 3 | Dono sobrecarregado | A | M | Ninguém quer ser dono | Sinais de informação (sino, ganso, rádio que vaza) | Nota de diversão do dono ≥ 4/5; vitória 40–60% |
| 4 | Dono acampa Kombi ou cela | A | A | Jogo estático | Kombi intocável em 1 de 3 pontos; fuga 2× mais rápida se o dono acampa | Telemetria: tempo do dono a menos de 8 m da cela |
| 5 | Discord anula a assimetria | M | A | Dono perde a escuta | Walkie-talkie no jogo com chiado audível; comunicação tem graça própria | Comparar partidas com e sem voz externa |
| 6 | Escopo | A | A | Protótipo nunca testado | P0 sem loja nem melhorias | P0 jogável no primeiro marco |
| 7 | Stunlock e captura fácil | A | M | Frustração | Dano de Zonzeira exige combo; imunidade ao levantar | Nenhuma Zonzeira acumulada durante a imunidade |
| 8 | Partida decidida cedo | M | M | Noite 3 sem tensão | Valor por noite crescente e Galo de Ouro na noite 3 | % de partidas decididas antes da noite 3 < 30% |
| 9 | Fim abrupto ao prender 4 | M | M | Anticlímax | Contagem "Arrastão" de 30 s com última chance | Frequência de fugas no Arrastão: 20–40% |
| 10 | Repetição | M | A | Baixa retenção | Saque sorteado, pontos de Kombi | Grupo pede revanche na 3ª sessão |

### Mudanças incorporadas
| Tema | v1 | Consolidado | Motivo |
|---|---|---|---|
| Nocaute | 10 s | 8 s | Menos tempo sem controle |
| Cela | Soltura após 90 s | Resgate ou fuga solo (chave, colher); sem soltura por tempo | Feedback do criador: salvar o amigo é a graça e o preso precisa ter o que fazer |
| Noite | 8 min | 7 min | Ritmo |
| Mapa completo | 80×80 m | 60×60 m | A cela precisa ficar ao alcance antes de a barra de debate encher |
| 4 presos | Fim imediato | Arrastão de 30 s | Risco 9 |
| Noite 3 | Igual às outras | Galo de Ouro | Risco 8 |
| Kombi | Ponto fixo | 3 pontos, escolhidos pelos ladrões | Risco 4 |
| Voz | Discord tolerado | Walkie-talkie que vaza | Risco 5 |
| MVP | Com loja | Sem loja nem melhorias em P0 | Risco 6 |

A versão consolidada (item 22) e os próximos passos (item 23) estão em **`GDD.md`**.
