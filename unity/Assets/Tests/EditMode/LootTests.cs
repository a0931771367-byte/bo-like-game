using System.Collections.Generic;
using BoLike.Data;
using BoLike.Sim;
using NUnit.Framework;

namespace BoLike.Tests
{
    /// <summary>設計文件 09 §9: barrel placement and drops come from the seed; any player attack breaks a barrel.</summary>
    public class LootTests
    {
        static World NewWorld()
        {
            var w = new World();
            var cls = GameDb.Class("swordsman");
            w.Player = new Player(w, 200, World.LanePx, cls, Systems.ClassProgress.New(cls));
            return w;
        }

        [Test]
        public void BarrelsStandNear35And70PercentAndRepeatForTheSameSeed()
        {
            for (ulong seed = 1; seed < 200; seed++)
            {
                var xs = RoomLoot.Place(seed, 2, 2400, null, null);
                Assert.AreEqual(2, xs.Count);
                Assert.That(xs[0], Is.InRange(2400 * 0.35f - 60, 2400 * 0.35f + 60));
                Assert.That(xs[1], Is.InRange(2400 * 0.70f - 60, 2400 * 0.70f + 60));
                CollectionAssert.AreEqual(xs, RoomLoot.Place(seed, 2, 2400, null, null));
            }
        }

        [Test]
        public void BarrelsAvoidWaterIcePoisonAndTheEnds()
        {
            var f = new RoomFeatures
            {
                water = new List<RoomFeatures.Span> { new RoomFeatures.Span { x0 = 700, x1 = 1000 } },
                ice = new List<RoomFeatures.Span> { new RoomFeatures.Span { x0 = 1500, x1 = 1800 } },
            };
            var poison = new List<float> { 1150 };
            for (ulong seed = 1; seed < 200; seed++)
            {
                var xs = RoomLoot.Place(seed, 0, 2400, f, poison);
                Assert.AreEqual(2, xs.Count, "seed " + seed);
                Assert.That(System.Math.Abs(xs[0] - xs[1]), Is.GreaterThanOrEqualTo(300));
                foreach (var x in xs)
                {
                    Assert.That(x, Is.InRange(250, 2150));
                    Assert.IsFalse(x > 700 - 34 && x < 1000 + 34, "in water");
                    Assert.IsFalse(x > 1500 - 34 && x < 1800 + 34, "on ice");
                    Assert.That(System.Math.Abs(x - 1150), Is.GreaterThanOrEqualTo(90));
                }
            }
        }

        [Test]
        public void DropRatesFollowTheTableAndTheGemBarrelIsInTheFirstFourRooms()
        {
            var count = new Dictionary<LootKind, int>();
            int total = 0;
            for (ulong seed = 1; seed <= 2000; seed++)
            {
                var (room, barrel) = RoomLoot.GemBarrel(seed);
                Assert.That(room, Is.InRange(0, 3));
                Assert.That(barrel, Is.InRange(0, 1));
                Assert.AreEqual((room, barrel), RoomLoot.GemBarrel(seed));
                for (int r = 0; r < 4; r++)
                    for (int b = 0; b < 2; b++)
                    {
                        var k = RoomLoot.Drop(seed, r, b);
                        Assert.AreEqual(k, RoomLoot.Drop(seed, r, b));
                        count[k] = count.TryGetValue(k, out int c) ? c + 1 : 1;
                        total++;
                    }
            }
            Assert.That(count[LootKind.Heal] / (float)total, Is.EqualTo(0.50f).Within(0.03f));
            Assert.That(count[LootKind.Stardust] / (float)total, Is.EqualTo(0.25f).Within(0.03f));
            Assert.That(count[LootKind.Sp] / (float)total, Is.EqualTo(0.15f).Within(0.03f));
            Assert.That(count[LootKind.Potion] / (float)total, Is.EqualTo(0.10f).Within(0.03f));
        }

        [Test]
        public void AMeleeSwingBreaksTheBarrelInFrontOnly()
        {
            var w = NewWorld();
            var front = new Breakable { x = 280, y = World.LanePx };
            var behind = new Breakable { x = 90, y = World.LanePx, index = 1 };
            w.Breakables.Add(front); w.Breakables.Add(behind);
            int broken = 0;
            w.BreakableBroken += _ => broken++;
            w.Player.facing = 1;
            w.StrikeFront(w.Player, w.Enemies, 90, 45, t => new HitInfo { damage = 1, dir = 1, source = w.Player });
            Assert.IsTrue(front.broken);
            Assert.IsFalse(behind.broken);
            w.StrikeFront(w.Player, w.Enemies, 90, 45, t => new HitInfo { damage = 1, dir = 1, source = w.Player });
            Assert.AreEqual(1, broken, "a barrel breaks once");
        }

        [Test]
        public void ThePlayersShotBreaksABarrelButAnEnemyShotDoesNot()
        {
            var w = NewWorld();
            var b = new Breakable { x = 600, y = World.LanePx };
            w.Breakables.Add(b);
            w.SpawnProjectile(new ProjectileOpts { owner = w.Player, x = 900, y = World.LanePx, z = 30, dir = -1, speed = 600, range = 900, targets = Team.Player, make = t => new HitInfo { damage = 1, dir = -1 } });
            for (int i = 0; i < 40; i++) w.Step(1f / 60f);
            Assert.IsFalse(b.broken, "enemies never break barrels");
            w.SpawnProjectile(new ProjectileOpts { owner = w.Player, x = 300, y = World.LanePx, z = 30, dir = 1, speed = 600, range = 900, targets = Team.Enemy, make = t => new HitInfo { damage = 1, dir = 1 } });
            for (int i = 0; i < 40; i++) w.Step(1f / 60f);
            Assert.IsTrue(b.broken);
        }
    }
}
