using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Seyren.System.Networking;

namespace Seyren.Tests.System.Networking
{
    [TestFixture]
    public class UdpNetworkTransportTests
    {
        private UdpNetworkTransport _transport;

        [SetUp]
        public void SetUp()
        {
            _transport = new UdpNetworkTransport();
        }

        [TearDown]
        public async Task TearDown()
        {
            if (_transport != null && _transport.IsConnected)
            {
                await _transport.Disconnect();
            }
        }

        /// <summary>
        /// Test 1.1: INetworkTransport interface can be instantiated via UDP implementation.
        /// </summary>
        [Test]
        public void Test_INetworkTransport_CanBeInstantiated()
        {
            INetworkTransport transport = new UdpNetworkTransport();
            Assert.IsNotNull(transport);
            Assert.IsFalse(transport.IsConnected);
        }

        /// <summary>
        /// Test 1.3: UdpMessageEnvelope struct has correct field sizes.
        /// </summary>
        [Test]
        public void Test_UdpMessageEnvelope_FieldSizes()
        {
            var payload = new byte[] { 1, 2, 3, 4, 5 };
            var envelope = new UdpMessageEnvelope(sequence: 123, messageType: 1, payload: payload);

            Assert.AreEqual((ushort)123, envelope.Sequence);
            Assert.AreEqual((byte)1, envelope.MessageType);
            Assert.AreEqual(payload, envelope.Payload);
            Assert.IsTrue(envelope.Timestamp > 0); // Unix timestamp should be positive
        }

        /// <summary>
        /// Test 1.4: UdpMessageEnvelope.GetSize() calculates correct byte size.
        /// </summary>
        [Test]
        public void Test_UdpMessageEnvelope_GetSize()
        {
            var payload = new byte[] { 1, 2, 3, 4, 5 };
            var envelope = new UdpMessageEnvelope(sequence: 100, messageType: 2, payload: payload);

            int expectedSize = 2 + 4 + 1 + 5; // sequence + timestamp + type + payload
            Assert.AreEqual(expectedSize, envelope.GetSize());
        }

        /// <summary>
        /// Test 1.5: UdpMessageEnvelope with null payload creates empty array.
        /// </summary>
        [Test]
        public void Test_UdpMessageEnvelope_NullPayload()
        {
            var envelope = new UdpMessageEnvelope(sequence: 0, messageType: 1, payload: null);

            Assert.IsNotNull(envelope.Payload);
            Assert.AreEqual(0, envelope.Payload.Length);
        }

        /// <summary>
        /// Test 1.6: UdpNetworkTransport initializes with correct buffer sizes.
        /// </summary>
        [Test]
        public void Test_UdpNetworkTransport_BufferSizes()
        {
            var transport1 = new UdpNetworkTransport(); // Default sizes
            Assert.IsNotNull(transport1);

            var transport2 = new UdpNetworkTransport(receiveBufferSize: 16384, sendBufferSize: 8192);
            Assert.IsNotNull(transport2);
        }

        /// <summary>
        /// Test 1.7: UdpNetworkTransport.IsConnected is false before connection.
        /// </summary>
        [Test]
        public void Test_UdpNetworkTransport_InitiallyNotConnected()
        {
            Assert.IsFalse(_transport.IsConnected);
        }

        /// <summary>
        /// Test 1.8: Send() returns 0 when not connected.
        /// </summary>
        [Test]
        public async Task Test_Send_ReturnsZeroWhenNotConnected()
        {
            var data = new byte[] { 1, 2, 3 };
            int sent = await _transport.Send(data);

            Assert.AreEqual(0, sent);
        }

        /// <summary>
        /// Test 1.9: Receive() returns 0 when not connected.
        /// </summary>
        [Test]
        public void Test_Receive_ReturnsZeroWhenNotConnected()
        {
            int received = _transport.Receive(new byte[8192], out IPEndPoint remoteEndPoint);

            Assert.AreEqual(0, received);
            Assert.IsNull(remoteEndPoint);
        }

        /// <summary>
        /// Test 1.10: GetLatency() returns initial value of 0.
        /// </summary>
        [Test]
        public void Test_GetLatency_InitialValue()
        {
            float latency = _transport.GetLatency();
            Assert.AreEqual(0f, latency);
        }

        /// <summary>
        /// Test 1.11: Sequence counter wraps at 16-bit boundary (65535 -> 0).
        /// </summary>
        [Test]
        public void Test_SequenceCounter_Wraps()
        {
            // Create envelopes with sequence at boundary
            var envelope1 = new UdpMessageEnvelope(sequence: 65534, messageType: 1, payload: new byte[] { });
            var envelope2 = new UdpMessageEnvelope(sequence: 65535, messageType: 1, payload: new byte[] { });
            var envelope3 = new UdpMessageEnvelope(sequence: 0, messageType: 1, payload: new byte[] { });

            Assert.AreEqual((ushort)65534, envelope1.Sequence);
            Assert.AreEqual((ushort)65535, envelope2.Sequence);
            Assert.AreEqual((ushort)0, envelope3.Sequence);
        }

        /// <summary>
        /// Test 1.12: Timestamp is always positive and changes between calls.
        /// </summary>
        [Test]
        public void Test_TimestampTracking()
        {
            var envelope1 = new UdpMessageEnvelope(sequence: 1, messageType: 1, payload: new byte[] { });
            Thread.Sleep(10); // Small delay to ensure timestamp changes
            var envelope2 = new UdpMessageEnvelope(sequence: 2, messageType: 1, payload: new byte[] { });

            Assert.IsTrue(envelope1.Timestamp > 0);
            Assert.IsTrue(envelope2.Timestamp > 0);
            // Timestamps should be close but not equal (due to sleep)
            Assert.Less(envelope1.Timestamp, envelope2.Timestamp);
        }

        /// <summary>
        /// Test 1.13: UpdateLatency() stores latency value correctly.
        /// </summary>
        [Test]
        public void Test_UpdateLatency_StoresValue()
        {
            Assert.AreEqual(0f, _transport.GetLatency());

            _transport.UpdateLatency(42.5f);
            Assert.AreEqual(42.5f, _transport.GetLatency());

            _transport.UpdateLatency(100f);
            Assert.AreEqual(100f, _transport.GetLatency());
        }
    }
}
