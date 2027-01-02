using NUnit.Framework;

namespace RobYourFriend.Tests
{
    public class DayNightCycleTests
    {
        [TestCase(MatchPhase.Preparation, 20, 0.5f)] // Começa no anoitecer.
        [TestCase(MatchPhase.Preparation, 0, 1f)]
        [TestCase(MatchPhase.Night, 400, 1f)]
        [TestCase(MatchPhase.Night, 0, 0.5f)] // Amanhece no fim.
        [TestCase(MatchPhase.Shop, 10, 0f)]
        [TestCase(MatchPhase.Waiting, 0, 0.8f)] // Fora da partida vale o horário do Inspector.
        public void HorarioSegueAFase(MatchPhase phase, int secondsLeft, float expected)
        {
            Assert.AreEqual(expected, DayNightCycle.Darkness(phase, secondsLeft, 20f, 30f, 0.8f), 0.001f);
        }
    }
}
