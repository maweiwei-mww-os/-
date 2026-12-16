using System;
using System.Collections.Generic;

namespace ShaderLabCourse.Showcase.TradeWind
{
    /// <summary>Pure puzzle state. Cells are numbered west to east, starting at the south edge.</summary>
    internal sealed class TideBoard
    {
        // Author a solved network as walks between adjacent cells. Walks may join or form loops.
        // Below each diagram, the first walk runs from inlet to outlet. The rest are tributaries.
        // The diagram specifies initial clockwise quarter turns, X for a locked tile or a hole.
        const int X = 9;
        sealed class Chapter
        {
            public readonly int Size;
            public readonly int[] Turns;
            public readonly int[][] Walks;
            public int[] LowBridges = Array.Empty<int>();
            public int[] HighBridges = Array.Empty<int>();
            public int[] GearPairs = Array.Empty<int>();

            public Chapter(int size, int[] turns, params int[][] walks)
            {
                Size = size;
                Turns = turns;
                Walks = walks;
            }
        }

        static readonly Chapter[] Chapters =
        {
            // A single meandering stream. Each turn exposes the next dry reach.
            new Chapter(3, new[] {
                 X, X,-1,
                 X,-1, X,
                -1, X, X
            }, new[] { 0,3,6,7,4,1,2,5,8 }),

            // Two counterweighted bridge groups serve both the main channel and the cisterns.
            new Chapter(4, new[] {
                 X, X, X, X,
                -1, 1, 1, X,
                 X, X, 1, X,
                -1, X, X, X
            }, new[] { 0,1,5,6,10,11,15 }, new[] { 5,4,8,12,13 },
               new[] { 6,2,3 }, new[] { 10,14 })
            {
                LowBridges = new[] { 1,8 },
                HighBridges = new[] { 2,11 }
            },

            // Twin return loops. Reaching the gate alone does not seal every channel.
            new Chapter(5, new[] {
                 X,-1, X, 1, X,
                 0, 2, X, X, X,
                 1, 0, 2, 1, 2,
                 X, 1, 1, X,-1,
                 2,-1, 1, 1, X
            }, new[] { 0,5,6,11,10,15,20,21,16,17,12,13,18,19,24 },
               new[] { 6,1,2,3,8 }, new[] { 17,22,23,18 }, new[] { 13,14,19 }, new[] { 14,9 })
            {
                GearPairs = new[] { 1,22, 6,14 }
            }
        };

        public static int ChapterCount => Chapters.Length;
        public int Size { get; }
        public int Total { get; }
        public int WetCount { get; private set; }
        public int LeakCount { get; private set; }
        public bool Solved => WetCount == Total && LeakCount == 0 && (ports[exit] & 1) != 0;
        public int Moves => history.Count;
        public int LastCell { get; private set; }
        public int LastTurn { get; private set; }
        public int LastBridge { get; private set; }

        readonly Chapter plan;
        readonly int exit;
        readonly int[] ports, solution, order, parent, queue, leaks, bridges, partners;
        readonly Stack<(int cell, int turn, int bridge)> history = new Stack<(int, int, int)>();
        readonly int chapterId;
        TideBoard forecast;
        // Bits 1 and 2 correspond to the low and high groups. Set bits interrupt flow.
        int displaced;

        public TideBoard(int chapter)
        {
            if ((uint)chapter >= Chapters.Length) throw new ArgumentOutOfRangeException(nameof(chapter));
            chapterId = chapter;
            plan = Chapters[chapter];
            Size = plan.Size;
            int count = Size * Size;
            exit = count - 1;
            if (plan.Turns.Length != count) throw new InvalidOperationException("Incomplete tide diagram.");
            ports = new int[count];
            parent = new int[count];
            queue = new int[count];
            leaks = new int[count];
            bridges = new int[count];
            partners = new int[count];
            ports[0] = 4;
            ports[exit] = 1;
            foreach (int[] walk in plan.Walks)
            for (int i = 1; i < walk.Length; i++)
            {
                int a = walk[i - 1], b = walk[i];
                int d = 0;
                while (d < 4 && Neighbour(a, d) != b) d++;
                if (d == 4 || b < 0) throw new InvalidOperationException("Non-adjacent tide cells.");
                ports[a] |= 1 << d;
                ports[b] |= 1 << (d ^ 2);
            }
            foreach (int mask in ports) if (mask != 0) Total++;
            for (int i = 0; i < count; i++) partners[i] = -1;
            foreach (int i in plan.LowBridges) bridges[i] = 1;
            foreach (int i in plan.HighBridges) bridges[i] = 2;
            for (int i = 0; i < plan.GearPairs.Length; i += 2)
            {
                int a = plan.GearPairs[i], b = plan.GearPairs[i + 1];
                if (a == b || partners[a] >= 0 || partners[b] >= 0 || Fixed(a) || Fixed(b) ||
                    ((plan.Turns[a] + plan.Turns[b]) & 3) != 0)
                    throw new InvalidOperationException("Gear pairs require two free tiles with opposite turns.");
                partners[a] = b;
                partners[b] = a;
            }
            Flood();
            if (!Solved) throw new InvalidOperationException("Disconnected tide network.");
            solution = (int[])ports.Clone();
            order = new int[Total];
            Array.Copy(queue, order, Total);
            Reset();
        }

