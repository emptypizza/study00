using System;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NightOrchard.Tests
{
    public class OrchardTests
    {
        static Orchard TestBasket()
        {
            var g=new Orchard();
            g.S.fruit.Clear();
            g.S.phase=Phase.Settling;
            return g;
        }
        static Fruit Add(Orchard g,int tier,float x,float y,float vy=0)
        {
            var f=new Fruit{id=g.S.nextId++,tier=tier,x=x,y=y,vy=vy};
            g.S.fruit.Add(f);
            return f;
        }
        static void Done(Orchard g,float tilt=0)
        {
            int n=1600;
            while(g.Busy && n-->0)g.Step(tilt);
            Assert.IsFalse(g.Busy,"turn stalled");
            Assert.IsTrue(GroveFile.Valid(g.S),"invalid rest state");
        }
        [Test] public void CentreOpensAnUpgrade()
        {
            var g=new Orchard();
            var signals=new List<Pulse>();
            g.Feedback=e=>signals.Add(e.Kind);
            Assert.IsTrue(g.Shoot(0,-1));
            Assert.IsFalse(g.Shoot(.5f,-1));
            Assert.IsFalse(g.Buy(Upgrade.Power));
            Done(g);
            Assert.AreEqual(2,g.S.turn);
            Assert.AreEqual(2,g.S.broken);
            Assert.AreEqual(3,g.S.merges);
            Assert.AreEqual(6,g.P.seeds);
            Assert.AreEqual(g.S.score,g.P.best);
            Assert.AreEqual(Pulse.Fire,signals.First());
            Assert.AreEqual(Pulse.Ready,signals.Last());
            Assert.AreEqual(2,signals.Count(s=>s==Pulse.Pop));
            Assert.IsTrue(g.Buy(Upgrade.Volley));
            Assert.AreEqual(1,g.P.seeds);
            Assert.AreEqual(4,g.Balls);
        }

        [Test] public void OpeningQuarterDegreeSweep()
        {
            var path=new PathNode[8];
            int withMerge=0,withPurchase=0;
            for(int i=-300;i<=300;i++)
            {
                var g=new Orchard();
                int first=0;
                g.Feedback=e=>{ if(e.Kind==Pulse.Hit&&first==0)first=e.Count; };
                double a=i*Math.PI/720;
                float dx=(float)Math.Sin(a),dy=-(float)Math.Cos(a);
                int count=g.Predict(dx,dy,path);
                Assert.Greater(count,0);
                int prediction=path[count-1].brick;
                g.Shoot(dx,dy);
                Done(g);
                Assert.AreEqual(prediction,first,$"first collision at {i/4f} degrees");
                Assert.AreEqual(Phase.Ready,g.S.phase,$"loss on first shot at {i/4f} degrees");
                if(g.S.merges>0)withMerge++;
                if(g.P.seeds>=g.Price(Upgrade.Volley))withPurchase++;
            }
            Debug.Log($"SWEEP total=601 merged={withMerge} upgrade={withPurchase}");
            Assert.Greater(withMerge,450);
            Assert.Greater(withPurchase,300);
        }
        [Test] public void InvalidInputAndReflectedRays()
        {
            var g=new Orchard();
            Assert.IsFalse(g.Shoot(float.NaN,-1));
            Assert.IsFalse(g.Shoot(float.PositiveInfinity,1));
            Assert.IsFalse(g.Shoot(0,0));
            Assert.IsFalse(g.Buy((Upgrade)3));
            Assert.AreEqual(0,g.Predict(1,-1,Array.Empty<PathNode>()));
            var path=new PathNode[10];
            int n=g.Predict(2,-1,path);
            Assert.Greater(n,1);
            Assert.That(path[0].x,Is.EqualTo(700-Orchard.SeedR).Within(.01f));
            Assert.IsTrue(g.Shoot(100,0));
            Assert.LessOrEqual(g.S.lastDy,-.2349f);
            Done(g);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        [TestCase(4)] [TestCase(5)] [TestCase(6)]
        public void TwoEqualFruitBecomeOneLargerFruit(int tier)
        {
            var g=TestBasket();
            float r=Orchard.Radius(tier);
            Add(g,tier,350-r+.1f,230);
            Add(g,tier,350+r-.1f,230);
            g.Step();
            Assert.AreEqual(1,g.S.fruit.Count);
            Assert.AreEqual(tier+1,g.S.fruit[0].tier);
            Assert.IsTrue(g.S.fruit[0].R>r);
            Assert.Less(g.S.fruit[0].vy,0);
            Done(g);
            Assert.AreEqual(1,g.S.merges);
            Assert.AreEqual(1,g.P.lifetimeMerges);
            Assert.AreEqual(tier==6?1:0,g.S.oranges);
            Assert.AreEqual(tier==6?1:0,g.S.firstOrange);
            Assert.AreEqual(tier==6?6:1,g.S.energy);
        }
        [Test] public void SimultaneousTripleCannotUseAFruitTwice()
        {
            var g=TestBasket();
            for(int i=0;i<3;i++)Add(g,1,260+60*i,240);
            Done(g);
            CollectionAssert.AreEquivalent(new[]{1,2},g.S.fruit.Select(f=>f.tier));
            Assert.AreEqual(1,g.S.merges);
        }
        [Test] public void DifferentTiersAndStonesCannotFuse()
        {
            var g=TestBasket();
            Add(g,1,100,230);Add(g,2,150,200);Add(g,-1,420,200);Add(g,-1,480,240);
            Done(g);
            Assert.AreEqual(0,g.S.merges);
            Assert.AreEqual(4,g.S.fruit.Count);
        }
        [Test] public void SecondOrangePairClearsNearbyStones()
        {
            var g=TestBasket();
            Add(g,7,260,240);Add(g,7,481,240);Add(g,Orchard.Stone,100,310);
            int clear=0,harvest=0;
            g.Feedback=e=>{if(e.Kind==Pulse.Harvest)harvest++;if(e.Kind==Pulse.Clear)clear++;};
            Done(g);
            Assert.AreEqual(0,g.S.fruit.Count);
            Assert.AreEqual(1,clear);Assert.AreEqual(1,harvest);
            Assert.IsTrue(g.CanPress);
            Assert.AreEqual(0,g.S.oranges,"only count oranges on creation");
        }

        [Test] public void CrossingIsImmediateAndTerminal()
        {
            var g=TestBasket();
            var fruit=Add(g,0,241,27.25f,-87);
            int ends=0;g.Feedback=e=>{if(e.Kind==Pulse.End)ends++;};
            g.Step();
            Assert.AreEqual(Ending.Full,g.S.reason);
            Assert.AreEqual(Phase.Over,g.S.phase);
            Assert.AreEqual(fruit.id,g.S.lostId);
            var before=JsonUtility.ToJson(g.S);
            for(int i=0;i<100;i++)g.Step(1);
            Assert.IsFalse(g.Shoot(0,-1));
            Assert.IsFalse(g.Press(fruit.id));
            Assert.IsFalse(g.Buy(Upgrade.Volley));
            Assert.AreEqual(before,JsonUtility.ToJson(g.S));
            Assert.AreEqual(1,ends);
        }
        [Test] public void RecoilAboveLineEndsOnThatStep()
        {
            var g=TestBasket();
            Add(g,0,300,37);Add(g,0,350,37);
            g.Step();
            Assert.AreEqual(1,g.S.merges);
            Assert.AreEqual(Phase.Settling,g.S.phase);
            int steps=0;
            while(g.Busy && steps++<30){Assert.GreaterOrEqual(g.Headroom,0);g.Step();}
            Assert.AreEqual(Ending.Recoil,g.S.reason);
            Assert.Less(g.Headroom,0);
        }
        [Test] public void GrowthAcrossLineImmediatelyEnds()
        {
            var g=TestBasket();
            Add(g,6,250,100);Add(g,6,420,100);
            g.Step();
            Assert.AreEqual(Ending.Recoil,g.S.reason);
            Assert.AreEqual(Phase.Over,g.S.phase);
            Assert.AreEqual(1,g.S.oranges);
        }
        [Test] public void FallingAtTheRimDoesNotLoseUntilObstructed()
        {
            var g=TestBasket();
            g.S.falling.Add(new Fall{tier=1,duration=.1f,left=.001f,x=200});
            g.Step();Assert.Greater(g.Headroom,0);
            Done(g);Assert.AreEqual(Phase.Ready,g.S.phase);
            Assert.That(g.Headroom,Is.EqualTo(g.Bottom-66).Within(.1f));
        }
        [Test] public void LastRowCreatesAStoneButNeverForSun()
        {
            var g=new Orchard();
            g.S.bricks.Clear();
            for(int i=0;i<2;i++)g.S.bricks.Add(new Brick{id=g.S.nextId++,col=i,row=5,hp=1,max=1,tier=i==0?0:8});
            g.Shoot(0,-1);Done(g);
            Assert.AreEqual(1,g.S.fruit.Count(f=>f.tier==Orchard.Stone));
            Assert.AreEqual(1,g.S.falls);
        }
        [Test] public void BreakingSunIncreasesOnlySubsequentVolley()
        {
            var g=new Orchard();
            g.S.bricks.Clear();
            g.S.bricks.Add(new Brick{id=g.S.nextId++,col=3,row=4,hp=1,max=1,tier=Orchard.Sun});
            g.Shoot(0,-1);Done(g);
            Assert.AreEqual(3,g.S.launched);
            Assert.AreEqual(4,g.Balls);
            Assert.AreEqual(0,g.S.fallsTotal);
        }
        [Test] public void SteeringChangesFruitPosition()
        {
            var a=TestBasket();
            Add(a,0,350,60);
            var b=new Orchard(a.S.Copy());
            Done(a,-.6f);Done(b,.6f);
            Assert.Less(a.S.fruit[0].x,300);
            Assert.Greater(b.S.fruit[0].x,400);
            Assert.AreEqual(a.S.turn,b.S.turn);
        }
        [Test] public void HarvestDrainsOnlyOnValidPickAndGivesOneVolleyBonus()
        {
            var g=new Orchard();
            g.S.energy=Orchard.Charge;
            var f=g.S.fruit[0];var turn=g.S.turn;
            Assert.AreEqual(f,g.FruitAt(f.x,f.y));
            Assert.IsFalse(g.Press(-100));
            Assert.IsTrue(g.Press(f.id));
            Assert.IsFalse(g.Press(f.id));
            Done(g);
            Assert.AreEqual(turn,g.S.turn);
            Assert.AreEqual(5,g.Balls);
            Assert.AreEqual(0,g.S.energy);
            g.Shoot(0,-1);Assert.AreEqual(5,g.S.pending);
            Assert.AreEqual(3,g.Balls);
            Done(g);Assert.AreEqual(5,g.S.launched);
        }
        [Test] public void ExpansionMovesSettledFruitByTheExactFloorDelta()
        {
            var g=new Orchard();
            g.P.seeds=999999;
            for(int i=0;i<5;i++)
            {
                float old=g.Headroom;
                Assert.IsTrue(g.Buy(Upgrade.Depth));
                Assert.AreEqual(old+17,g.Headroom);
                foreach(var f in g.S.fruit)Assert.AreEqual(g.Bottom,f.y+f.R);
            }
        }
        [TestCase(Upgrade.Depth,5)] [TestCase(Upgrade.Power,5)] [TestCase(Upgrade.Volley,7)]
        public void UpgradeCostsEscalateAndCap(Upgrade kind,int n)
        {
            var g=new Orchard();
            int prev=0;
            for(int i=0;i<n;i++)
            {
                int cost=g.Price(kind);
                Assert.Greater(cost,prev);
                g.P.seeds=cost-1;
                Assert.IsFalse(g.Buy(kind));
                Assert.AreEqual(cost-1,g.P.seeds);
                g.P.seeds++;
                Assert.IsTrue(g.Buy(kind));
                Assert.AreEqual(0,g.P.seeds);
                prev=cost;
            }
            Assert.AreEqual(0,g.Price(kind));
            Assert.IsFalse(g.Buy(kind));
        }
        [TestCase(true)] [TestCase(false)] public void ReplayKeepsGrowthAndHonoursSeed(bool same)
        {
            var g=new Orchard();var seed=g.S.seed;
            g.Shoot(0,-1);Done(g);
            g.Buy(Upgrade.Volley);
            var record=g.P.Copy();
            g.Restart(same);Assert.AreEqual(2,g.S.turn);
            g.S.phase=Phase.Over;g.S.reason=Ending.Full;
            g.Restart(same);
            Assert.AreEqual(1,g.S.turn);
            Assert.AreEqual(0,g.S.score);
            Assert.AreEqual(record.best,g.P.best);
            Assert.AreEqual(record.seeds,g.P.seeds);
            Assert.AreEqual(4,g.Balls);
            Assert.AreEqual(2,g.P.runs);
            Assert.AreEqual(same,g.S.seed==seed);
        }

        [Test] public void NoRunMutatesItsSimulationCopy()
        {
            var g=new Orchard();var copy=g.S.Copy();
            string start=JsonUtility.ToJson(copy);
            g.Shoot(.5f,-.7f);Done(g);
            Assert.AreEqual(start,JsonUtility.ToJson(copy));
            var b=new Orchard(copy);b.Shoot(.5f,-.7f);Done(b);
            Assert.AreEqual(JsonUtility.ToJson(g.S),JsonUtility.ToJson(b.S));
        }
    }
}
