using System.Collections.Generic;
using NUnit.Framework;
using Seyren.Universe;
using UnityEngine;

namespace Seyren.Tests.Universe
{
    public class ShadowcasterTests
    {
        private static Shadowcaster Lit(int width, int height, int x, int y, int radius, int sourceHeight = 0)
        {
            var caster = new Shadowcaster(width, height);
            caster.RegisterLightSource(new LightSource("source", new Vector2Int(x, y), radius, sourceHeight));
            return caster;
        }

        [Test]
        public void AnObstacleHidesWhatIsBehindItAndIsSeenItself()
        {
            var caster = Lit(21, 21, 10, 10, 8);
            caster.AddObstacle(13, 10, 0);

            caster.Compute();

            Assert.IsTrue(caster.IsVisible(12, 10), "in front of it");
            Assert.IsTrue(caster.IsVisible(13, 10), "its face");
            Assert.AreEqual(TileType.Obstacle, caster.GetCell(13, 10).Type);
            Assert.IsFalse(caster.IsVisible(14, 10), "right behind it");
            Assert.IsFalse(caster.IsVisible(17, 10), "far behind it");
            Assert.AreEqual(TileType.Hidden, caster.GetCell(17, 10).Type);
            Assert.IsTrue(caster.IsVisible(16, 14), "beside its shadow");
            Assert.IsTrue(caster.IsVisible(4, 10), "the other way");
        }

        [Test]
        public void AGridThatIsNotSquareIsSeenRowByRow()
        {
            var caster = Lit(30, 20, 25, 15, 6);

            caster.Compute();

            Assert.IsTrue(caster.IsVisible(29, 15));
            Assert.IsTrue(caster.IsVisible(25, 19));
            Assert.IsTrue(caster.IsVisible(20, 15));
            Assert.IsFalse(caster.IsVisible(18, 15), "past the radius");
            var colors = caster.GetColors(1);
            Assert.AreEqual(600, colors.Length);
            Assert.AreEqual(0, colors[25 + 15 * 30].a, "the source's tile, at x + y * width, is clear");
            Assert.AreEqual(1, colors[2 + 3 * 30].a, "a tile out of sight is fog");
        }

        [Test]
        public void ASourceSeesItsRadiusAndNoFarther()
        {
            var caster = Lit(21, 21, 10, 10, 5);

            caster.Compute();

            Assert.IsTrue(caster.IsVisible(15, 10));
            Assert.IsFalse(caster.IsVisible(16, 10));
            Assert.IsTrue(caster.IsVisible(13, 14), "5 away");
            Assert.IsFalse(caster.IsVisible(14, 14), "5.66 away");
        }

        [Test]
        public void ASourceAtTheGridsEdgeSeesInsideIt()
        {
            var caster = Lit(10, 10, 0, 0, 5);

            caster.Compute();

            Assert.IsTrue(caster.IsVisible(5, 0));
            Assert.IsTrue(caster.IsVisible(3, 3));
            Assert.IsFalse(caster.IsVisible(-1, 0));
        }

        [Test]
        public void ASourceAboveALowObstacleSeesOverIt()
        {
            var low = Lit(21, 21, 10, 10, 8, sourceHeight: 1);
            low.AddObstacle(13, 10, 0, obstacleHeight: 2);
            var high = Lit(21, 21, 10, 10, 8, sourceHeight: 3);
            high.AddObstacle(13, 10, 0, obstacleHeight: 2);

            low.Compute();
            high.Compute();

            Assert.IsFalse(low.IsVisible(16, 10), "lower than the obstacle");
            Assert.IsTrue(high.IsVisible(16, 10), "higher than the obstacle");
        }

        [Test]
        public void TwoSourcesSeeWhatEitherSees()
        {
            var caster = new Shadowcaster(31, 11);
            caster.RegisterLightSource(new LightSource("a", new Vector2Int(3, 5), 6, 0));
            caster.RegisterLightSource(new LightSource("b", new Vector2Int(27, 5), 6, 0));

            caster.Compute();

            Assert.IsTrue(caster.IsVisible(8, 5));
            Assert.IsTrue(caster.IsVisible(22, 5));
            Assert.IsFalse(caster.IsVisible(15, 5), "between them, out of both radii");
        }

        [Test]
        public void ResetHidesEverythingAndKeepsTheObstacles()
        {
            var caster = Lit(21, 21, 10, 10, 8);
            caster.AddObstacle(13, 10, 0);
            caster.Compute();

            caster.Reset();

            Assert.IsFalse(caster.IsVisible(10, 10));
            Assert.AreEqual(TileType.Hidden, caster.GetCell(12, 10).Type);
            Assert.AreEqual(TileType.Obstacle, caster.GetCell(13, 10).Type);

            caster.ClearObstacles();
            caster.Compute();

            Assert.IsTrue(caster.IsVisible(17, 10), "nothing in the way any more");
        }

        [Test]
        public void SightIsSymmetricBetweenFloorTiles()
        {
            const int size = 31, radius = 9;
            var random = new global::System.Random(7);
            var walls = new HashSet<Vector2Int>();
            while (walls.Count < 70) walls.Add(new Vector2Int(random.Next(size), random.Next(size)));
            var sources = new List<Vector2Int>();
            while (sources.Count < 30)
            {
                var at = new Vector2Int(random.Next(size), random.Next(size));
                if (!walls.Contains(at) && !sources.Contains(at)) sources.Add(at);
            }

            var sees = new Dictionary<Vector2Int, Shadowcaster>();
            foreach (var at in sources)
            {
                var caster = Lit(size, size, at.x, at.y, radius);
                foreach (var wall in walls) caster.AddObstacle(wall.x, wall.y, 0);
                caster.Compute();
                sees[at] = caster;
            }

            foreach (var a in sources)
                foreach (var b in sources)
                    Assert.AreEqual(sees[a].IsVisible(b.x, b.y), sees[b].IsVisible(a.x, a.y), $"{a} and {b}");
        }
    }
}
