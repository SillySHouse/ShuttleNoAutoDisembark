using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

// 用法: joiner <游戏目录> <输入根目录> <输出根目录>
// 调用游戏自己的 Waylith.Graphics.Textures.DdsFile.TryJoin，把 .dds.split 还原成标准 DDS。
delegate bool TryJoinFn(ReadOnlySpan<byte> split, out byte[] dds, out int length);

static class Program
{
    static int Main(string[] args)
    {
        var game = args[0];
        AssemblyLoadContext.Default.Resolving += (ctx, name) =>
        {
            if (name.Name.StartsWith("System.") || name.Name.StartsWith("Microsoft.")) return null;
            var p = Path.Combine(game, name.Name + ".dll");
            return File.Exists(p) ? ctx.LoadFromAssemblyPath(p) : null;
        };
        var asm = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(game, "Waylith.dll"));
        var t = asm.GetType("Waylith.Graphics.Textures.DdsFile", true);
        var m = t.GetMethod("TryJoin", BindingFlags.Public | BindingFlags.Static);
        var fn = (TryJoinFn)Delegate.CreateDelegate(typeof(TryJoinFn), m);

        int ok = 0, fail = 0;
        foreach (var f in Directory.EnumerateFiles(args[1], "*.dds.split", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(args[1], f);
            var outPath = Path.Combine(args[2], rel.Substring(0, rel.Length - ".split".Length));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            try
            {
                if (fn(File.ReadAllBytes(f), out var dds, out var len))
                {
                    using var fs = File.Create(outPath);
                    fs.Write(dds, 0, len);
                    ok++;
                }
                else { Console.WriteLine("FAIL " + rel); fail++; }
            }
            catch (Exception e) { Console.WriteLine("ERR " + rel + " " + e.GetBaseException().Message); fail++; }
        }
        Console.WriteLine($"ok={ok} fail={fail}");
        return fail == 0 ? 0 : 1;
    }
}
