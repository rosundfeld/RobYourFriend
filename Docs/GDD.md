# ROB YOUR FRIEND
## Game Design Document consolidado (v2) para o primeiro protótipo

Nome do jogo: **Rob your Friend**. Este é o **único documento de implementação**. A v1 e a revisão crítica estão em `GDD-v1-e-revisao.md`.

**Marcadores**
- **[D]** Definido no briefing.
- **[S]** Sugestão de design (vale como regra até ser trocada).
- **[H]** Hipótese numérica: deve ficar em arquivo de configuração e ser testada.
- **[P]** Decisão técnica pendente.

**Regra para o programador:** todo número marcado [H] vem da [Tabela de constantes](#tabela-de-constantes). Nenhum fica fixo no código.

## Decisões atuais (31/12/2026) [D]
Onde o texto abaixo disser outra coisa, **vale esta seção**.

**Combate**
- Um golpe válido nocauteia (3 s caído, 1 s levantando, 1 s de imunidade). Sem Zonzeira, chinelo ou vassoura.
- Dono com inventário permanente: pá (só a carga completa nocauteia) e Shotgun (um tiro por recarga).
- Ladrões atacam arremessando objetos; na cabeça sempre nocauteia. O dono cai, mas não é carregado.

**Cabeçada (vale sobre a imunidade das seções 8 e 10)**
- Objeto arremessado na cabeça atordoa **sempre**: dono, ladrões e quem jogou (ricochete ou para cima), mesmo imune, preso ou levantando, até o objeto parar.
- No corpo, só o primeiro toque conta. Pá, Shotgun e Kombi continuam respeitando imunidade e cela.
- Preso desmaiado não pode ser carregado.

**Descoberta e UX (vale sobre os textos de ajuda deste documento)**
- O jogo ensina os controles, nunca as soluções. Sem tutorial, sem texto dizendo como fugir, carregar ou usar um objeto, sem destacar o próximo item.
- Na tela: `[E]`, `[Segure E]`, valor do objeto e "PESADO".
- A pista está no cenário: colher, terra e riscos na cela; rastro de pneus da Kombi até o portão.
- A resposta vem em som e movimento: a colher raspa sempre, a batida certa soa funda e um tique marca a próxima; o objeto pesado raspa ao ser arrastado; o gancho e a chave tilintam.
- Toda mecânica nova: dá para perceber olhando? responde quando se tenta? funciona igual em todo lugar?

**Saque**
- 10 objetos por noite somando R$ 3.000: 5 pequenos (150), 3 médios (350) e 2 grandes (600). Na noite 3, mais o Galo de Ouro (2.000).
- Velocidade carregando: pequeno 100%, médio 80%, grande 30% sozinho (arrasta) e 60% em dupla. O dono não ajuda a carregar.

**Fuga de Kombi**
- Entregar todo o saque da noite libera a Kombi. A única saída é o portão do muro; a pé ninguém passa.
- Um motorista e três passageiros. Ligar (segurar F), engatar (1, N, R) e dirigir. O motor é o alerta do dono.
- Atravessar a saída encerra a noite e soma R$ 200 ao saque por ocupante. Quem ficou não ganha.
- Ocupante nocauteado desmaia no banco; pode ser tirado dali (E) e carregado como um corpo no chão.
- A Kombi a 3 m/s ou mais nocauteia o dono.

**Polícia (substitui o Arrastão)**
- Com todos os ladrões presos, começa uma contagem única de 30 s. Se um escapar, ela é cancelada.
- Se o tempo acabar, a polícia leva todos e a noite termina. Com alguém solto não há prazo.

**Vitória**
- A meta de R$ 5.000 é conferida **no fim da noite** (fuga, polícia ou amanhecer). Se foi atingida, os ladrões vencem; se a 3ª noite acabar antes, o dono.

**Galinheiro e balde (P1)**
- 3 galinhas por noite, R$ 400 cada, fora dos 10 objetos: **não** são exigidas para liberar a fuga. Fogem de quem chega a 3 m, a 4,5 m/s (mais que andar, menos que correr), cacarejam ao fugir e ao serem pegas.
- Balde ensaboado (dono, R$ 150, até 2): o dono tira da loja para a mão (4) e arremessa; vira uma poça de 2,5 m de raio presa ao chão, a partida toda. Quem **entra** nela escorrega por 2 s (andando ou correndo), o dono inclusive.
- Galinha acordada: no colo do ladrão se debate (30% mais lento, puxa para os lados), arremessada voa uns 3 m e bica quem jogou se ele estiver perto. O dono a desmaia com tiro ou pazada: fica mole, muda e fácil de levar até a partida acabar.
- Galinha de borracha: passou para **P1b**, depois de validar as galinhas de verdade.
- Panela na cabeça e segundo chinelo perderam o sentido com o combate de um golpe.

**Cachorro de guarda (P1, substitui o ganso)**
- O dono compra na loja (tecla 4, R$ 350, um por partida) e solta com 5; ali fica o posto. Vale a partida toda e volta ao posto a cada noite.
- Ladrão em pé, à vista e a até 10 m do posto é perseguido a 5 m/s (mais que andar, menos que correr) e derrubado. Depois disso o cachorro descansa 15 s.
- Pode ser carregado (conta como objeto médio). No colo de ladrão late sem parar: é o alarme. O dono muda o posto levando e soltando.
- Arremessado, morde o dono se pousar a até 2 m dele. Tiro e pá do dono não o afetam. Não é saque.
- Números ajustáveis no prefab `Traps/GuardDog`.

**Mapa 100×100 sorteado (vale sobre a seção 14)**
- Cada partida sorteia um mapa (seed). Casa, garagem, celeiro, galinheiro e o pátio de manobra (20×20) mudam de lugar; caixotes e árvores são sólidos, o milharal é atravessável e deita quando a Kombi passa.
- Construções com pelo menos 12 m entre si, ligadas à casa por caminhos de terra.
- Fixos: muro, portão a nordeste, Kombi e área de entrega no canto sudeste. Os ladrões começam junto da Kombi; o dono, na porta de casa.
- Casa e garagem ficam a 48 m ou mais da área de entrega; o resto do saque, a mais de 25 m.
- A Kombi só pode ser dirigida depois de todo o saque entregue: ela não é reposicionada durante o roubo.
- Saque entregue no círculo aparece empilhado em miniatura na traseira da **Kombi** (o veículo), visível para todos.
- Animais: só os do GDD (galinhas e o cachorro de guarda). Sem vacas, cavalos ou ovos até serem definidos aqui.

**Cela no porão da casa (vale sobre as seções 14 e o "cela no centro" do mapa sorteado)**
- A cela fica no porão (-3 m) da casa, que nasce a até 6 m do centro e gira com o mapa.
- Duas entradas abertas para o mesmo porão: alçapão com escada dentro da casa e entrada de porão na parede leste. Não há portas com tranca nem nova interação.
- Regras de trancar, resgatar, cavar e pescar a chave não mudaram. O buraco da colher sai dentro do porão, fora da grade.
- O dono começa na porta de casa. Demais construções a no máximo 40 m da casa.

**Do P0, ficou sem implementar:** puxar o pé, vigília 2×, três pontos de Kombi, canecas, Derrubado e Desequilibrado, empurrão, agachar, fôlego, tapa para acordar, objetos frágeis.

## Índice
1. Visão geral · 2. High Concept · 3. Pilares · 4. Público · 5. Gameplay Loop · 6. Estrutura · 7. Mecânicas · 8. Física · 9. Roubo · 10. Captura e prisão · 11. Economia · 12. Melhorias · 13. Vitória · 14. Level Design · 15. Multiplayer · 16. Arte e humor · 17. MVP · 18. Especificações · 19. Testes · 20. Riscos · 23. Próximos passos

---

## 1. Visão geral
| Item | Definição |
|---|---|
| Gênero | Multiplayer assimétrico 4×1, comédia física [D] |
| Jogadores | 5 online: 4 ladrões, 1 dono [D] |
| Câmera | Primeira pessoa [D] |
| Visual | Cartoon / low poly [D] |
| Cenário | Sítio no interior do Brasil, à noite [S] |
| Partida | 3 noites, 25 a 28 min [H] |
| Plataforma | PC (teclado e mouse) [S] |

## 2. High Concept
**Quatro trapalhões tentam limpar um sítio. O dono tem um chinelo, um cachorro e zero paciência.**

## 3. Pilares de design
1. **Todo erro vira história.** Falhar rende tanto quanto acertar.
2. **O controle responde, o corpo exagera.** Input preciso, consequência física.
3. **Barulho é informação.** Voz, louça, galinha e rádio entregam posições.
4. **Ninguém só assiste.** Caído, carregado ou preso, há algo a fazer.
5. **O dono vence por esperteza**, não por ser mais forte e rápido.

Teste de qualquer ideia nova: ela cria interação entre jogadores? Se só muda um número, fica de fora.

## 4. Público-alvo [H]
Grupos de amigos de 16 a 30 anos que jogam co-op/party no PC, em sessões de 20 a 40 min; criadores de conteúdo. Secundário: desconhecidos em lobby público (pós-MVP).

## 5. Gameplay Loop
```
SEGUNDOS  mover → pegar → fazer barulho → ser ouvido → fugir/cair → levantar
MINUTOS   invadir → levar à Kombi → perseguição → captura → resgate
PARTIDA   noite 1 → loja → noite 2 → loja → noite 3 (Galo de Ouro) → vencedor
```

## 6. Estrutura das partidas

| # | Etapa | Duração [H] | O que acontece | Por quê |
|---|---|---|---|---|
| 1 | Loja (noites 2 e 3) | 60 s | Cada lado compra | Curta para não esfriar |
| 2 | Preparação | 30 s | Dono posiciona armadilhas; ladrões escolhem o ponto da Kombi e planejam | Antecipação |
| 3 | Início | 3 s | Porteira libera, grilos e rádio | Marco claro |
| 4 | Invasão | livre | Ladrões procuram saque; o saque é sorteado | Exploração |
| 5 | Roubo e defesa | noite de 7 min | Transportar até a Kombi; dono intercepta | 2 ou 3 ondas de tensão |
| 6 | Captura e resgate | contínuo | Nocaute, arrasto, cela, fuga | Coração da comédia |
| 7 | Encerramento | até 15 s | Amanhecer (galo canta) ou Arrastão concluído | Clímax legível |
| 8 | Recompensas | 20 s | Placar, dinheiro e "momentos da noite" | Vira conversa |
| 9 | Próxima noite | — | Objetos repostos, presos soltos, Zonzeira zerada | Recomeço limpo |

**Polícia [D]:** com todos os ladrões presos ao mesmo tempo, começa uma contagem única de 30 s [H]. Se alguém escapar, ela é cancelada; se não, a polícia leva todos e a noite termina.

## 7. Mecânicas principais

### Controles [S]
| Ação | Tecla | Ladrão | Dono |
|---|---|---|---|
| Mover / olhar | WASD / mouse | ✔ | ✔ |
| Correr | Shift | ✔ (fôlego) | ✔ |
| Pular | Espaço | ✔ | ✔ |
| Agachar | Ctrl | ✔ | ✔ |
| Pegar / soltar | E | objeto, colega | objeto, nocauteado |
| Arremessar | Botão esquerdo (com algo na mão) | ✔ | ✔ |
| Empurrar | F | ✔ | ✔ |
| Chinelo / vassoura | Botão esquerdo (mão livre) / direito | — | ✔ |
| Interagir (porta, cela, colher, vara) | segurar E | ✔ | ✔ |
| Walkie-talkie | segurar V | ✔ | — |
| Debater-se | alternar A/D | ✔ (carregado) | — |

### Assimetria [S]
| | Ladrões | Dono |
|---|---|---|
| Força | Número, rotas, distração | Informação, portas, armadilhas, território |
| Fraqueza | Barulho, mãos ocupadas | Um lugar por vez, carrega um por vez |

## 8. Sistema de física e Ragdoll

**Modelo híbrido [S]:** o personagem anda por um controlador de cápsula (preciso, previsível). O Ragdoll só assume em eventos definidos. Nunca há "cair aleatoriamente".

| Estado | Controle | Entra quando | Sai quando |
|---|---|---|---|
| Normal | total | — | — |
| Desequilibrado | 60% de velocidade, 0,6 s | empurrão, trombada correndo | tempo |
| Derrubado | nenhum, 1,5 s | tropeço, piso ensaboado, queda 2–3 m, objeto médio arremessado, trombada entre dois correndo (o dono também cai) | tempo + levantar (0,8 s) |
| Nocauteado | só câmera e voz, 8 s | Zonzeira = 100 | tempo, ou colega dá um tapa (segurar E 2 s) |
| Carregado | debater-se | agarrado | soltura, fuga ou cela |

**Zonzeira (0 a 100) [H]:** chinelo 60, vassoura 40, armadilha 50, queda acima de 3 m 40, objeto pesado na cabeça 50. Começa a baixar 15/s após 3 s sem dano. Só ladrões acumulam. O dono pode ser **Derrubado** (nunca nocauteado).

**Recuperação:** ao levantar, o personagem aparece onde está o quadril (nunca dentro de parede: usar o último ponto válido), ganha 6 s de imunidade a Zonzeira.

**Corpos incapacitados:** qualquer um pode agarrar um Nocauteado. Ladrões podem arrastar ou carregar colegas (60% de velocidade; dois carregando, 80%). Um carregador que é derrubado solta o corpo.

**Anti-abuso**
- Impulso máximo por colisão e velocidade máxima de corpos e objetos.
- Subir em objeto que você mesmo segura não dá impulso.
- Objeto ou corpo fora do mapa, ou preso na geometria por 3 s, volta ao último ponto válido.
- Arremesso de colega não atravessa muro externo nem parede da cela.
- Empurrão tem recarga de 1,5 s.

**Online:** sincronizar só o quadril (posição, rotação, velocidade); membros simulados localmente e apenas cosméticos. Diferenças de pose entre telas são aceitáveis; diferenças de posição não.

## 9. Sistema de roubo

| Classe | Peso | Transporte | Exemplos | Valor [H] |
|---|---|---|---|---|
| Pequeno | leve | 1 mão, 100% velocidade | dentadura de ouro, rádio de pilha, pote de doce de leite | 100–250 |
| Médio | médio | 2 mãos, 80% | galinha premiada (foge se solta), TV de tubo, sanfona | 300–500 |
| Grande | pesado | 2 ladrões, 60% (sozinho: arrasta a 30%) | filtro de barro gigante, cofre, geladeira vermelha | 600–1.000 |
| Galo de Ouro (noite 3) | pesado | 2 ladrões, canta a cada 20 s | único | 2.000 |

- O roubo conta quando o objeto entra na **Kombi**. Valor depositado não pode ser recuperado.
- Frágeis perdem 25% [H] por impacto forte; mínimo de 25% do valor.
- Valor total disponível: noite 1 = 3.000, noite 2 = 4.000, noite 3 = 5.000 [H] (inclui o Galo).
- Os ladrões escolhem um entre 3 pontos de Kombi na preparação. O dono não é avisado, não pode entrar na zona da Kombi e não pode pôr nada a menos de 6 m dela.

## 10. Sistema de captura e prisão

### Fluxo
```
Zonzeira 100 → Nocauteado (8 s) → agarrado pelo dono → carregado (barra de debate, 15 s)
→ posto na cela → dono tranca (1,5 s) → Preso (até ser resgatado, escapar ou amanhecer) → Solto (10 s de imunidade)
```

### Respostas diretas
| Pergunta | Resposta |
|---|---|
| Quanto dura o atordoamento? | 8 s [H]; o relógio pausa enquanto carregado; ao ser largado, restam no mínimo 3 s |
| O dono carrega vários? | Não. Um por vez [S] |
| Como evitar captura fácil? | Um golpe não basta (chinelo 60 + vassoura 40 = 100); chinelo precisa ser recolhido; dono a 75% de velocidade carregando; colega derruba o dono e solta o preso |
| Como evitar vigília na cela? | Saque continua saindo; grito do preso e tentativas de resgate em 3 lados; se o dono fica a ≤ 8 m da cela sem ladrão livre a ≤ 15 m, cavar anda 2× mais rápido ("o cadeado está dando sopa"). Vigiar também custa caro: o saque fica solto |
| Recaptura? | Sim, após 10 s de imunidade |
| Como evitar ciclo frustrante? | Imunidade, saída da cela longe da porta do dono, e bônus do dono só na 1ª captura |

### O que o preso pode fazer [S]
1. **Pescar a chave:** ela fica num prego na parede, à vista e fora do alcance. O preso passa um cabo de rodo pela grade e, com o mouse, engancha a argola e traz devagar; movimento brusco derruba a chave, que volta ao prego após 5 s. Abre a porta para **todos** os presos.
1. **Cavar com a colher:** cliques no ritmo, 60 s de trabalho somado [H]. Há uma colher só (quem não cava vigia o dono); o progresso vale a noite toda e é compartilhado. O buraco aberto serve para todos. O dono pode jogar terra de volta (4 s, desfaz metade).
2. **Puxar o pé** do dono através da grade: derruba o dono (recarga 20 s).
3. **Arremessar canecas** pela grade para fazer barulho longe.
4. **Gritar** (voz por proximidade, que o dono também ouve).

**Não há soltura por tempo.** O preso sai pelo próprio esforço ou por resgate. O resgate continua valendo muito: leva 4 s, contra cerca de 30 a 60 s de fuga solo barulhenta [H]. A chave tilinta e a colher raspa (audíveis a 10 m), então o dono pode voltar para impedir.

### Resgate
- Um ladrão livre segura E na porta por 4 s [H]; faz rangido alto; interrompe se for golpeado.
- Janela dos fundos: arrancar a grade (2 ladrões, ou 1 com Corda com gancho), 8 s.
- Resgatar um solta todos os presos.

## 11. Sistema de economia

**Três coisas separadas:**
- **Saque** (R$ na Kombi): só decide a vitória. Gastar na loja **não** reduz o saque.
- **Caixa dos ladrões** e **Caixa do dono**: só compram melhorias; zeram a cada partida.

**Fórmulas por noite [H]** (V = valor disponível, R = roubado)
```
Ladrões = 200 + 0,35 × R
Dono    = 300 + 0,15 × (V − R) + 0,05 × R [seguro] + 50 × capturas únicas
```

**Exemplo, V = 4.000**
| Roubado | Ladrões | Dono (sem capturas) |
|---|---|---|
| 0 | 200 | 900 |
| 2.000 | 900 | 700 |
| 4.000 | 1.600 | 500 |

**Por que o dono não lucra deixando roubar:** cada R$ 1 roubado tira R$ 0,15 de prêmio e devolve só R$ 0,05 de seguro (−0,10 líquido), além de empurrar os ladrões para a vitória. O seguro é consolo, nunca renda.

| Problema | Controle |
|---|---|
| Inflação | Dinheiro zera a cada partida; há no máximo 2 lojas |
| Bola de neve | Slots limitados; renda base alta em relação à variável |
| Desvantagem | Quem estiver atrás do ritmo (ladrões abaixo de 33% da meta após a noite 1 ou 66% após a noite 2; o dono no caso contrário) recebe +150 |
| Poder entre noites | Ladrões: 2 slots por jogador. Dono: 2 ferramentas + 4 armadilhas |
| Consumíveis | Duram uma noite; itens permanentes duram a partida; sem revenda |

## 12. Sistema de melhorias

Nenhuma entra em P0. Prioridade: **P1a** primeiro lote, **P1b** depois, **P2** futuro. Custos em caixa do lado [H].

### Ladrões
| Nome | Descrição e funcionamento | Custo | Vantagem | Desvantagem | Combina com | Risco de balanceamento | Prior. |
|---|---|---|---|---|---|---|---|
| Carrinho de mão | Empurra 1 grande sozinho ou 1 colega nocauteado | 400 | Transporte solo | Barulhento, tomba em buraco, não sobe degrau | Corda (puxar ladeira) | Anular a dupla dos objetos grandes | P1a |
| Corda com gancho | Amarra em objeto, grade ou pessoa e puxa | 300 | Resgate e transporte à distância | Exige mãos; corda é visível | Carrinho, janela da cela | Puxar saque através de parede | P1b |
| Galinha de borracha | Consumível; grita ao ser pisada ou arremessada | 100 | Distração | O dono aprende o som | Walkie-talkie | Spam: máximo 2 por noite | P1a |
| Colher de sopa | Consumível; o preso cava 2× mais rápido | 250 | Fuga mais curta | Ocupa slot; perdida ao usar | Puxar o pé | Resgate perde valor: máximo 1 por time por noite | P1a |
| Panela na cabeça | Absorve 1 chinelada | 200 | Sobrevive a um golpe | Toca como sino; visão com borda | Isca humana | Somada à imunidade, frustra o dono | P1a |
| Meia grossa | Passos silenciosos por 1 noite | 200 | Furtividade | Escorrega em piso liso | Invasão pela casa | Tirar informação do dono | P2 |

### Dono
| Nome | Descrição e funcionamento | Custo | Vantagem | Desvantagem | Combina com | Risco de balanceamento | Prior. |
|---|---|---|---|---|---|---|---|
| Cachorro de guarda | Fica numa área, persegue e late; pode ser carregado por ladrões | 350 | Alarme móvel e derruba | Morde o dono se arremessado nele | Sino, piso ensaboado | Derrubadas em sequência: recarga 15 s | P1a |
| Sino no barbante | Linha quase invisível que toca ao cruzar | 100 | Informação barata | Galinha também dispara | Qualquer armadilha | Poluição sonora, baixo risco | P1a |
| Balde ensaboado | Poça que derruba quem correr, **inclusive o dono** | 150 | Controla corredor | Fogo amigo | Cachorro, vassoura | Bloquear a única saída | P1a |
| Segundo chinelo | +1 chinelo | 300 | Combo sem recolher | Ocupa slot de ferramenta | Vassoura | Nocaute à distância sem resposta: recarga 2 s entre arremessos | P1a |
| Cadeado enferrujado reforçado | Resgate externo leva 7 s em vez de 4 | 250 | Segura presos | Não afeta a colher nem a chave | Sino na cela | Favorecer vigília | P1b |
| Rede de pesca | Armadilha: prende 1 ladrão 5 s, solto por colega | 300 | Prepara captura | Visível se observada | Segundo chinelo | Captura quase garantida: não soma Zonzeira | P2 |

## 13. Condições de vitória

### Modelos comparados (notas 1–5, julgamento de design) [H]
| Modelo | Diversão | Clareza | Equilíbrio | Tensão | Humor | Rejogo | Total |
|---|---|---|---|---|---|---|---|
| A. Prender os 4 vence a partida | 3 | 5 | 2 | 4 | 3 | 2 | 19 |
| B. Meta de saque em 3 noites | 4 | 5 | 4 | 4 | 4 | 4 | **25** |
| C. Pontos para ambos (saque, capturas, resgates) | 3 | 2 | 4 | 2 | 4 | 4 | 19 |
| D. Sobreviver até o amanhecer (noite única) | 3 | 4 | 3 | 4 | 3 | 2 | 19 |

**Escolhido: B [S].** Uma frase explica ("roubem R$ 5.000 em 3 noites"), uma noite ruim não encerra nada e a partida tem tamanho fixo. A captura continua valiosa porque tira um transportador e dá tempo ao dono.

**Regras**
- Ladrões vencem se o saque acumulado atingir **R$ 5.000** [H], conferido no fim da noite [D].
- Dono vence se as 3 noites acabarem abaixo disso.
- A polícia encerra a **noite**, nunca a partida [D].
- Amanhecer: presos são soltos, objetos fora da Kombi não contam.
- Medalhas cômicas (mais chineladas levadas, pior fuga) não afetam o resultado. P2.

## 14. Level design

### Mapa completo (P1), cerca de 60×60 m [H]
```
 Porteira (Kombi A)            Mata (Kombi B)
 ┌──────────┬───────────────────┬───────────┐
 │ Garagem  │      Terreiro     │ Galinheiro│
 │          │        poço       │           │
 ├──────────┤  ┌─────────────┐  ├───────────┤
 │ Depósito │  │ CASA  │CELA │  │  Celeiro  │
 │          │  │ sala  │     │  │ (mezanino)│
 │          │  └─────────────┘  │           │
 ├──────────┴───────────────────┴───────────┤
 │          Horta / milharal (esconderijo)  │
 └──────────────── córrego (Kombi C) ───────┘
```

Regras de layout [S]:
- Nenhuma área com menos de 2 saídas; a cela tem porta, janela e telhado furado (som).
- 3 bordas do sítio atravessáveis por buraco, muro baixo e córrego: o dono não cobre todas.
- Cela central: no máximo 45 m de qualquer saque (≈ 13 s carregando, menos que a barra de debate de 15 s).
- Brinquedos físicos: varal, escada, pilha de latas, porta de vaivém, telhado frágil, chiqueiro escorregadio, poço (cai, volta pelo balde).
- Esconderijos: milharal, barril, debaixo da cama. Ficar parado num esconderijo por 60 s faz o ladrão espirrar.

### Mapa P0, cerca de 30×30 m
Casa de 2 cômodos, celeiro, terreiro, quartinho-cela, 3 pontos de Kombi nas bordas, 2 caminhos entre cada área. Blocos cinza, sem arte.

## 15. Experiência multiplayer

### Voz [D/S]
- Proximidade para todos, com abafamento por parede. Alcance 20 m; grito até 30 m [H].
- **Walkie-talkie:** ladrões falam entre si a qualquer distância; o som sai chiado dos aparelhos a até 8 m, e o dono escuta.
- Nocauteado e preso continuam falando (proximidade). Preso não tem walkie-talkie: o resgate precisa de ouvido.
- O dono fala só por proximidade: pode provocar, blefar e assustar.
- Sem voz (desconhecidos): ping e 6 frases rápidas. P1.

### O dono solitário [S]
Galinhas, cachorro e sino dedam; ele tranca portas; rádio vazado revela planos; conhece o mapa; tem a fala como blefe. A revanche alterna quem é o dono.

### Reconexão e abandono [S]
| Caso | Regra |
|---|---|
| Ladrão cai | Vaga reservada 90 s; o personagem vira "dorminhoco" que colegas podem carregar |
| Ladrão não volta | Meta reduz 20% por ausente [H] |
| Dono cai | Pausa de 60 s; sem retorno, partida anulada |
| Host cai (P0/P1) | Partida encerra; migração de host é P2 |

### Antijogo
| Comportamento | Redução |
|---|---|
| Ladrão atrapalha o time | Empurrão tem recarga; colega não nocauteia colega; lobby pode expulsar por voto (P2) |
| Dono acampa cela/Kombi | Regra de fuga 2×; zona da Kombi proibida |
| Barricar porta ou cela | Móveis podem ser empurrados por ambos; a cela não aceita objeto na porta |
| Ladrão escondido sem jogar | Espirro; a meta pune o time |
| AFK | 60 s sem input vira dorminhoco |
| Esconder saque fora de alcance | Retorna ao ponto válido |

## 16. Direção artística e identidade

**Nome:** definido pelo criador [D] (marca e lojas ainda não verificadas). Alternativas descartadas:
- Sítio Sem Sossego
- Pega o Gatuno!

**Arte:** low poly quente, proporções de boneco de massinha; noite azul-anil com lâmpadas amarelas; silhuetas legíveis; saque com contorno.

**Personagens:** quadrilha de 4 "profissionais" (o de capacete de moto, a de touca de banho, o de pantufa, a de fantasia junina), diferenciados por cor e chapéu. O dono é um caseiro de pijama, lanterna na testa e chinelo na mão. Cosméticos não mudam hitbox.

**Animação:** antecipação exagerada, corrida desengonçada, aterrissagem com amassa-e-estica, levantar "de ressaca". Expressão visível no rosto e no corpo, já que o jogador está em primeira pessoa e quem ri são os outros.

**Áudio:** cada material tem som distinto; chinelada com "PLÁ" seco; galinha, cachorro, porteira rangendo; música quase ausente, sanfona só em perseguição. Som é informação: tudo que alerta o dono é audível também para quem causou.

**Situações emergentes esperadas**
1. Dupla com o cofre desce a ladeira e o cofre leva os dois.
2. Preso puxa o pé do dono, que solta o outro ladrão no chiqueiro.
3. Alguém resgata o colega errado primeiro... que era o dorminhoco.
4. O plano sussurrado sai no walkie-talkie ao lado do dono.
5. Cachorro arremessado "para distrair" volta para quem jogou.
6. Ladrão nocauteado é carregado por colega e dono, um em cada perna.

## 17. MVP

Pergunta que o protótipo responde: **"Carregar, fugir, prender e resgatar com 5 pessoas faz rir e pedir revanche?"**

| P0: primeiro protótipo | P1: após validar | P2: futuro |
|---|---|---|
| Rede 5 jogadores por host | Loja e melhorias P1a | Matchmaking público |
| Movimento 1ª pessoa | Mapa completo | Migração de host, bots |
| Pegar, soltar, arremessar; carga em dupla | Walkie-talkie | Mais mapas |
| Zonzeira, Derrubado, Nocaute | Janela, fuga pelo telhado (empilhar caixotes) | Cosméticos, medalhas |
| Chinelo e vassoura | Cachorro, galinhas | Progressão de conta |
| Dono carrega; cela; resgate pela porta; preso puxa o pé | Reconexão completa | Controle |
| Kombi, 10 objetos (3 classes) e Galo de Ouro | | |
| Fuga solo: chave na parede e colher; Arrastão | | |
| 3 noites sem loja, placar, meta | Voz com oclusão | |
| Voz por proximidade simples | Arte e áudio finais | |

**Justificativas do que parece complexo em P0**
- **Voz por proximidade:** sem ela, o dono não ouve os ladrões e a assimetria some. Usar solução pronta, sem oclusão.
- **Carga em dupla:** é o principal teste de cooperação.
- **3 noites:** o ciclo básico foi pedido; custa pouco (reset da cena).

**Marcos [S]** (cada um só começa se o anterior passar)
- **M0:** 2 clientes andam e pegam o mesmo objeto com 120 ms simulados.
- **M1:** Ragdoll, nocaute e dono carregando ladrão em rede. *Maior risco: se falhar, trocar solução antes de seguir.*
- **M2:** cela, resgate, Kombi, meta, 3 noites.
- **M3:** voz e primeiro teste com 5.

**Situação em 31/12/2026 [D]:** M0 a M2 validados jogando; M3 com a voz validada e o teste com 5 pessoas **pendente**; o restante do P0 (carga em dupla, Galo, fuga, atropelamento, polícia) está implementado e testado só por testes automáticos. Por decisão do criador, o **P1 começa antes do teste com 5**.

## 18. Especificações para programação

### 18.1 Engine e rede
| Critério | Unity | Unreal | Godot 4 |
|---|---|---|---|
| Rede | Várias soluções (Netcode for GameObjects, Fusion, FishNet) | Replicação nativa madura, movimento com predição | API de alto nível; predição por conta própria |
| Ragdoll/física | PhysX, maduro | Chaos, forte | Jolt disponível; menos ferramentas de Ragdoll |
| Voz por proximidade | SDKs prontos | SDKs e plugins | Plugins de comunidade ou implementação própria |
| Iteração em protótipo | Rápida | Mais pesada | Muito rápida |
| Custo | Licença por faixa de receita | Royalty acima de um limite | Gratuito (MIT) |
| Exemplos do gênero | Muitos | Médios | Poucos |

**Decidido [D]:** Unity 6 com **Netcode for GameObjects** (oficial, gratuito). Arquitetura em `RobYourFriend/Assets/_Project/README.md`. O NGO não tem predição com rollback: o movimento é autoridade do dono, e o Ragdoll do M1 precisa ser testado cedo nesse modelo.

### 18.2 Arquitetura de rede
- **P0:** host-servidor (um jogador hospeda) com conexão por IP no M0; Relay antes de testar pela internet. O host tem vantagem de latência: registrar quem hospedou em cada teste. Servidor dedicado é P2.
- **Autoridade do servidor:** estados dos jogadores, Zonzeira, acertos, agarrar/soltar, posse de objetos, portas, cela, temporizadores, saque, dinheiro, fim de noite, sorteios.
- **Cliente:** input, câmera, autoridade sobre o próprio movimento, membros do Ragdoll, efeitos.

| Dado | Frequência |
|---|---|
| Posição/rotação/velocidade de jogadores | 20–30 Hz com interpolação |
| Quadril de Ragdoll e objetos em movimento | 15–20 Hz; parado não envia |
| Estado, quem carrega quem, porta, cela | Por evento, confiável |
| Zonzeira, temporizadores, saque | Por mudança; relógio sincronizado |
| Voz | Canal próprio do SDK |

**Simplificações:** carregado = preso a um ponto do carregador (sem junta física); membros só visuais; objetos grandes seguem o ponto médio dos dois carregadores; sem móveis destrutíveis em P0; sem predição para objetos, exceto o segurado.

### 18.3 Sistemas e dependências
| Sistema | Depende de |
|---|---|
| S1 Rede/Lobby | — |
| S2 Movimento | S1 |
| S3 Interação e objetos | S1, S2 |
| S4 Estado/Zonzeira/Ragdoll | S1, S2 |
| S5 Armas do dono | S3, S4 |
| S6 Carregar jogadores | S3, S4 |
| S7 Cela e fuga | S6 |
| S8 Kombi e saque | S3 |
| S9 Noite/partida | S1, S7, S8 |
| S10 Voz | S1, S4 |
| S11 HUD e feedback | todos |
| S12 Configuração (constantes) | — |

### 18.4 Máquina de estados do ladrão
| De | Para | Gatilho |
|---|---|---|
| Normal | Desequilibrado / Derrubado | empurrão / tropeço, queda |
| Normal, Desequilibrado, Derrubado | Nocauteado | Zonzeira ≥ 100 |
| Derrubado, Nocauteado | Levantando | fim do tempo ou tapa do colega |
| Levantando (0,8 s) | Normal | fim |
| Nocauteado | Carregado | agarrado |
| Carregado | Nocauteado | largado |
| Carregado | Levantando | barra de debate cheia |
| Carregado, Nocauteado (dentro da cela) | Preso | porta trancada |
| Preso | Normal | resgate, chave, buraco ou amanhecer |

Prioridade em eventos simultâneos: Preso > Carregado > Nocauteado > Derrubado > Desequilibrado.

### 18.5 Mecânicas essenciais

#### M1. Movimento
1. **Objetivo:** controle preciso que aguente comédia.
2. **Regras:** ladrão anda 4 m/s e corre 6 m/s com fôlego de 5 s (recupera em 6 s); dono anda 4,5 e corre 5,5 sem fôlego; multiplicadores de carga se aplicam.
3. **Entradas:** WASD, mouse, Shift, Espaço, Ctrl, F.
4. **Estados:** parado, andando, correndo, agachado, no ar, exausto.
5. **Transições:** correr→exausto com fôlego 0; exausto→andando com fôlego ≥ 30%.
6. **Ativação:** estado Normal ou Desequilibrado.
7. **Restrições:** sem controle em Derrubado, Nocauteado, Carregado; sem correr com objeto grande.
8. **Feedback:** passos por material, ofegar, leve balanço de câmera (desligável).
9. **Interações:** trombada correndo gera Desequilibrado; dois correndo, Derrubado.
10. **Exceções:** preso na geometria por 3 s → último ponto válido.
11. **Aceitação:** resposta local ao input no mesmo quadro de simulação; a 120 ms não há teleporte visível em movimento sem colisão.

#### M2. Pegar, carregar e arremessar objetos
1. **Objetivo:** cooperação e barulho.
2. **Regras:** alcance 2 m; 1 portador (2 nos grandes); o objeto segue o ponto de mão por força de mola no servidor.
3. **Entradas:** E pega/solta; botão esquerdo arremessa.
4. **Estados:** solto, segurado, segurado em dupla, arrastado, depositado.
5. **Transições:** solto→segurado (E); segurado→solto (E, Derrubado, parede além de 1,5 m do ponto de mão); →depositado (zona da Kombi).
6. **Ativação:** mira no objeto, mãos livres, estado Normal.
7. **Restrições:** grandes não são arremessados.
8. **Feedback:** contorno, ícone "precisa de 2", som de impacto por material, valor ao depositar.
9. **Interações:** derrubar o portador solta; objeto pesado em movimento causa Zonzeira.
10. **Exceções:** dois pedidos simultâneos: o primeiro no servidor vence; portador desconecta: objeto cai; fora do mapa: volta.
11. **Aceitação:** nunca duplica nem fica em duas mãos indevidas em 100 tentativas simultâneas; todos veem o mesmo valor de saque.

#### M3. Zonzeira, Ragdoll e recuperação
1. **Objetivo:** incapacitar de forma engraçada e justa.
2. **Regras:** seção 8.
3. **Entradas:** nenhuma para cair; E (colega) para acordar.
4. **Estados:** tabela 18.4.
5. **Transições:** tabela 18.4.
6. **Ativação:** fontes de dano de Zonzeira e derrubada.
7. **Restrições:** imunidade de 6 s ao levantar (10 s ao sair da cela); dono não é nocauteado.
8. **Feedback:** estrelas/passarinhos, borda da tela, barra para o próprio ladrão, som de queda.
9. **Interações:** solta objetos e colegas; habilita M5.
10. **Exceções:** levantar sem espaço → último ponto válido; desconexão → dorminhoco.
11. **Aceitação:** em 5 telas o corpo em repouso difere < 0,5 m; nenhuma Zonzeira é acumulada durante a imunidade.

#### M4. Chinelo e vassoura
1. **Objetivo:** dono ataca com chance de erro.
2. **Regras:** chinelo é projétil com arco, 60 de Zonzeira, fica no chão até ser recolhido; vassoura 40, alcance 2 m, recarga 1,2 s, empurra.
3. **Entradas:** botão esquerdo (chinelo), direito (vassoura).
4. **Estados:** na mão, voando, no chão; vassoura pronta/recarga.
5. **Transições:** arremesso→voando→no chão→E→na mão.
6. **Ativação:** dono Normal, mãos livres.
7. **Restrições:** indisponível carregando alguém.
8. **Feedback:** "PLÁ", marca no acerto, chinelo destacado para o dono.
9. **Interações:** ladrão pode pegar o chinelo e levar embora (não vale dinheiro).
10. **Exceções:** chinelo inacessível por 10 s → reaparece na porta da casa.
11. **Aceitação:** acerto decidido no servidor com compensação de latência de até 150 ms; um golpe isolado nunca nocauteia um ladrão com Zonzeira 0.

#### M5. Agarrar e carregar jogadores
1. **Objetivo:** transporte disputado.
2. **Regras:** dono carrega 1 a 75%; ladrões carregam colegas a 60% (dupla 80%).
3. **Entradas:** E agarra/solta; carregado alterna A/D.
4. **Estados:** livre, carregando, carregado.
5. **Transições:** agarrar (alvo Nocauteado); soltar por E, carregador derrubado, barra cheia.
6. **Ativação:** alvo Nocauteado a ≤ 2 m.
7. **Restrições:** barra enche em 15 s alternando no ritmo de 3 vezes por segundo (apertar mais rápido não acelera); o progresso se mantém se for largado e agarrado de novo, e só zera quando o ladrão levanta.
8. **Feedback:** barra para os dois, grunhidos, pernas balançando.
9. **Interações:** ao escapar, o carregador fica Desequilibrado; empurrão no dono não solta, só Derrubar solta.
10. **Exceções:** carregador desconecta → alvo volta a Nocauteado; dois agarram juntos → dono e ladrão disputam, o primeiro no servidor leva.
11. **Aceitação:** carregado nunca atravessa parede ao ser largado; soltura propaga a todos em < 300 ms com 120 ms de ping.

#### M6. Prisão e fuga
1. **Objetivo:** pausar o ladrão sem tirá-lo do jogo.
2. **Regras:** seção 10; sem soltura por tempo.
3. **Entradas:** dono segura E na porta (1,5 s); preso usa E em pontos de busca e no cadeado.
4. **Estados:** cela aberta, fechada, trancada; preso pescando, cavando; chave no prego, na vara, no chão.
5. **Transições:** trancada→aberta por resgate, chave, amanhecer; buraco 0→100% libera a saída sem abrir a porta.
6. **Ativação:** ladrão dentro do volume da cela ao trancar.
7. **Restrições:** nada pode bloquear a porta; dono não golpeia através da grade.
8. **Feedback:** relógio visível ao preso, rangido alto, ícone para o time.
9. **Interações:** a vigília (2×) acelera só a colher; o dono pode tapar o buraco; a chave não pode ser levada do prego pelo dono.
10. **Exceções:** preso fora do volume por bug → devolvido; dono desconecta → pausa.
11. **Aceitação:** um preso sozinho consegue escapar pela chave ou pela colher sem ajuda de ninguém; a imunidade de 10 s é sempre aplicada.

#### M7. Resgate
1. **Objetivo:** momento heroico e arriscado.
2. **Regras:** 4 s na porta; solta todos.
3. **Entradas:** segurar E.
4. **Estados:** ocioso, abrindo, concluído, interrompido.
5. **Transições:** interrompido por soltar E, afastar-se, levar golpe; progresso volta a zero.
6. **Ativação:** ladrão livre, Normal, mãos vazias, cela trancada com alguém.
7. **Restrições:** um resgatador por vez na porta.
8. **Feedback:** barra, rangido audível a 20 m.
9. **Interações:** presos saem com imunidade.
10. **Exceções:** amanhecer durante o resgate: o preso é solto normalmente.
11. **Aceitação:** golpe no mesmo tick da conclusão: o servidor processa o golpe primeiro.

#### M8. Saque e Kombi
1. **Objetivo:** registrar o roubo.
2. **Regras:** objeto inteiro dentro da zona e solto por 1 s é depositado.
3. **Entradas:** soltar/arremessar.
4. **Estados:** fora, na zona, depositado.
5. **Transições:** na zona→depositado após 1 s; sai antes disso: cancela.
6. **Ativação:** durante a noite.
7. **Restrições:** dono não entra na zona.
8. **Feedback:** buzina, valor flutuante, total no painel dos ladrões; o dono ouve a buzina e vê o total no fim da noite.
9. **Interações:** atinge a meta → fim imediato da partida.
10. **Exceções:** colega nocauteado na zona não é saque; depósito no tick do amanhecer conta.
11. **Aceitação:** total = soma dos valores depositados, sem contagem dupla.

#### M9. Noite, partida e vitória
1. **Objetivo:** ciclo claro.
2. **Regras:** seções 6 e 13.
3. **Entradas:** "pronto" no lobby.
4. **Estados:** Lobby, Loja (P1), Preparação, Noite, Arrastão, Resultado, Fim.
5. **Transições:** Noite→Arrastão (4 presos)→Noite (alguém escapa) ou Resultado.
6. **Ativação:** temporizadores e condições no servidor.
7. **Restrições:** o relógio da noite pausa no Arrastão.
8. **Feedback:** galo ao amanhecer, telas de resultado.
9. **Interações:** reset de objetos, portas, Zonzeira, cela e contadores de captura.
10. **Exceções:** meta atingida durante o Arrastão vence; abandono conforme seção 15.
11. **Aceitação:** 3 noites seguidas sem reiniciar o jogo, sem estado residual, mesmo vencedor nas 5 telas.

#### M10. Conexão
1. **Objetivo:** juntar 5 pessoas e sobreviver a quedas.
2. **Regras:** lobby por código; papéis escolhidos ou sorteados.
3. **Entradas:** criar, entrar, pronto.
4. **Estados:** desconectado, lobby, em partida, reconectando.
5. **Transições:** queda→reconectando (90 s ladrão, 60 s dono).
6. **Ativação:** código válido e vaga.
7. **Restrições:** máximo 5; sem entrada nova no meio (só reconexão).
8. **Feedback:** aviso de quem caiu.
9. **Interações:** dorminhoco usa M5.
10. **Exceções:** host cai → todos voltam ao menu.
11. **Aceitação:** reconectar restaura papel, estado de prisão e placar. (Reconexão é P1; em P0 só o aviso.)

#### S10. Voz (serviço)
Aceitação P0: volume cai com a distância e chega a zero em 20 m; dono e ladrões se ouvem. Detalhes na seção 15.

### Tabela de constantes
Todas [H], em um único arquivo de configuração.

| Constante | Valor inicial |
|---|---|
| Duração da noite / preparação / loja | 420 / 30 / 60 s |
| Velocidade ladrão andar/correr; fôlego | 4 / 6 m/s; 5 s |
| Velocidade dono andar/correr | 4,5 / 5,5 m/s |
| Carga: médio / grande em dupla / arrasto solo | 80% / 60% / 30% |
| Carregar pessoa: dono / ladrão / dupla | 75% / 60% / 80% |
| Zonzeira: chinelo / vassoura / armadilha / queda / pesado | 60 / 40 / 50 / 40 / 50 |
| Zonzeira: espera / queda por segundo | 3 s / 15 |
| Derrubado / levantar / nocaute / tapa | 1,5 / 0,8 / 8 / 2 s |
| Imunidade ao levantar / ao sair da cela | 6 / 10 s |
| Barra de debate / mínimo após largado | 15 / 3 s |
| Trancar / resgatar | 1,5 / 4 s |
| Cavar (total) / tapar buraco | 60 / 4 s |
| Chave volta ao prego | 5 s |
| Recarga de puxar o pé | 20 s |
| Multiplicador de vigília; raios | 2×; dono 8 m, ladrão 15 m |
| Arrastão | 30 s |
| Meta; valor por noite | 5.000; 3.000 / 4.000 / 5.000 |

### 18.6 Riscos técnicos
| Risco | Mitigação |
|---|---|
| Ragdoll em rede | Só o quadril; testar no M1 |
| Objeto em dupla "brigando" | Ponto médio no servidor, sem duas autoridades |
| Atraso ao pegar objeto | Animação de mão imediata no cliente, confirmação do servidor |
| Voz e rede integradas | Escolher SDK de voz junto com a solução de rede |
| Levantar dentro de parede | Último ponto válido |
| Host com vantagem | Registrar nos testes; dedicado se distorcer |

## 19. Plano de testes (5 jogadores)

| Fase | Quem | O que testar |
|---|---|---|
| T0 | 2 pessoas, latência 0/80/150 ms e 2% de perda | M1 e M5 |
| T1 | 5 amigos, 3 partidas | Diversão central |
| T2 | 5 amigos, 3 sessões em dias diferentes | Repetição e economia (com loja) |
| T3 | 5 pessoas que não se conhecem | Comunicação |

**Roteiro da sessão (90 min):** 5 min de explicação (só controles e objetivo), 3 partidas trocando o dono, 2 min de formulário após cada uma, 10 min de conversa. Gravar telas e áudio com consentimento.

| Métrica | Alvo inicial [H] | Se falhar |
|---|---|---|
| Vitória do dono | 40–60% | Ajustar meta e velocidade carregando |
| Tempo preso por ladrão | < 30% da noite | Facilitar o resgate (mais rotas, menos segundos) |
| Capturas por noite | 3 a 8 | Ajustar Zonzeira |
| Resgates tentados | ≥ 2 por noite | Cela mais acessível |
| Risadas/momentos comentados | ≥ 1 a cada 2 min | Mais interação física, menos espera |
| "Quer jogar de novo?" | 4 de 5 dizem sim | **Não avançar para P1** |
| Diversão do dono (1–5) | ≥ 4 | Mais ferramentas de informação |
| "Fiquei sem o que fazer" | ≤ 1 pessoa por partida | Revisar cela e nocaute |

Telemetria mínima: capturas, fugas por tipo, tempo preso, saque por noite, posição do dono perto da cela, quem foi host. Com poucas partidas, a taxa de vitória é só indício, não prova.

## 20. Riscos e balanceamento

A tabela dos 10 maiores riscos, com gravidade, probabilidade, solução e validação, está na revisão (`GDD-v1-e-revisao.md`, item 21). Os três a vigiar: **Ragdoll em rede**, **cela frustrante** e **dono acampando**.

Ordem de ajuste: tempo de resgate, colher e chave → Zonzeira → velocidade carregando → meta → economia. Mudar uma variável por sessão.

## 23. Próximos passos

1. **Aprovar ou trocar** as sugestões-chave: nome, Brasil como cenário, meta de R$ 5.000, chinelo como arma.
2. **[P] Escolher engine e rede** com o teste de 2 dias do M1.
3. Construir M0 → M1 → M2 → M3 em blocos cinza.
4. Rodar T0 e T1; só então loja, melhorias e arte.
5. Atualizar este documento após cada sessão: o que era [H] vira definido ou muda.

### Instruções ao agente de programação
- Implemente apenas P0 (seção 17), na ordem dos marcos.
- Constantes em configuração; servidor autoritativo.
- Cada mecânica só está pronta quando passa no item 11 dela.
- Onde este documento for omisso, escolha a opção mais simples, registre a hipótese e siga.
