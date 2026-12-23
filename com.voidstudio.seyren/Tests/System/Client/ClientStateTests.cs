using NUnit.Framework;
using Seyren.System.Client;
using UnityEngine;

namespace Seyren.Tests.System.Client
{
    [TestFixture]
    public class ClientStateTests
    {
        private ClientGameState _gameState;

        [SetUp]
        public void SetUp()
        {
            _gameState = new ClientGameState();
        }

        #region ClientUnit Tests

        [Test]
        public void Test_ClientUnit_Creation()
        {
            var unit = new ClientUnit(1, "unit-001", Vector3.zero, Quaternion.identity);
            Assert.AreEqual(1, unit.ID);
            Assert.AreEqual("unit-001", unit.RefID);
            Assert.AreEqual(Vector3.zero, unit.Position);
            Assert.AreEqual(0f, unit.HP);
            Assert.AreEqual(100f, unit.MaxHP);
            Assert.AreEqual("Idle", unit.AnimationState);
        }

        [Test]
        public void Test_ClientUnit_Health()
        {
            var unit = new ClientUnit(1, "unit-001");
            unit.MaxHP = 100f;
            unit.SetHealth(50f);

            Assert.AreEqual(50f, unit.HP);
            Assert.AreEqual(0.5f, unit.HealthPercent, 0.01f);
            Assert.IsTrue(unit.IsAlive);
        }

        [Test]
        public void Test_ClientUnit_HealthClamped()
        {
            var unit = new ClientUnit(1, "unit-001");
            unit.MaxHP = 100f;

            unit.SetHealth(150f); // Over max
            Assert.AreEqual(100f, unit.HP);

            unit.SetHealth(-10f); // Below 0
            Assert.AreEqual(0f, unit.HP);
            Assert.IsFalse(unit.IsAlive);
        }

        [Test]
        public void Test_ClientUnit_Damage()
        {
            var unit = new ClientUnit(1, "unit-001");
            unit.MaxHP = 100f;
            unit.SetHealth(100f);

            unit.TakeDamage(30f);
            Assert.AreEqual(70f, unit.HP);

            unit.Heal(20f);
            Assert.AreEqual(90f, unit.HP);
        }

        #endregion

        #region ClientAbility Tests

        [Test]
        public void Test_ClientAbility_Creation()
        {
            var ability = new ClientAbility("Fireball", 5f, 20f);
            Assert.AreEqual("Fireball", ability.ID);
            Assert.IsTrue(ability.IsAvailable);
            Assert.AreEqual(0f, ability.CooldownRemaining);
            Assert.AreEqual(20f, ability.Cost);
        }

        [Test]
        public void Test_ClientAbility_Cooldown()
        {
            var ability = new ClientAbility("Fireball", 5f);
            ability.StartCooldown(5f);

            Assert.IsFalse(ability.IsAvailable);
            Assert.AreEqual(5f, ability.CooldownRemaining);
            Assert.AreEqual(1.0f, ability.CooldownPercent, 0.01f);
        }

        [Test]
        public void Test_ClientAbility_TickCooldown()
        {
            var ability = new ClientAbility("Fireball", 5f);
            ability.StartCooldown(5f);

            ability.TickCooldown(2f);
            Assert.AreEqual(3f, ability.CooldownRemaining);
            Assert.IsFalse(ability.IsAvailable);

            ability.TickCooldown(3f);
            Assert.AreEqual(0f, ability.CooldownRemaining);
            Assert.IsTrue(ability.IsAvailable);
        }

        [Test]
        public void Test_ClientAbility_ResetCooldown()
        {
            var ability = new ClientAbility("Fireball", 5f);
            ability.StartCooldown(5f);

            ability.ResetCooldown();
            Assert.AreEqual(0f, ability.CooldownRemaining);
            Assert.IsTrue(ability.IsAvailable);
        }

        #endregion

        #region ClientBuff Tests

        [Test]
        public void Test_ClientBuff_Creation()
        {
            var buff = new ClientBuff(1, "Stun", 2f, 1, 0);
            Assert.AreEqual(1, buff.ID);
            Assert.AreEqual("Stun", buff.BuffType);
            Assert.AreEqual(2f, buff.Duration);
            Assert.IsTrue(buff.IsActive);
        }

        [Test]
        public void Test_ClientBuff_Duration()
        {
            var buff = new ClientBuff(1, "Poison", 10f);
            Assert.AreEqual(1.0f, buff.DurationPercent, 0.01f);

            buff.Tick(3f);
            Assert.AreEqual(7f, buff.Duration);
            Assert.AreEqual(0.7f, buff.DurationPercent, 0.01f);

            buff.Tick(7f);
            Assert.AreEqual(0f, buff.Duration);
            Assert.IsFalse(buff.IsActive);
        }

        [Test]
        public void Test_ClientBuff_Stacking()
        {
            var buff = new ClientBuff(1, "Poison", 5f, 3);
            Assert.AreEqual(3, buff.StackCount);

            buff.AddStack();
            Assert.AreEqual(4, buff.StackCount);

            buff.RemoveStack();
            Assert.AreEqual(3, buff.StackCount);

            buff.RemoveStack();
            buff.RemoveStack();
            buff.RemoveStack();
            Assert.AreEqual(1, buff.StackCount); // Min 1
        }

        [Test]
        public void Test_ClientBuff_Refresh()
        {
            var buff = new ClientBuff(1, "Haste", 5f);
            buff.Tick(3f);
            Assert.AreEqual(2f, buff.Duration);

            buff.Refresh();
            Assert.AreEqual(5f, buff.Duration);
        }

        #endregion

        #region ClientResource Tests

