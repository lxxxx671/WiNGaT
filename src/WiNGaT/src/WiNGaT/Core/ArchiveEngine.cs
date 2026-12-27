using ICSharpCode.SharpZipLib.Zip;

namespace WiNGaT.Core;

public sealed class ArchiveEngine
{
    public static int ParseLevel(string? level) => level?.ToLowerInvariant() switch
    {
        "none" or "store" => 0,
        "fast" or "low" => 3,
        "max" or "maximum" or "high" => 9,
        _ => 6
    };

    public Task CreateArchiveAsync(
        string archivePath,
        IEnumerable<string> sourcePaths,
        int level,
        string? password,
        IProgress<double>? progress,
        CancellationToken ct)
        => Task.Run(() =>
        {
            if (File.Exists(archivePath))
                File.Delete(archivePath);

            var sources = sourcePaths.ToList();
            if (sources.Count == 0)
                throw new InvalidOperationException("Не выбраны файлы или папки для упаковки.");

            var files = ExpandFiles(sources).ToList();
            var total = Math.Max(files.Count, 1);
            var done = 0;

            using var fs = File.Create(archivePath);
            using var zip = new ZipOutputStream(fs)
            {
                IsStreamOwner = true,
                Password = string.IsNullOrEmpty(password) ? null : password
            };
            zip.SetLevel(level);

            foreach (var file in files)
            {
                ct.ThrowIfCancellationRequested();

                var entryName = BuildEntryName(file);
                var entry = new ZipEntry(entryName)
                {
                    DateTime = File.GetLastWriteTime(file),
                    Size = new FileInfo(file).Length
                };
                zip.PutNextEntry(entry);

                using (var input = File.OpenRead(file))
                {
                    var buffer = new byte[81920];
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        ct.ThrowIfCancellationRequested();
                        zip.Write(buffer, 0, read);
                    }
                }

                zip.CloseEntry();
                done++;
                progress?.Report(done * 100.0 / total);
            }

            zip.Finish();
        }, ct);

    public Task ExtractArchiveAsync(
        string archivePath,
        string destinationDir,
        string? password,
        IProgress<double>? progress,
        CancellationToken ct)
        => Task.Run(() =>
        {
            if (!File.Exists(archivePath))
                throw new FileNotFoundException("Архив не найден.", archivePath);

            Directory.CreateDirectory(destinationDir);
            var fullDest = Path.GetFullPath(destinationDir);

            using var fs = File.OpenRead(archivePath);
            using var zip = new ZipFile(fs)
            {
                IsStreamOwner = true,
                Password = string.IsNullOrEmpty(password) ? null : password
            };

            var entries = new List<ZipEntry>();
            foreach (ZipEntry entry in zip)
                entries.Add(entry);

            var total = Math.Max(entries.Count, 1);
            var done = 0;

            foreach (var entry in entries)
            {
                ct.ThrowIfCancellationRequested();

                var destPath = Path.GetFullPath(Path.Combine(fullDest, entry.Name));
                if (!destPath.StartsWith(fullDest, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Недопустимый путь внутри архива.");

                if (entry.IsDirectory)
                {
                    Directory.CreateDirectory(destPath);
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
                    using var input = zip.GetInputStream(entry);
                    using var output = File.Create(destPath);
                    var buffer = new byte[81920];
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        ct.ThrowIfCancellationRequested();
                        output.Write(buffer, 0, read);
                    }
                }

                done++;
                progress?.Report(done * 100.0 / total);
            }
        }, ct);

    private static IEnumerable<string> ExpandFiles(IEnumerable<string> sources)
    {
        foreach (var src in sources)
        {
            if (File.Exists(src))
            {
                yield return src;
            }
            else if (Directory.Exists(src))
            {
                foreach (var f in Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories))
                    yield return f;
            }
        }
    }

    private static string BuildEntryName(string filePath)
    {
        var normalized = filePath.Replace('\\', '/');
        return normalized.TrimStart('/');
    }
}
