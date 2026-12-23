using System.IO.Compression;

namespace Ma2VersionManager;

internal sealed class ShowFileInfo
{
    public required byte[] Data { get; init; }
    public required bool IsGzip { get; init; }
    public required byte[] OldVersionBytes { get; init; }
    public required string OldVersion { get; init; }
}

internal static class ShowFileConverter
{
    private static readonly byte[] MaDataHeader = "MA DATA\0"u8.ToArray();

    public static bool TryParseVersion(string text, out byte[] diskBytes, out string normalized)
    {
        diskBytes = Array.Empty<byte>();
        normalized = string.Empty;

        string[] parts = text.Trim().Split('.');
        if (parts.Length != 4)
        {
            return false;
        }

        var values = new byte[4];
        for (int i = 0; i < 4; i++)
        {
            if (!byte.TryParse(parts[i], out values[i]))
            {
                return false;
            }
        }

        // values: major, minor, patch, build -> на диске в обратном порядке.
        diskBytes = new[] { values[3], values[2], values[1], values[0] };
        normalized = $"{values[0]}.{values[1]}.{values[2]}.{values[3]}";
        return true;
    }

    public static string FormatVersion(byte[] diskBytes)
    {
        if (diskBytes.Length != 4)
        {
            return "?";
        }

        return $"{diskBytes[3]}.{diskBytes[2]}.{diskBytes[1]}.{diskBytes[0]}";
    }

    public static ShowFileInfo Load(string filePath)
    {
        byte[] inputBytes = File.ReadAllBytes(filePath);
        bool isGzip = inputBytes.Length >= 2 && inputBytes[0] == 0x1F && inputBytes[1] == 0x8B;
        byte[] data = isGzip ? Decompress(inputBytes) : inputBytes;

        if (data.Length < 12 || !data.AsSpan(0, MaDataHeader.Length).SequenceEqual(MaDataHeader))
        {
            throw new InvalidDataException("Файл не является шоу-файлом grandMA2 (не найден заголовок \"MA DATA\").");
        }

        byte[] oldVersionBytes = data.AsSpan(8, 4).ToArray();
        return new ShowFileInfo
        {
            Data = data,
            IsGzip = isGzip,
            OldVersionBytes = oldVersionBytes,
            OldVersion = FormatVersion(oldVersionBytes),
        };
    }

    public static byte[] Convert(ShowFileInfo info, byte[] newVersionBytes, out int replacedCount)
    {
        byte[] data = (byte[])info.Data.Clone();
        int[] offsets = FindAll(data, info.OldVersionBytes);
        replacedCount = offsets.Length;

        foreach (int offset in offsets)
        {
            Buffer.BlockCopy(newVersionBytes, 0, data, offset, 4);
        }

        return info.IsGzip ? Compress(data) : data;
    }

    public static void Save(string filePath, byte[] bytes)
    {
        string fullPath = Path.GetFullPath(filePath);
        string directory = Path.GetDirectoryName(fullPath) ?? ".";
        string tempPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllBytes(tempPath, bytes);
            File.Move(tempPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    public static string BuildDefaultFileName(string sourcePath, string version)
    {
        string fileName = Path.GetFileName(sourcePath);
        (string baseName, string extension) = SplitShowFileName(fileName);
        string versionSuffix = version.Replace('.', '-');
        return $"{baseName}-{versionSuffix}{extension}";
    }

    public static string EnsureShowExtension(string outputPath, string sourcePath)
    {
        string lower = outputPath.ToLowerInvariant();
        if (lower.EndsWith(".show.gz") || lower.EndsWith(".show") || lower.EndsWith(".gz"))
        {
            return outputPath;
        }

        string sourceName = Path.GetFileName(sourcePath);
        (_, string extension) = SplitShowFileName(sourceName);
        return outputPath + extension;
    }

    private static (string BaseName, string Extension) SplitShowFileName(string fileName)
    {
        if (fileName.EndsWith(".show.gz", StringComparison.OrdinalIgnoreCase))
        {
            return (fileName[..^".show.gz".Length], ".show.gz");
        }

        if (fileName.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
        {
            return (fileName[..^".gz".Length], ".gz");
        }

        if (fileName.EndsWith(".show", StringComparison.OrdinalIgnoreCase))
        {
            return (fileName[..^".show".Length], ".show");
        }

        return (Path.GetFileNameWithoutExtension(fileName), Path.GetExtension(fileName));
    }

    private static int[] FindAll(byte[] data, byte[] pattern)
    {
        var offsets = new List<int>();
        for (int i = 0; i <= data.Length - pattern.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < pattern.Length; j++)
            {
                if (data[i + j] != pattern[j])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                offsets.Add(i);
            }
        }

        return offsets.ToArray();
    }

    private static byte[] Decompress(byte[] gzipBytes)
    {
        using var input = new MemoryStream(gzipBytes);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        gzip.CopyTo(output);
        return output.ToArray();
    }

    private static byte[] Compress(byte[] data)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(data, 0, data.Length);
        }

        return output.ToArray();
    }
}
