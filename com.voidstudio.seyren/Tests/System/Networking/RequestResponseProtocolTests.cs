using System;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;

namespace Seyren.System.Networking.Tests
{
    public class RequestResponseProtocolTests
    {
        [Test]
        public void Test_ResponseErrorCode_Values()
        {
            Assert.AreEqual(0, (int)ResponseErrorCode.Success);
            Assert.AreEqual(1, (int)ResponseErrorCode.InvalidRequest);
            Assert.AreEqual(2, (int)ResponseErrorCode.Rejected);
            Assert.AreEqual(3, (int)ResponseErrorCode.Timeout);
            Assert.AreEqual(4, (int)ResponseErrorCode.ServerError);
            Assert.AreEqual(5, (int)ResponseErrorCode.NotFound);
            Assert.AreEqual(255, (int)ResponseErrorCode.Unknown);
        }

        [Test]
        public void Test_RequestTracker_RegisterRequest()
        {
            var tracker = new RequestTracker();
            bool callbackFired = false;
            
            uint requestId = tracker.RegisterRequest<CastAbilityResponse.Payload>((response) =>
            {
                callbackFired = true;
            });
            
            Assert.Greater(requestId, 0u);
            Assert.AreEqual(1, tracker.GetPendingRequestCount());
            Assert.IsFalse(callbackFired);
        }

        [Test]
        public void Test_RequestTracker_ReceiveResponse()
        {
            var tracker = new RequestTracker();
            bool callbackFired = false;
            
            uint requestId = tracker.RegisterRequest<CastAbilityResponse.Payload>((response) =>
            {
                callbackFired = true;
            });
            
            var response = new CastAbilityResponse(requestId, accepted: true, damageInstanceId: 42);
            bool handled = tracker.ReceiveResponse(response);
            
            Assert.IsTrue(handled);
            Assert.AreEqual(0, tracker.GetPendingRequestCount());
            Assert.IsTrue(callbackFired);
        }

        [Test]
        public void Test_RequestTracker_ReceiveResponse_UnknownRequest()
        {
            var tracker = new RequestTracker();
            var response = new CastAbilityResponse(requestId: 999, accepted: true);
            
            bool handled = tracker.ReceiveResponse(response);
            
            Assert.IsFalse(handled);
        }

        [Test]
        public void Test_RequestTracker_RequestTimeout()
        {
            var tracker = new RequestTracker();
            tracker.TimeoutMs = 100f;
            bool callbackFired = false;
            ResponseErrorCode receivedError = ResponseErrorCode.Unknown;
            
            uint requestId = tracker.RegisterRequest<CastAbilityResponse.Payload>((response) =>
            {
                callbackFired = true;
                receivedError = response.ErrorCode;
            });
            
            Thread.Sleep(150);
            tracker.Update();
            
            Assert.AreEqual(0, tracker.GetPendingRequestCount());
            Assert.IsTrue(callbackFired);
            Assert.AreEqual(ResponseErrorCode.Timeout, receivedError);
        }

        [Test]
        public void Test_RequestTracker_MultipleRequests()
        {
            var tracker = new RequestTracker();
            var responses = new Dictionary<uint, int>();
            
            uint req1 = tracker.RegisterRequest<CastAbilityResponse.Payload>((response) =>
            {
                responses[response.RequestId] = 1;
            });
            
            uint req2 = tracker.RegisterRequest<CastAbilityResponse.Payload>((response) =>
            {
                responses[response.RequestId] = 2;
            });
            
            uint req3 = tracker.RegisterRequest<CastAbilityResponse.Payload>((response) =>
            {
                responses[response.RequestId] = 3;
            });
            
            tracker.ReceiveResponse(new CastAbilityResponse(req2, accepted: true));
            tracker.ReceiveResponse(new CastAbilityResponse(req1, accepted: false));
            tracker.ReceiveResponse(new CastAbilityResponse(req3, accepted: true));
            
            Assert.AreEqual(0, tracker.GetPendingRequestCount());
            Assert.AreEqual(3, responses.Count);
            Assert.AreEqual(1, responses[req1]);
            Assert.AreEqual(2, responses[req2]);
            Assert.AreEqual(3, responses[req3]);
        }

        [Test]
        public void Test_RequestTracker_CancelRequest()
        {
            var tracker = new RequestTracker();
            bool callbackFired = false;
            ResponseErrorCode receivedError = ResponseErrorCode.Unknown;
            
            uint requestId = tracker.RegisterRequest<CastAbilityResponse.Payload>((response) =>
            {
                callbackFired = true;
                receivedError = response.ErrorCode;
            });
            
            bool cancelled = tracker.CancelRequest(requestId, "User cancelled");
            
            Assert.IsTrue(cancelled);
            Assert.AreEqual(0, tracker.GetPendingRequestCount());
            Assert.IsTrue(callbackFired);
            Assert.AreEqual(ResponseErrorCode.Rejected, receivedError);
        }

        [Test]
        public void Test_RequestTracker_AutoIncrementRequestIds()
        {
            var tracker = new RequestTracker();
            
            uint id1 = tracker.RegisterRequest<CastAbilityResponse.Payload>((r) => { });
            uint id2 = tracker.RegisterRequest<CastAbilityResponse.Payload>((r) => { });
            uint id3 = tracker.RegisterRequest<CastAbilityResponse.Payload>((r) => { });
            
            Assert.AreEqual(1u, id1);
            Assert.AreEqual(2u, id2);
            Assert.AreEqual(3u, id3);
            Assert.Greater(id3, id2);
            Assert.Greater(id2, id1);
        }

        [Test]
        public void Test_RequestTracker_Clear()
        {
            var tracker = new RequestTracker();
            tracker.RegisterRequest<CastAbilityResponse.Payload>((r) => { });
            tracker.RegisterRequest<CastAbilityResponse.Payload>((r) => { });
            Assert.AreEqual(2, tracker.GetPendingRequestCount());
            
            tracker.Clear();
            
            Assert.AreEqual(0, tracker.GetPendingRequestCount());
        }
    }
}
