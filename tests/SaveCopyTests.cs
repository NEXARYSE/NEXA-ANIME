using System;
using System.IO;
using System.Reflection;

internal static class SaveCopyTests
{
    static void Main(string[] args)
    {
        var asm = Assembly.LoadFrom(args[0]);
        var method = asm.GetType("NexaAnime").GetMethod("PrepareSave", BindingFlags.Static | BindingFlags.NonPublic);
        var root = Path.Combine(Path.GetTempPath(), "nexa-anime-test-" + Guid.NewGuid().ToString("N"));
        try {
            var source = Path.Combine(root, "source"); var data = Path.Combine(root, "test-data"); var marker = Path.Combine(root, "ready.txt");
            var saves = Path.Combine(source, "7952987A", "saves", "profile"); Directory.CreateDirectory(saves);
            File.WriteAllText(Path.Combine(saves, "slot"), "original"); File.WriteAllText(Path.Combine(source, "7952987A", "settings.ini"), "graphics");
            method.Invoke(null, new object[] { source, data, marker });
            var copy = Path.Combine(data, "7952987A", "saves", "profile", "slot");
            if (File.ReadAllText(copy) != "original" || File.ReadAllText(Path.Combine(data, "7952987A", "settings.ini")) != "graphics") throw new Exception("Copy failed");
            File.WriteAllText(copy, "test progress"); method.Invoke(null, new object[] { source, data, marker });
            if (File.ReadAllText(copy) != "test progress" || File.ReadAllText(Path.Combine(saves, "slot")) != "original") throw new Exception("Existing data changed");
            var conflict = Path.Combine(root, "conflict"); Directory.CreateDirectory(Path.Combine(conflict, "7952987A", "saves"));
            try { method.Invoke(null, new object[] { source, conflict, Path.Combine(root, "other-marker") }); throw new Exception("Existing data should be protected"); }
            catch (TargetInvocationException e) { if (!(e.InnerException is IOException)) throw; }
            Console.WriteLine("Save copy, original preservation, repeat launch, and conflict checks passed.");
        } finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
