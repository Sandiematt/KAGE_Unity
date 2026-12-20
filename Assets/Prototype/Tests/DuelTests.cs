using NUnit.Framework;
using UnityEngine;

namespace InkDuel.Tests
{
    internal sealed class DuelTests
    {
        Duel duel;
        Fighter Hero => duel.Hero;
        Fighter Boss => duel.Oni;

        [SetUp]
        public void SetUp() => duel = new Duel();

        void Play(int frames, Command cmd = default)
        {
            for (int i = 0; i < frames; i++)
            {
                duel.Buffer(cmd);
                for (int j = 0; j < 4; j++) duel.Tick(cmd);
                cmd.Jump = cmd.Dodge = false;
            }
        }

        [Test]
        public void IdleUntilInput()
        {
            Play(300);
            Assert.That(duel.Started, Is.False);
            Assert.That(Hero.Life, Is.EqualTo(Hero.MaxLife));
            Assert.That(Boss.X, Is.EqualTo(225));
        }

        [Test]
        public void AWhiffDoesNotDealDamage()
        {
            Play(1,new Command {Attack=true});
            Play(15);
            Assert.That(Boss.Life, Is.EqualTo(Boss.MaxLife));
        }

        [Test]
        public void HoldingCutChainsThreeDistinctContacts()
        {
            Hero.X = 70;
            Play(35,new Command {Attack=true});
            Assert.That(duel.Combo, Is.EqualTo(3));
            Assert.That(Boss.Life, Is.EqualTo(Boss.MaxLife - 50));
        }

        [TestCase(0, 79, Move.Recoil)]
        [TestCase(1, 97, Move.Guard)]
        [TestCase(2, 100, Move.Guard)]
        [TestCase(3, 100, Move.Roll)]
        public void HammerRespectsDefense(int type,int life,Move expected)
        {
            duel.Started = true;
            Hero.X = 65;
            Boss.Enter(Move.Hammer);
            Boss.Frame = type == 1 ? 13 : 20;
            Play(type == 1 ? 10 : 3,new Command {Block=type==1||type==2, Dodge=type==3, Axis=type==3?1:0});
            Assert.That(Hero.Life, Is.EqualTo(life));
            Assert.That(Hero.Move, Is.EqualTo(expected));
            if (type==2) Assert.That(Boss.Move, Is.EqualTo(Move.Recoil));
        }

        [Test]
        public void AerialCutCanReachTheHoveringBoss()
        {
            Hero.X = 65;
            Boss.Enter(Move.Vault);
            Boss.Frame = 58;
            Play(11,new Command {Jump=true});
            Play(7,new Command {Attack=true});
            Assert.That(Hero.Move, Is.EqualTo(Move.AirSpin));
            Assert.That(Boss.Life, Is.LessThan(Boss.MaxLife));
        }

        [Test]
        public void LandingTargetLocksBeforeDescent()
        {
            duel.Started = true;
            Boss.Enter(Move.Vault);
            Boss.Frame = 114;
            Play(10);
            float locked = duel.Mark;
            Play(52,new Command {Axis=1});
            Assert.That(Boss.X, Is.EqualTo(locked).Within(.1f));
            Assert.That(Boss.Y, Is.Zero);
            Assert.That(Hero.Life, Is.EqualTo(Hero.MaxLife));
        }

        [Test]
        public void UnopposedBossWinsAndDamageStops()
        {
            duel.Started = true;
            Play(2000);
            Assert.That(Hero.Life, Is.Zero);
            Assert.That(Hero.Move, Is.EqualTo(Move.Down));
            Play(40,new Command {Attack=true});
            Assert.That(Boss.Life, Is.EqualTo(Boss.MaxLife));
        }

        [Test]
        public void PursueAndCutCanWin()
        {
            for (int i=0; i<2400 && !duel.Over; i++)
            {
                float gap = Boss.X-Hero.X;
                bool close = Mathf.Abs(gap) < 175;
                Play(1,new Command {Axis=close?0:Mathf.Sign(gap), Attack=close});
                Assert.That(Mathf.Abs(Hero.X), Is.LessThanOrEqualTo(Duel.Limit));
                Assert.That(Mathf.Abs(Boss.X), Is.LessThanOrEqualTo(Duel.Limit));
            }
            Assert.That(Boss.Life, Is.Zero);
            Assert.That(Boss.Move, Is.EqualTo(Move.Down));
        }
    }
}
