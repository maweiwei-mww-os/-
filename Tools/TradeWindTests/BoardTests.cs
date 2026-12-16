using System;
using System.Collections.Generic;
using ShaderLabCourse.Showcase.TradeWind;

// Standalone executable. Compiled with the production TideBoard.cs, without UnityEngine.
internal static class BoardTests
{
    const int Trials = 250;
    static readonly int[] Usable = { 9, 14, 23 };
    static readonly int[] Optimum = { 3, 7, 15 };

    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static int RotateBits(int mask, int turn) => turn == 1
        ? (mask * 2) % 16 + mask / 8 : mask / 2 + (mask % 2) * 8;

    static int CellState(TideBoard b, int i) => b.Mask(i) + 16 * Math.Sign(b.HeightOffset(i));

    static int[] Snapshot(TideBoard b)
    {
        var result = new int[b.Size * b.Size];
        for (int i = 0; i < result.Length; i++) result[i] = CellState(b, i);
        return result;
    }

    static void Unchanged(TideBoard b, int[] before, int moves)
    {
        Require(b.Moves == moves, "Unexpected history length.");
        for (int i = 0; i < before.Length; i++)
            Require(before[i] == CellState(b, i), "Unexpected change in cell " + i);
    }

    // Independent enumeration prunes candidates against both earlier neighbours and the boundary.
    // Displaced bridges can never be wet. Enumerating gear tiles independently is a stricter
    // uniqueness test than respecting gear links. Solve() then proves the solution is reachable.
    static int CountSolutions(TideBoard b, int[] map, int i)
    {
        int n = b.Size;
        if (i == map.Length)
        {
            var seen = new HashSet<int> { 0 };
            var work = new Stack<int>();
            work.Push(0);
            while (work.Count != 0)
            {
                int a = work.Pop();
                int[] adjacent = { a + n, a + 1, a - n, a - 1 };
                for (int d = 0; d < 4; d++)
                {
                    int j = adjacent[d];
                    if ((map[a] & (1 << d)) != 0 && j >= 0 && j < map.Length && seen.Add(j))
                        work.Push(j);
                }
            }
            return seen.Count == b.Total ? 1 : 0;
        }

        int count = 0, m = b.Mask(i);
        do
        {
            bool north = (m & 1) != 0, east = (m & 2) != 0;
            bool south = (m & 4) != 0, west = (m & 8) != 0;
            if (south == (i < n ? i == 0 : (map[i - n] & 1) != 0) &&
                west == (i % n != 0 && (map[i - 1] & 2) != 0) &&
                (i % n != n - 1 || !east) &&
                (i < map.Length - n || north == (i == map.Length - 1)))
            {
                map[i] = m;
                count += CountSolutions(b, map, i + 1);
            }
            m = RotateBits(m, 1);
        } while (!b.Fixed(i) && m != b.Mask(i));
        return count;
    }

    static void Audit(TideBoard b)
    {
        int n = b.Size, count = n * n, wet = 0, leaks = 0;
        for (int i = 0; i < count; i++)
        {
            int holes = 0;
            if (b.Wet(i))
            {
                wet++;
                Require(b.Mask(i) != 0 && b.HeightOffset(i) == 0, "Dry or displaced cell received water.");
                for (int d = 0; d < 4; d++)
                {
                    if ((b.Mask(i) & (1 << d)) == 0 || (d == 0 && i == count - 1) || (d == 2 && i == 0)) continue;
                    int j = i + (d == 0 ? n : d == 1 ? 1 : d == 2 ? -n : -1);
                    if (j < 0 || j >= count || Math.Abs(j % n - i % n) > 1 || b.HeightOffset(j) != 0 ||
                        (b.Mask(j) & (1 << ((d + 2) % 4))) == 0)
                    {
                        holes |= 1 << d;
                        leaks++;
                    }
                    else Require(b.Wet(j), "Water did not reach a connected branch.");
                }
            }
            Require(holes == b.LeakMask(i), "Invalid leak mask on cell " + i);
        }
        Require(wet == b.WetCount && leaks == b.LeakCount, "Flow statistics disagree.");
        Require(b.Solved == (wet == b.Total && leaks == 0 && (b.Mask(count - 1) & 1) != 0), "Invalid gate state.");
        int[] path = b.Route();
        if (!b.Solved) { Require(path.Length == 0, "Premature boat route."); return; }
        Require(path.Length > 1 && path[0] == 0 && path[path.Length - 1] == count - 1, "Route endpoints.");
        var seen = new HashSet<int> { 0 };
        for (int i = 1; i < path.Length; i++)
        {
            int a = path[i - 1], z = path[i], delta = z - a;
            int port = delta == 1 ? 2 : delta == -1 ? 8 : delta == n ? 1 : delta == -n ? 4 : 0;
            Require(seen.Add(z) && Math.Abs(z % n - a % n) <= 1, "Loop or row wrap in route.");
            Require((b.Mask(a) & port) != 0 && (b.Mask(z) & RotateBits(RotateBits(port, 1), 1)) != 0,
                "Boat route crosses a closed bank.");
        }
    }

