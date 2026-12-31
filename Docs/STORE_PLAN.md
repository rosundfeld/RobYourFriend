# Loja física (PLANEJADA, não implementada)

Hoje a loja é o painel da fase `Shop` (teclas 1 e 2), validado em `MatchManager.Shop.cs`. Nada abaixo está no jogo.

## O que já existe nesta branch
- `Scripts/Store/StoreProductSO`: id estável, nome, preço, categoria, para qual lado.
- `Scripts/Store/ShoppingCart`: itens, quantidade, subtotal, total, pagamento tudo-ou-nada, `CanExit`.
- Teste `Tests/ShoppingCartTests`.

Nenhum outro script usa essas classes e não há assets de produto criados.

## Fluxo futuro
Noite → resultados → fase `Shop` na loja do próprio lado → corredores → pegar produto → carrinho → caixa → pagar → sair → próxima noite.

## Regras
- O servidor guarda o carrinho e o caixa de cada lado. O cliente só pede "adicionar id", "remover id", "pagar".
- Preço aparece ao interagir com o produto; o total, ao pôr no carrinho (quantidade, subtotal, total).
- Pagamento só no caixa. Sai quem pagou ou está de carrinho vazio.
- A fase tem tempo máximo: se acabar, o carrinho não pago é descartado sem cobrar e todos voltam. Ninguém prende a partida.
- Quem desconecta leva o carrinho junto; o dos ladrões é por jogador, o caixa é da equipe (decidir na implementação
  se o `TryPay` passa a debitar um caixa compartilhado; a assinatura `ref int cash` já serve).

## Duas lojas, um código
Mesma cena-base, carrinho, caixa e porta. Muda só dado: lista de `StoreProductSO` (`availableTo`) e o tema
(ladrões: clandestina; dono: ferramentas e defesa).

## Passos quando for aprovado
1. Estado de rede do carrinho e do caixa (substitui `spoon`/`padlock` avulsos por inventário por id).
2. Uma sala simples na própria `Game.unity`, longe do sítio, com teleporte (`Player.TeleportRpc` já existe).
3. Produto na prateleira como `IInteractable`; caixa e porta.
4. Mostrar carrinho e total num `HudWidget` novo.
