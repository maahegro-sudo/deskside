// Shares the rows of a picture between a few threads. Waking one for every processor core costs more than a small picture takes to work out.
using System;
using System.Threading.Tasks;

namespace Deskside
{
    static class Rows
    {
        const int Large = 1000;   // rows; from here on more threads are worth waking
        static readonly ParallelOptions two = Up(2), few = Up(4), more = Up(8);
        static ParallelOptions Up(int threads) { return new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Math.Min(threads, Environment.ProcessorCount)) }; }

        public static void For(int from, int to, Action<int> row)
        {
            Blocks(from, to, delegate(int a, int b) { for (int y = a; y < b; y++) row(y); });
        }

        // For work that's done ahead of time, where taking a little longer costs less than waking everyone.
        public static void Calmly(int count, Action<int> row)
        {
            int parts = Math.Min(count, two.MaxDegreeOfParallelism * 4); Parallel.For(0, parts, two, delegate(int part) { for (int y = (int)((long)count * part / parts), end = (int)((long)count * (part + 1) / parts); y < end; y++) row(y); });
        }

        // Like For, a run of rows at a time: from the first up to but not including the second.
        public static void Blocks(int from, int to, Action<int, int> rows)
        {
            int count = to - from; if (count <= 0) return; var with = count >= Large ? more : few; int parts = Math.Min(count, with.MaxDegreeOfParallelism * 3);
            if (parts == 1 || with.MaxDegreeOfParallelism == 1) { rows(from, to); return; }
            Parallel.For(0, parts, with, part => rows(from + (int)((long)count * part / parts), from + (int)((long)count * (part + 1) / parts)));
        }
    }
}
