using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace SeungeeKkaebi.Network.Tests
{
    public class NetworkTests
    {
        private const int TestDiscoveryPort = 47877;
        private readonly List<IDisposable> open = new List<IDisposable>();
        private readonly List<NetworkSession> sessions = new List<NetworkSession>();

        [TearDown]
        public void CloseAll()
        {
            foreach (IDisposable item in open)
                item.Dispose();
            open.Clear();
            sessions.Clear();
        }

        private NetworkSession Host(string code = "1234", RoomSettings settings = null) =>
            Track(NetworkSession.Host(code, PlayerRole.VR, settings ?? new RoomSettings(), 0));

        private NetworkSession Join(NetworkSession host, string code = "1234") =>
            Track(NetworkSession.Join(new IPEndPoint(IPAddress.Loopback, host.Port), code, PlayerRole.Mobile));

        private NetworkSession Track(NetworkSession session)
        {
            open.Add(session);
            sessions.Add(session);
            return session;
        }

        private void PumpUntil(Func<bool> done, string what, double seconds = 5)
        {
            var clock = Stopwatch.StartNew();
            while (!done())
            {
                if (clock.Elapsed.TotalSeconds > seconds)
                    Assert.Fail("Timed out waiting for: " + what);
                foreach (NetworkSession session in sessions)
                    session.Update();
                Thread.Sleep(1);
            }
        }

        [Test]
        public void MobileJoinsVrRoom()
        {
            NetworkSession host = Host();
            PlayerInfo joined = default;
            host.PlayerJoined += p => joined = p;
            NetworkSession client = Join(host);

            PumpUntil(() => client.State == SessionState.Connected && host.Players.Count == 2, "join");

            Assert.AreEqual(PlayerRole.Mobile, joined.Role);
            Assert.AreEqual(joined.Id, client.LocalPlayer.Id);
            Assert.AreEqual(2, client.Players.Count);
        }

        [Test]
        public void WrongCodeIsRejected()
        {
            NetworkSession client = Join(Host(), "9999");
            PumpUntil(() => client.State == SessionState.Closed, "rejection");
            Assert.IsTrue(client.WasRejected);
            StringAssert.Contains("code", client.CloseReason);
        }

        [Test]
        public void SecondMobileIsRejectedInOneOnOneRoom()
        {
            NetworkSession host = Host();
            NetworkSession first = Join(host);
            PumpUntil(() => first.State == SessionState.Connected, "first join");
            NetworkSession second = Join(host);
            PumpUntil(() => second.State == SessionState.Closed, "rejection");
            StringAssert.Contains("full", second.CloseReason);
            Assert.AreEqual(SessionState.Connected, first.State);
        }

        [Test]
        public void SlotIsFreedAfterLeaving()
        {
            NetworkSession host = Host();
            NetworkSession first = Join(host);
            PumpUntil(() => host.Players.Count == 2, "first join");
            sessions.Remove(first);
            first.Dispose();
            PumpUntil(() => host.Players.Count == 1, "leave");
            NetworkSession second = Join(host);
            PumpUntil(() => second.State == SessionState.Connected, "rejoin");
        }

        [Test]
        public void ClientNoticesHostLeaving()
        {
            NetworkSession host = Host();
            NetworkSession client = Join(host);
            PumpUntil(() => client.State == SessionState.Connected, "join");
            sessions.Remove(host);
            host.Dispose();
            PumpUntil(() => client.State == SessionState.Closed, "close");
            Assert.IsFalse(client.WasRejected);
        }

        [Test]
        public void ReliableMessagesArriveCompleteAndInOrderBothWays()
        {
            NetworkSession host = Host();
            NetworkSession client = Join(host);
            PumpUntil(() => client.State == SessionState.Connected && host.Players.Count == 2, "join");

            var atHost = new List<int>();
            var atClient = new List<int>();
            host.DataReceived += (sender, message, payload) => atHost.Add(payload.Int());
            client.DataReceived += (sender, message, payload) => atClient.Add(payload.Int());

            const int count = 500; // Far more than the 32-packet reliable window.
            var writer = new PacketWriter();
            for (int i = 0; i < count; i++)
            {
                writer.Reset().Int(i);
                host.Send(1, writer, true);
                client.Send(1, writer, true);
            }
            PumpUntil(() => atHost.Count >= count && atClient.Count >= count, "all messages", 15);

            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(i, atHost[i]);
                Assert.AreEqual(i, atClient[i]);
            }
        }

        [Test]
        public void HostRelaysBetweenManyPlayers()
        {
            NetworkSession host = Host("1234", new RoomSettings { MaxMobilePlayers = 3 });
            var clients = new[] { Join(host), Join(host), Join(host) };
            PumpUntil(() => Array.TrueForAll(clients, c => c.Players.Count == 4), "everyone knows everyone");

            var received = new Dictionary<NetworkSession, byte>();
            foreach (NetworkSession session in sessions)
            {
                NetworkSession target = session;
                target.DataReceived += (sender, message, payload) => received[target] = sender.Id;
            }
            clients[0].Send(7, new PacketWriter(), true);
            PumpUntil(() => received.Count == 3, "relay");

            Assert.IsFalse(received.ContainsKey(clients[0]), "The sender must not get its own message.");
            foreach (byte sender in received.Values)
                Assert.AreEqual(clients[0].LocalPlayer.Id, sender);
        }

        [Test]
        public void GameMessagesSurviveTheWire()
        {
            NetworkSession host = Host();
            NetworkSession client = Join(host);
            PumpUntil(() => client.State == SessionState.Connected && host.Players.Count == 2, "join");

            var sentState = new MobileState { PlayerMaterial = 1, Prop = 7, Life = 2, DustStorm = 1, NpcMove = -1, Curse = "0100", NpcMaterial = "01200" };
            var sentPose = new VrPose
            {
                LeftHandPosition = new Vector3(1, 2, 3), RightHandPosition = new Vector3(-4, 5.5f, 6),
                RightHandRotation = Quaternion.Euler(10, 200, 30), BatPosition = Vector3.one,
                BatRotation = Quaternion.Euler(0, 90, 0), Time = 12.5f,
            };
            MobileState? gotState = null;
            VrPose? gotPose = null;
            host.DataReceived += (sender, message, payload) => gotState = MobileState.Read(ref payload);
            client.DataReceived += (sender, message, payload) => gotPose = VrPose.Read(ref payload);

            var writer = new PacketWriter();
            sentState.Write(writer);
            client.Send((byte)GameMessage.MobileState, writer, true);
            sentPose.Write(writer.Reset());
            host.Send((byte)GameMessage.VrPose, writer, false);
            PumpUntil(() => gotState.HasValue && gotPose.HasValue, "both messages");

            Assert.AreEqual(sentState, gotState.Value);
            Assert.AreEqual(sentPose.RightHandPosition, gotPose.Value.RightHandPosition);
            Assert.Less(Quaternion.Angle(sentPose.RightHandRotation, gotPose.Value.RightHandRotation), 0.1f);
        }

        [Test]
        public void TruncatedPacketThrowsInsteadOfReadingGarbage()
        {
            var writer = new PacketWriter();
            new VrState { Flare = 2 }.Write(writer);
            Assert.Throws<System.IO.InvalidDataException>(() =>
            {
                var reader = new PacketReader(writer.Buffer, 0, writer.Length - 1);
                VrState.Read(ref reader);
            });
        }

        [Test]
        public void PulseReceivedInOneFrameIsNotLost()
        {
            var sync = new StateSync<VrState>();
            sync.Receive(new VrState { Flare = 1 });
            sync.Receive(new VrState { Flare = 1 });
            sync.Receive(new VrState { Flare = 0 });
            Assert.IsTrue(sync.TryTakeNext(out VrState first));
            Assert.AreEqual(1, first.Flare);
            Assert.IsTrue(sync.TryTakeNext(out VrState second));
            Assert.AreEqual(0, second.Flare);
            Assert.IsFalse(sync.TryTakeNext(out _));
        }

        [Test]
        public void StateIsSentOnChangeAndRefreshed()
        {
            var sync = new StateSync<VrState>();
            Assert.IsTrue(sync.ShouldSend(default, 0f));
            Assert.IsFalse(sync.ShouldSend(default, 0.1f));
            Assert.IsTrue(sync.ShouldSend(new VrState { Flare = 1 }, 0.2f));
            Assert.IsTrue(sync.ShouldSend(new VrState { Flare = 1 }, 1.3f));
        }

        [Test]
        public void RoomIsFoundByCode()
        {
            var advertiser = new RoomAdvertiser("0042", 5555, TestDiscoveryPort);
            var finder = new RoomFinder("0042", 5, TestDiscoveryPort);
            open.Add(advertiser);
            open.Add(finder);
            var clock = Stopwatch.StartNew();
            while (finder.Result == null && !finder.TimedOut)
            {
                finder.Update();
                advertiser.Update();
                Thread.Sleep(1);
            }
            Assert.IsNotNull(finder.Result, "Not found after " + clock.Elapsed);
            Assert.AreEqual(5555, finder.Result.Port);
        }

        [Test]
        public void OtherCodeIsNotFound()
        {
            var advertiser = new RoomAdvertiser("0042", 5555, TestDiscoveryPort);
            var finder = new RoomFinder("0043", 2, TestDiscoveryPort);
            open.Add(advertiser);
            open.Add(finder);
            while (finder.Result == null && !finder.TimedOut)
            {
                finder.Update();
                advertiser.Update();
                Thread.Sleep(1);
            }
            Assert.IsNull(finder.Result);
        }

        [Test]
        public void AdvertiserIgnoresGarbage()
        {
            var advertiser = new RoomAdvertiser("0042", 5555, TestDiscoveryPort);
            open.Add(advertiser);
            using (var udp = new UdpClient())
            {
                udp.Send(new byte[] { 1, 2 }, 2, new IPEndPoint(IPAddress.Loopback, TestDiscoveryPort));
                Thread.Sleep(50);
                Assert.DoesNotThrow(advertiser.Update);
            }
        }

        [TestCase(" 12 34 ", "1234", true)]
        [TestCase("12a4", "124", false)]
        [TestCase(null, "", false)]
        public void CodesAreNormalized(string input, string expected, bool valid)
        {
            string code = RoomCode.Normalize(input);
            Assert.AreEqual(expected, code);
            Assert.AreEqual(valid, RoomCode.IsValid(code));
        }
    }
}