    static int Solve(TideBoard b)
    {
        int count = 0;
        while (!b.Solved)
        {
            Require(++count <= 2 * b.Total, "Hints failed to converge.");
            int group = b.HintBridge();
            if (group != 0)
            {
                Require(b.ToggleBridge(group) && b.LastBridge == group && b.LastCell == -1 && b.LastTurn == 0,
                    "Invalid bridge hint.");
                Audit(b);
                continue;
            }
            int i = b.Hint(), d = b.HintTurn(i);
            Require(i >= 0 && !b.Fixed(i) && Math.Abs(d) == 1, "Hint unavailable.");
            int old = b.Mask(i);
            Require(b.Rotate(i, d) && b.Mask(i) == RotateBits(old, d), "Bad hint rotation.");
            Require(b.LastTurn == d && b.LastCell == i && b.LastBridge == 0, "Bad turn metadata.");
            Audit(b);
        }
        Require(b.Hint() == -1 && b.HintTurn(-1) == 0, "Hint on completed board.");
        return count;
    }

    static void CheckBranch(TideBoard b, int skip, bool allWet)
    {
        b.Reset();
        if (b.HintBridge() != 0) { b.ToggleBridge(1); b.ToggleBridge(2); }
        for (int i = 0; i < b.Size * b.Size; i++)
        {
            if (i == skip) continue;
            for (int j = 0; j < 2 && b.HintTurn(i) != 0; j++) b.Rotate(i, b.HintTurn(i));
        }
        Audit(b);
        Require(b.Wet(b.Size * b.Size - 1) && b.LeakCount > 0 && !b.Solved, "Open branch unlocked gate.");
        Require((b.WetCount == b.Total) == allWet, "Unexpected branch topology.");
        Require(Solve(b) == 1, "Closing one leak should complete the chapter.");
    }

    static void CheckBridges(TideBoard b)
    {
        b.Reset();
        int[] start = Snapshot(b);
        Require(b.WetCount == 1 && b.LeakMask(0) == 2 && b.HintBridge() == 1, "Entrance not blocked.");
        for (int i = 0; i < 16; i++)
        {
            int group = i == 1 || i == 8 ? 1 : i == 2 || i == 11 ? 2 : 0;
            Require(b.BridgeGroup(i) == group, "Wrong bridge group.");
            if (group != 0)
                Require(b.Fixed(i) && b.HeightOffset(i) == (group == 1 ? -2.25f : 2.25f), "Bad initial deck.");
        }
        foreach (int group in new[] { 1, 2, 1, 2 })
        {
            int[] before = Snapshot(b);
            Require(b.ToggleBridge(group), "Bridge toggle failed.");
            for (int i = 0; i < 16; i++)
                Require((before[i] != CellState(b, i)) == (b.BridgeGroup(i) == group), "Bridge coupling error.");
            Audit(b);
        }
        Unchanged(b, start, 4);
        foreach (int group in new[] { 2, 1, 2, 1 })
            Require(b.Undo() && b.LastBridge == group && b.LastCell == -1 && b.LastTurn == 0, "Bridge undo.");
        Unchanged(b, start, 0);
    }

