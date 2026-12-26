// Starts the small models that find faces and hands. Left to itself Windows gives each one a thread per processor core, and those keep spinning between pictures.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Windows.AI.MachineLearning;

namespace Deskside
{
    static class Models
    {
        [ComImport, Guid("c71e953f-37b4-4564-8658-d8396866db0d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IThreadCount { void SetIntraOpNumThreadsOverride(uint count); }
        [ComImport, Guid("5da37a26-0526-414b-91e4-2a0fa3ddba40"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IThreadSpin { void SetIntraOpThreadSpinning(byte allow); }

        public static LearningModelSession Start(LearningModel model, int threads)
        {
            var device = new LearningModelDevice(LearningModelDeviceKind.Cpu);
            // Windows versions without these settings still work, only less thriftily.
            try { return Thrifty(model, device, threads); } catch (Exception) { return new LearningModelSession(model, device); }
        }

        // A closed model keeps its memory, much of it on the graphics card, until .NET next cleans up. That can take hours here, as so little else is thrown away. So it's asked to, on the side.
        static int tidying;
        public static void Tidy()
        {
            if (System.Threading.Interlocked.Exchange(ref tidying, 1) != 0) return;
            System.Threading.Tasks.Task.Delay(700).ContinueWith(delegate
            {
                tidying = 0; GC.Collect(); GC.WaitForPendingFinalizers(); System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect();
            });
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static LearningModelSession Thrifty(LearningModel model, LearningModelDevice device, int threads)
        {
            object options = new LearningModelSessionOptions(); var spin = options as IThreadSpin;
            // Where spinning can't be turned off, one thread is the only way not to have it.
            if (spin != null) spin.SetIntraOpThreadSpinning(0); else threads = 1;
            ((IThreadCount)options).SetIntraOpNumThreadsOverride((uint)Math.Max(1, Math.Min(threads, Environment.ProcessorCount)));
            return new LearningModelSession(model, device, (LearningModelSessionOptions)options);
        }
    }
}
