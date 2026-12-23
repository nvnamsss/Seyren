using NUnit.Framework;
using Seyren.System.Networking;
using System;
using System.Collections.Generic;

namespace Seyren.Tests.System.Networking
{
    [TestFixture]
    public class NetworkMessageProtocolTests
    {
        private NetworkSerializer _serializer;

        [SetUp]
        public void SetUp()
        {
            _serializer = new NetworkSerializer();
            NetworkMessageFactory.ResetMessageIDCounter();
        }

        #region NetworkMessage Tests

        [Test]
        public void Test_NetworkMessage_Creation()
        {
            var message = new NetworkMessage(NetworkMessageType.Login, new byte[] { 1, 2, 3 }, 1);
            Assert.AreEqual(NetworkMessageType.Login, message.Type);
            Assert.AreEqual(1U, message.MessageID);
            Assert.AreEqual(3, message.PayloadSize);
        }

        [Test]
        public void Test_NetworkMessage_CreateRequest()
        {
            var message = NetworkMessage.CreateRequest(NetworkMessageType.CastAbility, new byte[] { }, 1);
            Assert.AreEqual(1U, message.MessageID);
            Assert.IsTrue(message.RequiresAck);
        }

        [Test]
        public void Test_NetworkMessage_CreateBroadcast()
        {
            var message = NetworkMessage.CreateBroadcast(NetworkMessageType.UpdateUnit, new byte[] { });
            Assert.AreEqual(0U, message.MessageID);
            Assert.IsFalse(message.RequiresAck);
        }

        [Test]
        public void Test_NetworkMessage_SizeCheck()
        {
            var message = new NetworkMessage(NetworkMessageType.Login, new byte[100]);
            Assert.AreEqual(107, message.GetTotalSize()); // 7 header + 100 payload
            Assert.IsFalse(message.ExceedsSizeLimit());

            var largeMessage = new NetworkMessage(NetworkMessageType.Login, new byte[70000]);
            Assert.IsTrue(largeMessage.ExceedsSizeLimit());
        }

        #endregion

        #region NetworkSerializer Tests

        [Test]
        public void Test_Serializer_SerializeDeserialize()
        {
            var original = new NetworkMessage(NetworkMessageType.CastAbility, new byte[] { 1, 2, 3 }, 5);
            original.Sequence = 10;
            original.Timestamp = 1000;

            byte[] serialized = _serializer.Serialize(original);
            NetworkMessage deserialized = _serializer.Deserialize(serialized);

            Assert.AreEqual(original.Type, deserialized.Type);
            Assert.AreEqual(original.MessageID, deserialized.MessageID);
            Assert.AreEqual(original.Sequence, deserialized.Sequence);
            Assert.AreEqual(original.Timestamp, deserialized.Timestamp);
            Assert.AreEqual(original.PayloadSize, deserialized.PayloadSize);
        }

        [Test]
        public void Test_Serializer_EmptyPayload()
        {
            var message = new NetworkMessage(NetworkMessageType.Heartbeat);
            byte[] serialized = _serializer.Serialize(message);
            NetworkMessage deserialized = _serializer.Deserialize(serialized);

            Assert.AreEqual(NetworkMessageType.Heartbeat, deserialized.Type);
            Assert.AreEqual(0, deserialized.PayloadSize);
        }

        [Test]
        public void Test_Serializer_Compression()
        {
            var largeData = new byte[10000];
            for (int i = 0; i < largeData.Length; i++)
            {
                largeData[i] = (byte)(i % 256);
            }

            byte[] compressed = _serializer.Compress(largeData);
            Assert.IsTrue(compressed.Length < largeData.Length);

            byte[] decompressed = _serializer.Decompress(compressed);
            Assert.AreEqual(largeData.Length, decompressed.Length);
            
            for (int i = 0; i < largeData.Length; i++)
            {
                Assert.AreEqual(largeData[i], decompressed[i]);
            }
        }

        [Test]
        public void Test_Serializer_NoCompressionForSmallData()
        {
            var smallData = new byte[1000];
            byte[] compressed = _serializer.Compress(smallData);
            Assert.AreEqual(smallData, compressed);
        }

        [Test]
        public void Test_Serializer_ValidateMessage()
        {
            var validMessage = new NetworkMessage(NetworkMessageType.Login, new byte[100]);
            Assert.IsTrue(_serializer.ValidateMessage(validMessage, out _));

            var largeMessage = new NetworkMessage(NetworkMessageType.Login, new byte[70000]);
            Assert.IsFalse(_serializer.ValidateMessage(largeMessage, out var error));
            Assert.IsNotNull(error);
        }

        #endregion

        #region NetworkMessageFactory Tests

