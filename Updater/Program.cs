using System.Diagnostics;
using System.IO.Compression;

class Program
{
    static int Main(string[] args)
    {
        string zip = GetArg(args, "--zip");
        string target = GetArg(args, "--target");
        string launch = GetArg(args, "--launch");

        if (string.IsNullOrEmpty(zip) || string.IsNullOrEmpty(target) || string.IsNullOrEmpty(launch))
        {
            Console.Error.WriteLine("Missing arguments. Usage: Updater --zip <zip> --target <dir> --launch <exe>");
            return 1;
        }

        WaitForProcessExit(Path.GetFileNameWithoutExtension(launch), 30000);

        var tempExtract = Path.Combine(Path.GetTempPath(), "AutoUpdateSample", "extract_" + Guid.NewGuid());
        Directory.CreateDirectory(tempExtract);

        try
        {
            ZipFile.ExtractToDirectory(zip, tempExtract, overwriteFiles: true);

            foreach (var file in Directory.EnumerateFiles(tempExtract, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(tempExtract, file);
                var dest = Path.Combine(target, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest, true);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Update failed: {ex.Message}");
            return 2;
        }
        finally
        {
            try { Directory.Delete(tempExtract, true); } catch { }
        }

        try
        {
            Process.Start(new ProcessStartInfo { FileName = launch, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Relaunch failed: {ex.Message}");
            return 3;
        }

        return 0;
    }

    static string GetArg(string[] args, string key)
    {
        var i = Array.FindIndex(args, a => a.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (i >= 0 && i + 1 < args.Length) return args[i + 1];
        var kv = args.FirstOrDefault(a => a.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase));
        if (kv != null) return kv.Substring(key.Length + 1).Trim('"');
        return "";
    }

    static void WaitForProcessExit(string processNameNoExt, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            var procs = Process.GetProcessesByName(processNameNoExt);
            if (procs.Length == 0) break;
            Thread.Sleep(500);
        }
    }
}