    static void CheckGears(TideBoard b)
    {
        b.Reset();
        int[] start = Snapshot(b);
        foreach (int i in new[] { 1, 22, 6, 14 })
        {
            int other = b.Partner(i);
            Require(other == (i == 1 ? 22 : i == 22 ? 1 : i == 6 ? 14 : 6), "Wrong partner.");
            foreach (int d in new[] { -1, 1 })
            {
                Require(b.Rotate(i, d), "Gear did not rotate.");
                for (int k = 0; k < start.Length; k++)
                {
                    int expected = k == i ? RotateBits(start[k], d) : k == other ? RotateBits(start[k], -d) : start[k];
                    Require(b.Mask(k) == expected, "Linked tiles must counter-rotate.");
                }
                Require(b.Undo() && b.LastCell == i && b.LastTurn == -d, "Gear undo.");
                Unchanged(b, start, 0);
            }
        }
    }

    static void TestChapter(int chapter)
    {
        var b = new TideBoard(chapter);
        int n = b.Size;
        var start = Snapshot(b);
        Require(n == chapter + 3 && b.Total == Usable[chapter] && !b.Solved && !b.Undo(), "Initial state.");
        Require(!b.Rotate(-1, 1) && !b.Rotate(n * n, -1) && !b.Rotate(0, 1) && !b.Rotate(n * n - 1, 1)
            && !b.Rotate(b.Hint(), 0) && !b.Rotate(b.Hint(), 2), "Invalid turn accepted.");
        Require(!b.ToggleBridge(0) && !b.ToggleBridge(3) && (chapter == 1 || !b.ToggleBridge(1)), "Invalid bridge.");
        Unchanged(b, start, 0);
        Audit(b);
        Require(CountSolutions(b, new int[n * n], 0) == 1, "Board must have a unique solution.");
        int turns = Solve(b);
        Require(turns == Optimum[chapter], "Unexpected hint distance.");
        int length = b.Route().Length;
        while (b.Moves > 0) Require(b.Undo(), "Failed to unwind history.");
        Unchanged(b, start, 0);
        if (chapter == 1) { CheckBridges(b); CheckBranch(b, 12, false); }
        if (chapter == 2) { CheckGears(b); CheckBranch(b, 13, true); }

        var random = new Random(2381 + chapter);
        for (int k = 0; k < Trials; k++)
        {
            b.Reset();
            Unchanged(b, start, 0);
            Require(b.LastCell == -1 && b.LastTurn == 0 && b.LastBridge == 0 && !b.Undo(), "Reset retained history.");
            for (int j = 0; j < 42; j++)
            {
                int i = random.Next(n * n), d = random.Next(2) == 0 ? -1 : 1;
                if (chapter == 1 && j % 5 == 0 && !b.Solved)
                {
                    Require(b.ToggleBridge(d == 1 ? 1 : 2), "Bridge toggle in a mixed sequence.");
                    Audit(b);
                    continue;
                }
                int moves = b.Moves;
                int[] before = j % 4 == 0 ? Snapshot(b) : null;
                bool allowed = !b.Fixed(i) && !b.Solved;
                Require(b.Forecast(i, d, out int projected, out int leaks) == allowed, "Preview policy mismatch.");
                if (before != null) Unchanged(b, before, moves);
                Require(b.Rotate(i, d) == allowed, "Rotation policy mismatch.");
                Require(b.WetCount == projected && b.LeakCount == leaks, "Preview did not match actual flow.");
                Audit(b);
                if (allowed && before != null)
                {
                    Require(b.Undo() && b.LastTurn == -d && b.LastCell == i, "Bad undo metadata.");
                    Unchanged(b, before, moves);
                    Audit(b);
                }
            }
            Solve(b);
        }
        Console.WriteLine("Chapter {0} passed. Tiles {1}, solutions 1, turns {2}, route {3}.", chapter + 1, b.Total, turns, length);
    }

    static int Main()
    {
        try
        {
            Require(TideBoard.ChapterCount == Usable.Length, "Add expectations for the new chapter.");
            foreach (int invalid in new[] { -1, TideBoard.ChapterCount })
            {
                try { new TideBoard(invalid); throw new InvalidOperationException("Invalid chapter accepted."); }
                catch (ArgumentOutOfRangeException) { }
            }
            for (int chapter = 0; chapter < TideBoard.ChapterCount; chapter++) TestChapter(chapter);
            Console.WriteLine("PASS. {0} seeded trials.", Trials * TideBoard.ChapterCount);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}
