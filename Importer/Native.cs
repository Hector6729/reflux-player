// The importer as a library for Reflux Player on Android (a NativeAOT shared library, libRefluxImporter.so).
//   reflux_set_video(begin, push, end, shrink): the app's video functions (Android's codecs), see Video.cs
//   reflux_import(paks, exe, outDir, parts, log): makes the phone pack in outDir (UTF-8 paths; parts "" for all, or e.g.
//       "tex,snd" for testing); log gets each line. Returns 0 when the pack is done, else the number of failed parts (or -1).
using System.Runtime.InteropServices;
using System.Text;
namespace Reflux;
static unsafe class Native
{
    [UnmanagedCallersOnly(EntryPoint = "reflux_set_video")]
    static void SetVideo(delegate* unmanaged<byte*, int, int, double, nint> begin, delegate* unmanaged<nint, byte*, int, int, int> push,
                         delegate* unmanaged<nint, int> end, delegate* unmanaged<byte*, byte*, int, int> shrink)
    { Video.HostBegin = begin; Video.HostPush = push; Video.HostEnd = end; Video.HostShrink = shrink; }

    [UnmanagedCallersOnly(EntryPoint = "reflux_import")]
    static int Run(byte* paks, byte* exe, byte* outDir, byte* parts, delegate* unmanaged<byte*, void> log)
    {
        void Log(string s) { if (log == null) return; fixed (byte* p = Encoding.UTF8.GetBytes(s + "\0")) log(p); }
        try
        {
            MeshLods.Register();
#if AOT_ROOTS
            AotRoots.Keep(log == (delegate* unmanaged<byte*, void>)1);
#endif
            var only = (Marshal.PtrToStringUTF8((nint)parts) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
            return Import.MakePack(Marshal.PtrToStringUTF8((nint)paks)!, Marshal.PtrToStringUTF8((nint)exe)!, Marshal.PtrToStringUTF8((nint)outDir)!, Target.Phone, Log, only);
        }
        catch (Exception e) { Log($"FAILED: {e.GetType().Name}: {e.Message}"); return -1; }
    }
}
