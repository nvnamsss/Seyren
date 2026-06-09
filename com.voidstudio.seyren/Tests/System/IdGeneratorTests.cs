using NUnit.Framework;
using Seyren.System.Common;
using Seyren.System.Units;
using Seyren.System.Items;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Seyren.Tests.System
{
    /// <summary>
    /// Tests for AutoIncrementIdGenerator<T> to verify correct int ID allocation
    /// </summary>
    [TestFixture]
    public class IdGeneratorTests
    {
        private AutoIncrementIdGenerator<IUnit> unitIdGen;
        private AutoIncrementIdGenerator<IItem> itemIdGen;

        [SetUp]
        public void Setup()
        {
            unitIdGen = new AutoIncrementIdGenerator<IUnit>();
            itemIdGen = new AutoIncrementIdGenerator<IItem>();
        }

        [TearDown]
        public void TearDown()
        {
            unitIdGen?.ResetGenerator();
            itemIdGen?.ResetGenerator();
        }

        #region Sequential ID Allocation Tests

        [Test]
        public void GetNextId_SequentialCalls_ReturnsIncrementingInts()
        {
            // Act
            int id1 = unitIdGen.GetNextId();
            int id2 = unitIdGen.GetNextId();
            int id3 = unitIdGen.GetNextId();
            int id4 = unitIdGen.GetNextId();
            int id5 = unitIdGen.GetNextId();

            // Assert
            Assert.AreEqual(1, id1, "First ID should be 1");
            Assert.AreEqual(2, id2, "Second ID should be 2");
            Assert.AreEqual(3, id3, "Third ID should be 3");
            Assert.AreEqual(4, id4, "Fourth ID should be 4");
            Assert.AreEqual(5, id5, "Fifth ID should be 5");
        }

        [Test]
        public void GetNextId_NoIDIsZero_FirstIDStartsAtOne()
        {
            // Act
            int firstId = unitIdGen.GetNextId();

            // Assert
            Assert.GreaterOrEqual(firstId, 1, "IDs must never be 0 (used for empty slots)");
            Assert.AreEqual(1, firstId, "First ID should be exactly 1");
        }

        #endregion

        #region Multi-Type Isolation Tests

        [Test]
        public void MultipleGenerators_DifferentTypes_DontCollide()
        {
            // Act - Get IDs from both generators
            int unitId1 = unitIdGen.GetNextId();
            int itemId1 = itemIdGen.GetNextId();
            int unitId2 = unitIdGen.GetNextId();
            int itemId2 = itemIdGen.GetNextId();

            // Assert - Each generator maintains its own sequence
            Assert.AreEqual(1, unitId1, "First Unit ID should be 1");
            Assert.AreEqual(1, itemId1, "First Item ID should be 1 (separate counter)");
            Assert.AreEqual(2, unitId2, "Second Unit ID should be 2");
            Assert.AreEqual(2, itemId2, "Second Item ID should be 2 (separate counter)");
        }

        [Test]
        public void PerTypeIsolation_SeparateCountersPerType_VerifyIndependence()
        {
            // Arrange - Unit ID generator advances further
            for (int i = 0; i < 10; i++)
            {
                unitIdGen.GetNextId(); // Advances to ID 11
            }

            // Act - Item generator should still start at 1
            int firstItemId = itemIdGen.GetNextId();

            // Assert
            Assert.AreEqual(11, unitIdGen.GetNextId(), "Unit generator should be at 11");
            Assert.AreEqual(1, firstItemId, "Item ID should start at 1 regardless of Unit generator state");
        }

        #endregion

        #region Reset Tests

        [Test]
        public void ResetGenerator_AfterAllocation_ClearsCounter()
        {
            // Arrange - Allocate several IDs
            unitIdGen.GetNextId();
            unitIdGen.GetNextId();
            unitIdGen.GetNextId();

            // Act - Reset
            unitIdGen.ResetGenerator();
            int postResetId = unitIdGen.GetNextId();

            // Assert
            Assert.AreEqual(1, postResetId, "After reset, generator should start from 1 again");
        }

        [Test]
        public void ResetGenerator_MultipleResets_RestartFromOneEachTime()
        {
            // Act & Assert - Multiple reset cycles
            for (int cycle = 0; cycle < 3; cycle++)
            {
                int id1 = unitIdGen.GetNextId();
                int id2 = unitIdGen.GetNextId();
                
                Assert.AreEqual(1, id1, $"Cycle {cycle}: First ID after reset should be 1");
                Assert.AreEqual(2, id2, $"Cycle {cycle}: Second ID after reset should be 2");

                unitIdGen.ResetGenerator();
            }
        }

        #endregion

        #region Thread Safety Tests

        [Test]
        public void GetNextId_ParallelAccess_NoCollisions()
        {
            // Arrange
            HashSet<int> allocatedIds = new HashSet<int>();
            object lockObj = new object();

            // Act - Concurrent calls from multiple threads
            Parallel.For(0, 100, i =>
            {
                int id = unitIdGen.GetNextId();
                lock (lockObj)
                {
                    allocatedIds.Add(id);
                }
            });

            // Assert - All 100 IDs are unique (no collisions)
            Assert.AreEqual(100, allocatedIds.Count, "All 100 allocated IDs should be unique");
            
            // Verify IDs are in range [1, 100]
            foreach (int id in allocatedIds)
            {
                Assert.GreaterOrEqual(id, 1, "ID must be >= 1");
                Assert.LessOrEqual(id, 100, "ID must be <= 100 for 100 allocations");
            }
        }

        #endregion

        #region Practical Usage Tests

        [Test]
        public void GetNextId_LargeNumberOfAllocations_HandlesScalability()
        {
            // Act - Allocate 1000 IDs
            int lastId = 0;
            for (int i = 0; i < 1000; i++)
            {
                lastId = unitIdGen.GetNextId();
            }

            // Assert
            Assert.AreEqual(1000, lastId, "1000th ID should be 1000");
        }

        [Test]
        public void GetNextId_AllPositiveInts_NoZeroOrNegative()
        {
            // Act - Get many IDs
            for (int i = 0; i < 50; i++)
            {
                int id = unitIdGen.GetNextId();
                
                // Assert each ID
                Assert.Greater(id, 0, $"ID at iteration {i} should be positive (got {id})");
                Assert.Less(id, int.MaxValue, $"ID at iteration {i} should be within int range");
            }
        }

        #endregion
    }
}
