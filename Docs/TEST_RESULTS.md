# Testes

## 31/12/2026 — HUD (`feat/ui-ux-overhaul`), Unity 6000.3.14f1, modo batch numa cópia do projeto
- Antes das mudanças: 16/16 PlayMode.
- Depois: 17/17 PlayMode (16 anteriores + `ShoppingCartTests`). Host e cliente no mesmo processo; nenhum teste cobre a HUD.
- Capturas: cena real, só o host, estados forçados no servidor, Canvas renderizado pela câmera (não é foto da
  janela). 21 cenários em 1280x720, 1366x768, 1920x1080 e 2560x1080. O botão Desconectar (Esc) foi escondido.
  O código de captura e de montagem do prefab foi de uso único e não está no repositório.
- Revisão independente (GameUIUXSpecialist, subagente):
  - auditoria da UI antiga: reprovada;
  - 1ª revisão: reprovada (prefab fora do projeto, Enter enganoso, prompts não mostrados, painel de preso);
  - 2ª revisão: aprovada com ressalvas; itens corrigidos e recapturados depois, sem 3ª revisão.
- **Não testado:** partida jogada, segundo jogador vendo a HUD, ping, sala Relay e voz com a HUD nova.

## Capturas
`Screenshots/`: `NOME_LARGURAxALTURA.jpg`; `antes_*` é a interface anterior.

## Descoberta e cabeçada (31/12/2026)
17/17 PlayMode numa cópia do projeto, com cabeçada em imune, em preso e na própria cabeça.
Pistas conferidas em renders do editor. Sons, textos novos e ricochete **não testados jogando**.

## Galinheiro e balde (31/12/2026)
18/18 PlayMode numa cópia do projeto. Galinheiro conferido em render. **Não testado jogando**: fuga perto de parede, ritmo de captura, escorregão com jogador remoto e ping, loja com 3 itens na tela.

## Balde arremessável e galinha resistente (31/12/2026)
18/18 PlayMode numa cópia do projeto: balde derrama no chão e escorrega quem entra; galinha foge, se debate, voa menos de
4,5 m, bica, desmaia sem resistência nem contra-ataque, continua desmaiada na noite seguinte e volta na partida nova.
**Sem teste automático:** poça em rampa e contra parede, tiro e pá na galinha, puxão lateral no movimento, animação.
**Não testado jogando** nem com ping.

**Validação (31/12/2026):** galinheiro, balde e galinha testados e validados jogando, segundo o usuário.
