using System;
using System.Collections.Generic;

namespace SeungeeKkaebi.Network
{
    /// <summary>
    /// Decides when a state must be sent, and hands received states out one per frame. The game signals events
    /// as short pulses (0, 1, 0), so skipping a state that arrived in the same frame would lose the event.
    /// </summary>
    public sealed class StateSync<T> where T : struct, IEquatable<T>
    {
        /// <summary>Repeats let a player who loaded the scene later catch up.</summary>
        private const float RefreshInterval = 1f;

        private readonly Queue<T> received = new Queue<T>();
        private T lastSent;
        private T lastReceived;
        private bool hasSent;
        private bool hasReceived;
        private float nextRefresh;

        public bool ShouldSend(T current, float now)
        {
            if (hasSent && now < nextRefresh && current.Equals(lastSent))
                return false;
            hasSent = true;
            lastSent = current;
            nextRefresh = now + RefreshInterval;
            return true;
        }

        public void Receive(T state)
        {
            if (hasReceived && state.Equals(lastReceived))
                return;
            hasReceived = true;
            lastReceived = state;
            received.Enqueue(state);
        }

        public bool TryTakeNext(out T state)
        {
            if (received.Count == 0)
            {
                state = default;
                return false;
            }
            state = received.Dequeue();
            return true;
        }

        public void Reset()
        {
            received.Clear();
            hasSent = false;
            hasReceived = false;
        }
    }
}