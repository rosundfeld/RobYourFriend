using NUnit.Framework;
using UnityEngine;

namespace RobYourFriend.Tests
{
    public class ShoppingCartTests
    {
        [Test]
        public void TotalPaymentAndExit()
        {
            var spoon = ScriptableObject.CreateInstance<StoreProductSO>();
            spoon.price = 250;
            var padlock = ScriptableObject.CreateInstance<StoreProductSO>();
            padlock.price = 100;
            padlock.availableTo = StoreAudience.Owner;

            var cart = new ShoppingCart(PlayerRole.Thief);
            Assert.IsTrue(cart.CanExit, "carrinho vazio sai");
            Assert.IsFalse(cart.Add(padlock), "produto do outro lado");
            cart.Add(spoon);
            cart.Add(spoon);
            Assert.AreEqual(500, cart.Total);
            Assert.IsFalse(cart.CanExit);

            int cash = 300;
            Assert.IsFalse(cart.TryPay(ref cash));
            Assert.AreEqual(300, cash, "falha não cobra");
            cart.Remove(spoon);
            Assert.IsTrue(cart.TryPay(ref cash));
            Assert.AreEqual(50, cash);
            Assert.IsTrue(cart.CanExit);
            Assert.IsFalse(cart.TryPay(ref cash), "não cobra duas vezes");
            Assert.IsFalse(cart.Add(spoon), "pago não muda");

            Object.DestroyImmediate(spoon);
            Object.DestroyImmediate(padlock);
        }
    }
}
