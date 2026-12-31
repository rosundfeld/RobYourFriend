# Problemas e limitações conhecidas

## HUD
- Validada só em capturas com o host e estados forçados; não jogada em movimento nem com cliente.
- Fonte legada, sem ícones, sem animação.
- Nocaute sem barra de tempo: o relógio do nocaute só existe no servidor.
- O resultado da noite não detalha quanto cada lado ganhou (dado não sincronizado).
- Sem captura de: carregado, levantando, passageiro, Kombi ligando, compra sem dinheiro, sala Relay com voz.
- O estado da voz só aparece antes e depois da partida.
- Loja e resultados não podem ser pulados.

## Anteriores (ver `Assets/_Project/README.md`)
- M3 sem teste com 5 pessoas; ping alto não testado.

## Descoberta e cabeçada (31/12/2026)
- Cabeçada ignora imunidade: dá para manter alguém no chão arremessando em sequência.
- Sentado na Kombi, a área de cabeça continua na altura de quem está em pé.
- Cavar no ritmo sem texto pode ser difícil de descobrir; observar no teste jogado.
- Sons são tons gerados por código.

## Galinheiro e balde
- Galinhas somam 1.200 ao saque disponível por noite: a meta de 5.000 ficou mais fácil.
- Galinha encurralada ou em quina para; não há passeio quando ninguém está perto, nem volta ao galinheiro.
- O escorregão usa a velocidade vista pelo servidor: com ping alto pode falhar ou disparar errado.

## Balde e galinha
- O corpo mole é procedural: cabeça, asas e pernas pendem, sem juntas nem colisão própria.
- A área da poça é calculada no servidor (distância no plano do chão), não é um colisor de gatilho.
- A poça de 5 m pode passar por baixo de uma parede fina; do outro lado também escorrega.
- Arremessada ou derramada já encostada no chão: a galinha pousa após 0,8 s e o balde após 1,5 s.
- O mapa não tem rampas; o alinhamento à inclinação nunca foi visto em jogo.

## Mapa sorteado
- Muro fechado e uma só saída: não há vários pontos de invasão. Construções sem teto, tranca ou janelas.
- A validação de rota é numa grade de 1 m; não mede o raio de curva da Kombi nem a largura para carga em dupla.
- Distâncias, contagens e raio das construções são chutes iniciais, sem teste de balanceamento.
- Milharal é um objeto por pé (cerca de 1.100): medir o FPS; se pesar, trocar por shader.
- Carga da Kombi mostra até 40 itens e identifica o item pelo valor.
- Em jogo livre, quem estiver onde nasce uma construção fica preso até a noite começar.
- Porão: o teste de escada usa um boneco sem carga; carregar um ladrão pela escada não foi conferido.
- Porão: a casa não tem teto, então a luz do dia entra pelo alçapão. Caminhos de terra podem passar por cima da entrada externa.
- Porão: a voz e os sons atravessam o piso (não há oclusão).

## Cachorro de guarda
- Sem navegação: desvio simples, não sobe a escada do porão e pode empacar em construções (volta ao posto após 10 s).
- Na loja, a tecla 4 compra o cachorro e também tira da loja um balde em estoque (a tecla 3 já faz o mesmo com o sino).
- Raio, velocidade, descanso e preço são chutes iniciais, sem balanceamento.

## POC (31/12/2026)
- Canecas: paredes e porta da cela são colisores cheios, não há vão para arremessar pela grade. O preso só grita.
- Janela dos fundos e telhado furado: a cela virou porão e não tem janela nem telhado; falta decidir a nova rota.
- Corda com gancho (P1b) e voz com oclusão: não implementados.
- Carrinho de mão é só um bônus de velocidade no objeto grande: não leva colega, não tomba.
- Nocaute dura 5 s no CombatSettings; o GDD diz 3 s (mudado no M4, mantido).
- Lado da Kombi aberto, sem vidro no para-brisa.
- Balanceamento a observar (revisão de design): saque + galinhas + fuga de 4 somam exatamente a meta, a partida pode acabar na noite 1; o carrinho pode tornar a carga em dupla desnecessária.
- Walkie-talkie não sai nos aparelhos: o dono não escuta o plano por perto. Reconexão não tem vaga reservada, pausa nem AFK.
- A lista "ficou sem implementar" do `GDD.md` (linha 81) está desatualizada.

## HUD, Kombi e mapa (31/12/2026)
- "HUD do ladrão não aparece": causa não confirmada. Se repetir, anotar tamanho da janela, host ou cliente, fase, e o Console do Player 2.
- Um ladrão sozinho pode fugir e encerrar a noite de todos.
- Fuga com R$ 1.200 pode encurtar muito as noites; o balanceamento não foi jogado.
- As estruturas novas são caixas simples; o mapa mais cheio não teve o FPS medido.
- Galinha de borracha arremessada na cabeça nocauteia, como qualquer objeto.