        [Test]
        public void Test_Factory_CreateLogin()
        {
            var message = NetworkMessageFactory.CreateLogin("Player1");
            Assert.AreEqual(NetworkMessageType.Login, message.Type);
            Assert.IsTrue(message.RequiresAck);
            Assert.Greater(message.MessageID, 0U);
        }

        [Test]
        public void Test_Factory_CreateCastAbility()
        {
            var message = NetworkMessageFactory.CreateCastAbility("Fireball", 5);
            Assert.AreEqual(NetworkMessageType.CastAbility, message.Type);
            Assert.IsTrue(message.RequiresAck);
        }

        [Test]
        public void Test_Factory_CreateSpawnUnit()
        {
            var message = NetworkMessageFactory.CreateSpawnUnit("player-001", 10f, 20f);
            Assert.AreEqual(NetworkMessageType.SpawnUnit, message.Type);
            Assert.IsFalse(message.RequiresAck);
        }

        [Test]
        public void Test_Factory_UniqueMessageIDs()
        {
            NetworkMessageFactory.ResetMessageIDCounter();
            
            var msg1 = NetworkMessageFactory.CreateLogin("Player1");
            var msg2 = NetworkMessageFactory.CreateLogin("Player2");

            Assert.AreNotEqual(msg1.MessageID, msg2.MessageID);
            Assert.AreEqual(1U, msg1.MessageID);
            Assert.AreEqual(2U, msg2.MessageID);
        }

        [Test]
        public void Test_Factory_Heartbeat()
        {
            var message = NetworkMessageFactory.CreateHeartbeat();
            Assert.AreEqual(NetworkMessageType.Heartbeat, message.Type);
            Assert.AreEqual(0, message.PayloadSize);
        }

        #endregion

        #region BatchMessage Tests

        [Test]
        public void Test_BatchMessage_AddMessage()
        {
            var batch = new BatchMessage();
            var msg = NetworkMessageFactory.CreateHeartbeat();

            Assert.IsTrue(batch.TryAddMessage(msg));
            Assert.AreEqual(1, batch.Messages.Count);
        }

        [Test]
        public void Test_BatchMessage_IsFull()
        {
            var batch = new BatchMessage();
            for (int i = 0; i < 10; i++)
            {
                var msg = NetworkMessageFactory.CreateHeartbeat();
                batch.TryAddMessage(msg);
            }

            Assert.IsTrue(batch.IsFull);
        }

        [Test]
        public void Test_BatchMessage_IsExpired()
        {
            var batch = new BatchMessage(0f);
            batch.MaxAgeSeconds = 0.1f;

            Assert.IsFalse(batch.IsExpired(0.05f));
            Assert.IsTrue(batch.IsExpired(0.15f));
        }

        [Test]
        public void Test_BatchMessage_ToNetworkMessage()
        {
            var batch = new BatchMessage();
            batch.TryAddMessage(NetworkMessageFactory.CreateHeartbeat());
            batch.TryAddMessage(NetworkMessageFactory.CreateHeartbeat());

            var batchMsg = batch.ToNetworkMessage(_serializer);
            Assert.AreEqual(NetworkMessageType.Batch, batchMsg.Type);
            Assert.Greater(batchMsg.PayloadSize, 0);
        }

        [Test]
        public void Test_BatchMessage_FromNetworkMessage()
        {
            var batch = new BatchMessage();
            batch.TryAddMessage(NetworkMessageFactory.CreateHeartbeat());
            batch.TryAddMessage(NetworkMessageFactory.CreateHeartbeat());

            var batchMsg = batch.ToNetworkMessage(_serializer);
            var deserialized = BatchMessage.FromNetworkMessage(batchMsg);

            Assert.AreEqual(2, deserialized.Count);
        }

        [Test]
        public void Test_BatchMessage_Clear()
        {
            var batch = new BatchMessage();
            batch.TryAddMessage(NetworkMessageFactory.CreateHeartbeat());
            batch.Clear();

            Assert.AreEqual(0, batch.Messages.Count);
        }

        #endregion

        #region NetworkMessageType Tests

        [Test]
        public void Test_NetworkMessageType_HasAllRequired()
        {
            // Verify enum has all critical message types
            Assert.IsTrue(Enum.IsDefined(typeof(NetworkMessageType), NetworkMessageType.Login));
            Assert.IsTrue(Enum.IsDefined(typeof(NetworkMessageType), NetworkMessageType.CastAbility));
            Assert.IsTrue(Enum.IsDefined(typeof(NetworkMessageType), NetworkMessageType.UpdateUnit));
            Assert.IsTrue(Enum.IsDefined(typeof(NetworkMessageType), NetworkMessageType.Heartbeat));
            Assert.IsTrue(Enum.IsDefined(typeof(NetworkMessageType), NetworkMessageType.Error));
            Assert.IsTrue(Enum.IsDefined(typeof(NetworkMessageType), NetworkMessageType.Batch));
        }

        #endregion
    }
}
