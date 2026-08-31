using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class CoinPileLayoutsTests
    {
        [Test]
        public void FivePilesGrowWiderAndKeepAFaceAndLeaner()
        {
            Assert.AreEqual(5, CoinPileLayouts.StackOrder.Length);
            Assert.AreEqual(3, CoinPileLayouts.Coins("coin_stack_1").Length);
            Assert.AreEqual(7, CoinPileLayouts.Coins("coin_stack_2").Length);
            Assert.AreEqual(12, CoinPileLayouts.Coins("coin_stack_3").Length);
            Assert.AreEqual(17, CoinPileLayouts.Coins("coin_stack_4").Length);
            Assert.AreEqual(24, CoinPileLayouts.Coins("coin_stack_5").Length);
            Assert.AreEqual(0, CoinPileLayouts.Coins("missing").Length);

            var previousSpan = 0f;
            for (var i = 0; i < CoinPileLayouts.StackOrder.Length; i++)
            {
                var coins = CoinPileLayouts.Coins(CoinPileLayouts.StackOrder[i]);
                var minX = coins[0].Cx;
                var maxX = coins[0].Cx;
                var hasFace = false;
                var hasRim = false;
                for (var c = 0; c < coins.Length; c++)
                {
                    minX = coins[c].Cx < minX ? coins[c].Cx : minX;
                    maxX = coins[c].Cx > maxX ? coins[c].Cx : maxX;
                    hasFace = hasFace || coins[c].Role == CoinPileRole.Face;
                    hasRim = hasRim || coins[c].Role == CoinPileRole.Rim;
                }

                var span = maxX - minX;
                Assert.Greater(span, previousSpan - 8f);
                previousSpan = span;
                Assert.IsTrue(hasFace, CoinPileLayouts.StackOrder[i]);
                Assert.IsTrue(hasRim, CoinPileLayouts.StackOrder[i]);
            }
        }
    }
}
