// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text;
using System.Text.RegularExpressions;

namespace WinIPTV.Services
{
    public sealed record LogEntry(
        DateTimeOffset? Timestamp,
        string Level,
        string Message,
        string? Exception,
        string RawLine);

    public sealed partial class LogFileService
    {
        [GeneratedRegex(@"^(?<ts>\d{4}-\d{2}-\d{2}\s+\d{2}:\d{2}:\d{2}\.\d{3}\s+[+\-]\d{2}:\d{2})\s+\[(?<lvl>[A-Z]{3})\]\s+(?<msg>.*)$", RegexOptions.Compiled)]
        private static partial Regex LogEntryRegex();

        private static readonly Regex LineRegex =
            LogEntryRegex();

        public string GetDefaultLogDir()
            => Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WinIPTV",
                "Logs");

        public IReadOnlyList<string> ListLogFiles(string logDir)
        {
            if (!Directory.Exists(logDir))
            {
                return [];
            }

            return [..
                Directory.GetFiles(logDir, "WinIPTV_*.log", SearchOption.TopDirectoryOnly)
                .OrderByDescending(File.GetLastWriteTimeUtc)];
        }

        public async Task<(IReadOnlyList<LogEntry> entries, long nextOffset)> ReadTailAsync(
            string filePath,
            int maxLines,
            CancellationToken ct)
        {
            if (!File.Exists(filePath))
            {
                return (Array.Empty<LogEntry>(), 0);
            }

            // Read from end by blocks until we have enough newlines.
            const int blockSize = 64 * 1024;

            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            long length = fs.Length;
            long pos = length;

            var buffer = new byte[blockSize];
            var sb = new StringBuilder();

            int linesFound = 0;

            while (pos > 0 && linesFound <= maxLines)
            {
                int readSize = (int)Math.Min(blockSize, pos);
                pos -= readSize;

                fs.Seek(pos, SeekOrigin.Begin);
                int read = await fs.ReadAsync(buffer.AsMemory(0, readSize), ct);

                var chunk = Encoding.UTF8.GetString(buffer, 0, read);
                sb.Insert(0, chunk);

                linesFound = CountNewLines(sb);
            }

            var allLines = SplitLines(sb.ToString());
            var tail =
                allLines.Count > maxLines
                ? [.. allLines.Skip(allLines.Count - maxLines)]
                : allLines;

            var entries = ParseEntries(tail);
            return (entries, length);
        }

        public async Task<(IReadOnlyList<LogEntry> entries, long nextOffset)> ReadFromOffsetAsync(
            string filePath,
            long offset,
            int maxBytes,
            CancellationToken ct)
        {
            if (!File.Exists(filePath))
            {
                return (Array.Empty<LogEntry>(), offset);
            }

            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (offset > fs.Length)
            {
                offset = fs.Length;
            }

            fs.Seek(offset, SeekOrigin.Begin);
            int toRead = (int)Math.Min(maxBytes, fs.Length - offset);
            if (toRead <= 0)
            {
                return (Array.Empty<LogEntry>(), fs.Length);
            }

            var buffer = new byte[toRead];
            int read = await fs.ReadAsync(buffer.AsMemory(0, toRead), ct);

            var text = Encoding.UTF8.GetString(buffer, 0, read);
            var lines = SplitLines(text);

            var entries = ParseEntries(lines);
            return (entries, fs.Position);
        }

        private static int CountNewLines(StringBuilder sb)
        {
            int c = 0;
            for (int i = 0; i < sb.Length; i++)
            {
                if (sb[i] == '\n')
                {
                    c++;
                }
            }

            return c;
        }

        private static List<string> SplitLines(string text)
        {
            // keep it simple; Serilog writes \r\n typically
            return [..
                text.Replace("\r\n", "\n").Replace('\r', '\n')
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)];
        }

        private static IReadOnlyList<LogEntry> ParseEntries(IReadOnlyList<string> lines)
        {
            // Serilog template in your config is:
            // "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
            // Exceptions can spill into subsequent lines; we stitch them onto the previous entry.
            var result = new List<LogEntry>();
            LogEntry? current = null;
            var exSb = new StringBuilder();

            void FlushCurrent()
            {
                if (current is null)
                {
                    return;
                }

                var ex = exSb.Length == 0 ? null : exSb.ToString().TrimEnd();
                result.Add(current with { Exception = ex });
                current = null;
                exSb.Clear();
            }

            foreach (var raw in lines)
            {
                var m = LineRegex.Match(raw);
                if (m.Success)
                {
                    FlushCurrent();

                    DateTimeOffset? ts = null;
                    if (DateTimeOffset.TryParse(m.Groups["ts"].Value, out var parsed))
                    {
                        ts = parsed;
                    }

                    current = new LogEntry(
                        Timestamp: ts,
                        Level: m.Groups["lvl"].Value,
                        Message: m.Groups["msg"].Value,
                        Exception: null,
                        RawLine: raw);

                    continue;
                }

                // Continuation (exception or wrapped lines)
                if (current is null)
                {
                    // orphan line
                    result.Add(new LogEntry(null, "UNK", raw, null, raw));
                }
                else
                {
                    exSb.AppendLine(raw);
                }
            }

            FlushCurrent();
            return result;
        }
    }
}
