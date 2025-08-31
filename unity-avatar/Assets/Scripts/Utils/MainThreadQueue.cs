using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace UnityAvatar.Utils {
    public class MainThreadQueue : MonoBehaviour {
        private static readonly ConcurrentQueue<Action> queue = new();

        public static void Enqueue(Action action) => queue.Enqueue(action);

        void Update() {
            while (queue.TryDequeue(out var action)) action();
        }
    }
}
