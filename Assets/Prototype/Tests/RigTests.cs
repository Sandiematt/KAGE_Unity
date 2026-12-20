using NUnit.Framework;
using UnityEngine;

namespace InkDuel.Tests
{
    internal sealed class RigTests
    {
        [Test]
        public void FirstTickKeepsTheOpeningStance()
        {
            var d=new Duel();
            Vector2 hero=d.Hero.Rig.Head, boss=d.Oni.Rig.Head, staff=d.Oni.Rig.Tip;
            d.Tick(default);
            Assert.That(Vector2.Distance(hero,d.Hero.Rig.Head),Is.LessThan(1));
            Assert.That(Vector2.Distance(boss,d.Oni.Rig.Head),Is.LessThan(1));
            Assert.That(Vector2.Distance(staff,d.Oni.Rig.Tip),Is.LessThan(2));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GroundedStrideSupportsBodyWithoutFootSlip(bool walk)
        {
            var d=new Duel();
            var h=d.Hero;
            h.X=-535;
            var c=new Command { Axis=1, Walk=walk };
            int samples=0;
            d.Buffer(c);
            for(int i=0;i<114;i++)
            {
                Vector2 a=h.Rig.Rear,b=h.Rig.Lead;
                d.Tick(c);
                if(i<25) continue;
                foreach(bool rear in new[]{false,true})
                {
                    Vector2 old=rear?a:b, now=rear?h.Rig.Rear:h.Rig.Lead;
                    if(old.y>.01f || now.y>.01f) continue;
                    Assert.That(now.x,Is.EqualTo(old.x).Within(.1f));
                    samples++;
                }
            }
            Assert.That(samples,Is.GreaterThan(30));
            Assert.That(h.Run,Is.EqualTo(walk?0:1));
        }

        [Test]
        public void CutTraceTracksRigidBladeOnEverySubstepAndClearsAfterRecovery()
        {
            var d=new Duel();
            var c=new Command {Attack=true};
            d.Buffer(c);
            int samples=0;
            for(int i=0;i<86;i++)
            {
                d.Tick(c);
                c.Attack=false;
                Skeleton rig=d.Hero.Rig;
                Sweep sample=rig.Trace(0);
                Assert.That(Vector2.Distance(rig.Grip,rig.Tip),Is.EqualTo(96).Within(.01f));
                if(sample.Move==Move.Ready) continue;
                Assert.That(sample.Move,Is.EqualTo(Move.Cut));
                Assert.That(sample.Tip,Is.EqualTo(rig.Tip));
                Assert.That(sample.Time,Is.EqualTo(d.Clock));
                samples++;
            }
            Assert.That(samples,Is.GreaterThan(10));
            foreach(var s in d.Hero.Rig.History) Assert.That(s.Move,Is.EqualTo(Move.Ready));
        }

        [Test]
        public void StaffTipRemainsPlantedThroughWeightTransfer()
        {
            var d=new Duel {Started=true};
            d.Oni.Enter(Move.Vault);
            Vector2 plant=default;
            for(int i=0;i<154;i++)
            {
                d.Tick(default);
                if(d.Oni.Frame<31) continue;
                var rig=d.Oni.Rig;
                if(d.Oni.Frame==31) plant=rig.Tip;
                Assert.That(plant.y,Is.EqualTo(0).Within(.1f));
                Assert.That(Vector2.Distance(plant,rig.Tip),Is.LessThan(.1f));
                Assert.That(Vector2.Distance(rig.Free,rig.Grip),Is.LessThanOrEqualTo(94.1f));
            }
        }

        [Test]
        public void HitStopFreezesTheSkeletalPoseAndCloth()
        {
            var d=new Duel();
            d.Hero.X=72;
            var c=new Command { Attack=true };
            d.Buffer(c);
            for(int i=0;i<24 && d.Freeze==0;i++) d.Tick(c);
            Assert.That(d.Freeze,Is.Positive);
            Skeleton r=d.Hero.Rig;
            Vector2 tip=r.Tip,tail=r.Scarf.Points[8];
            int index=r.Cursor;
            while(d.Freeze>0) d.Tick(default);
            Assert.That(r.Tip,Is.EqualTo(tip));
            Assert.That(r.Scarf.Points[8],Is.EqualTo(tail));
            Assert.That(r.Cursor,Is.EqualTo(index));
        }
    }
}