        public int Mask(int index) => ports[index];
        public bool Fixed(int index) => plan.Turns[index] == X || ports[index] == 0 || ports[index] == 15;
        public bool Wet(int index) => parent[index] >= 0;
        public int LeakMask(int index) => leaks[index];
        public int Partner(int index) => (uint)index < partners.Length ? partners[index] : -1;
        public int BridgeGroup(int index) => (uint)index < bridges.Length ? bridges[index] : 0;
        public bool BridgeRaised(int group) => group == 1 ? (displaced & 1) == 0 : (displaced & 2) != 0;
        public float HeightOffset(int index)
        {
            int group = BridgeGroup(index);
            return (displaced & group) == 0 ? 0f : group == 1 ? -2.25f : 2.25f;
        }

        // N, E, S, W are bits 0..3. Rotating clockwise moves the N bit to E.
        static int Spin(int mask, int turns)
        {
            int n = turns & 3;
            return ((mask << n) | (mask >> (4 - n))) & 15;
        }

        public void Reset()
        {
            history.Clear();
            LastCell = -1;
            LastTurn = LastBridge = 0;
            displaced = (plan.LowBridges.Length == 0 ? 0 : 1) | (plan.HighBridges.Length == 0 ? 0 : 2);
            for (int i = 0; i <= exit; i++)
                ports[i] = plan.Turns[i] == X ? solution[i] : Spin(solution[i], plan.Turns[i]);
            Flood();
        }

        public bool Rotate(int index, int direction)
        {
            if ((uint)index >= ports.Length || Fixed(index) || Solved) return false;
            if (direction != 1 && direction != -1) return false;
            history.Push((index, direction, 0));
            Apply(index, direction, 0);
            return true;
        }

        // A separate simulation reuses the real valve and flood rules without touching history or current flow.
        public bool Forecast(int index, int direction, out int wet, out int leaks)
        {
            wet = WetCount;
            leaks = LeakCount;
            if ((uint)index >= ports.Length || Fixed(index) || Solved || (direction != 1 && direction != -1)) return false;
            if (forecast == null) forecast = new TideBoard(chapterId);
            Array.Copy(ports, forecast.ports, ports.Length);
            forecast.displaced = displaced;
            forecast.Apply(index, direction, 0);
            wet = forecast.WetCount;
            leaks = forecast.LeakCount;
            return true;
        }

        public bool ToggleBridge(int group)
        {
            if (Solved || (group != 1 && group != 2)) return false;
            if ((group == 1 ? plan.LowBridges : plan.HighBridges).Length == 0) return false;
            history.Push((-1, 0, group));
            Apply(-1, 0, group);
            return true;
        }

        public bool Undo()
        {
            if (history.Count == 0) return false;
            var move = history.Pop();
            Apply(move.cell, -move.turn, move.bridge);
            return true;
        }

        void Apply(int index, int turn, int bridge)
        {
            LastCell = index;
            LastTurn = turn;
            LastBridge = bridge;
            if (bridge != 0) displaced ^= bridge;
            else
            {
                ports[index] = Spin(ports[index], turn);
                int other = partners[index];
                if (other >= 0) ports[other] = Spin(ports[other], -turn);
            }
            Flood();
        }

        public int HintBridge() => (displaced & 1) != 0 ? 1 : displaced & 2;

        // Repair the nearest misaligned reach in the validated solution's inlet-first order.
        // This still converges after arbitrary player turns, including rotations of a dry branch.
        public int Hint()
        {
            if (!Solved)
                foreach (int index in order)
                    if (ports[index] != solution[index]) return index;
            return -1;
        }

        public int HintTurn(int index)
        {
            if ((uint)index >= ports.Length || ports[index] == solution[index]) return 0;
            return Spin(ports[index], 1) == solution[index] || Spin(ports[index], 2) == solution[index] ? 1 : -1;
        }

        int Neighbour(int i, int d)
        {
            switch (d)
            {
                case 0: return i + Size <= exit ? i + Size : -1;
                case 1: return i % Size < Size - 1 ? i + 1 : -1;
                case 2: return i >= Size ? i - Size : -1;
                default: return i % Size != 0 ? i - 1 : -1;
            }
        }

        // Flood only through reciprocal ports. The predecessor array doubles as the visited set
        // and provides a shortest path for the boat even if several passages form a cycle.
        void Flood()
        {
            WetCount = LeakCount = 0;
            for (int i = 0; i <= exit; i++) { parent[i] = -1; leaks[i] = 0; }
            if ((ports[0] & 4) == 0) return;
            parent[0] = 0;
            queue[WetCount++] = 0;
            for (int head = 0; head < WetCount; head++)
            {
                int i = queue[head];
                for (int d = 0; d < 4; d++)
                {
                    if ((ports[i] & (1 << d)) == 0) continue;
                    if ((i == 0 && d == 2) || (i == exit && d == 0)) continue;
                    int next = Neighbour(i, d);
                    if (next < 0 || (bridges[next] & displaced) != 0 || (ports[next] & (1 << (d ^ 2))) == 0)
                    {
                        leaks[i] |= 1 << d;
                        LeakCount++;
                    }
                    else if (!Wet(next))
                    {
                        parent[next] = i;
                        queue[WetCount++] = next;
                    }
                }
            }
        }

        public int[] Route()
        {
            if (!Solved) return Array.Empty<int>();
            int length = 1;
            for (int i = exit; i != 0; i = parent[i]) length++;
            var route = new int[length];
            for (int i = exit; length > 0; i = parent[i]) route[--length] = i;
            return route;
        }
    }
}