        [Test]
        public void Test_ClientResource_Creation()
        {
            var resource = new ClientResource("Mana", 80f, 100f, 5f);
            Assert.AreEqual("Mana", resource.Type);
            Assert.AreEqual(80f, resource.Current);
            Assert.AreEqual(100f, resource.Max);
            Assert.AreEqual(0.8f, resource.Percent, 0.01f);
        }

        [Test]
        public void Test_ClientResource_Spend()
        {
            var resource = new ClientResource("Energy", 100f, 100f);
            Assert.IsTrue(resource.CanSpend(30f));

            resource.Spend(30f);
            Assert.AreEqual(70f, resource.Current);

            Assert.IsFalse(resource.CanSpend(100f));
        }

        [Test]
        public void Test_ClientResource_Regeneration()
        {
            var resource = new ClientResource("Mana", 50f, 100f, 10f);
            resource.Tick(2f);

            Assert.AreEqual(70f, resource.Current);
        }

        [Test]
        public void Test_ClientResource_Clamped()
        {
            var resource = new ClientResource("Stamina", 50f, 100f);
            resource.Add(100f); // Over max
            Assert.AreEqual(100f, resource.Current);

            resource.Spend(150f); // Below 0
            Assert.AreEqual(0f, resource.Current);
        }

        #endregion

        #region ClientGameState Tests

        [Test]
        public void Test_GameState_RegisterUnit()
        {
            var unit = new ClientUnit(1, "unit-001", Vector3.zero);
            var unitSpawned = false;

            _gameState.OnUnitSpawned += (id, refId) =>
            {
                if (id == 1) unitSpawned = true;
            };

            _gameState.RegisterUnit(unit);

            Assert.IsTrue(_gameState.TryGetUnit(1, out var retrieved));
            Assert.AreEqual("unit-001", retrieved.RefID);
            Assert.IsTrue(unitSpawned);
        }

        [Test]
        public void Test_GameState_UnregisterUnit()
        {
            var unit = new ClientUnit(1, "unit-001");
            _gameState.RegisterUnit(unit);

            var unitDespawned = false;
            _gameState.OnUnitDespawned += (id, refId) =>
            {
                if (id == 1) unitDespawned = true;
            };

            _gameState.UnregisterUnit(1);

            Assert.IsFalse(_gameState.TryGetUnit(1, out _));
            Assert.IsTrue(unitDespawned);
        }

        [Test]
        public void Test_GameState_UpdateUnitHealth()
        {
            var unit = new ClientUnit(1, "unit-001");
            unit.MaxHP = 100f;
            _gameState.RegisterUnit(unit);

            var healthChanged = false;
            _gameState.OnUnitHealthChanged += (id, hp, maxHp) =>
            {
                if (id == 1 && Mathf.Approximately(hp, 75f)) healthChanged = true;
            };

            _gameState.UpdateUnitHealth(1, 75f, 100f);

            Assert.IsTrue(_gameState.TryGetUnit(1, out var retrieved));
            Assert.AreEqual(75f, retrieved.HP);
            Assert.IsTrue(healthChanged);
        }

        [Test]
        public void Test_GameState_Abilities()
        {
            var ability = new ClientAbility("Fireball", 5f);
            var availabilityChanged = false;

            _gameState.OnAbilityAvailableChanged += (id, available, cooldown) =>
            {
                if (id == "Fireball" && !available) availabilityChanged = true;
            };

            _gameState.RegisterAbility(ability);
            _gameState.SetAbilityCooldown("Fireball", 5f);

            Assert.IsTrue(_gameState.TryGetAbility("Fireball", out var retrieved));
            Assert.IsFalse(retrieved.IsAvailable);
            Assert.IsTrue(availabilityChanged);
        }

        [Test]
        public void Test_GameState_Buffs()
        {
            var unit = new ClientUnit(1, "unit-001");
            _gameState.RegisterUnit(unit);

            var buffApplied = false;
            _gameState.OnBuffApplied += (unitId, buffType, duration, stacks) =>
            {
                if (unitId == 1 && buffType == "Stun") buffApplied = true;
            };

            _gameState.ApplyBuff(1, 1, "Stun", 2f);

            Assert.IsTrue(_gameState.TryGetBuff(1, out var buff));
            Assert.AreEqual("Stun", buff.BuffType);
            Assert.IsTrue(buffApplied);
        }

        [Test]
        public void Test_GameState_Resources()
        {
            var resource = new ClientResource("Mana", 100f, 100f);
            var resourceChanged = false;

            _gameState.OnResourceChanged += (type, current, max) =>
            {
                if (type == "Mana") resourceChanged = true;
            };

            _gameState.RegisterResource(resource);
            _gameState.UpdateResource("Mana", 50f);

            Assert.IsTrue(_gameState.TryGetResource("Mana", out var retrieved));
            Assert.AreEqual(50f, retrieved.Current);
            Assert.IsTrue(resourceChanged);
        }

        [Test]
        public void Test_GameState_Tick()
        {
            var ability = new ClientAbility("Fireball", 5f);
            ability.StartCooldown(5f);
            _gameState.RegisterAbility(ability);

            _gameState.Tick(2f);

            Assert.IsTrue(_gameState.TryGetAbility("Fireball", out var retrieved));
            Assert.AreEqual(3f, retrieved.CooldownRemaining);
        }

        [Test]
        public void Test_GameState_Clear()
        {
            var unit = new ClientUnit(1, "unit-001");
            _gameState.RegisterUnit(unit);

            _gameState.Clear();

            Assert.IsFalse(_gameState.TryGetUnit(1, out _));
            Assert.AreEqual(0, _gameState.Units.Count);
        }

        #endregion
    }
}
