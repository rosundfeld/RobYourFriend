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
