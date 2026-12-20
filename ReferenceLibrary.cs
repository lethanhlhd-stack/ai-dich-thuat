using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace TramMa
{
    internal sealed class ReferenceLibrary
    {
        const int MaxDocuments = 60;
        const int PassagesPerFile = 5000;
        static readonly Regex Words = new Regex(@"[\p{L}\p{N}]{3,}", RegexOptions.Compiled);
        static readonly HashSet<string> Common = new HashSet<string>(
            "the and that this with from were been have will shall then into for are not can was một các của trong được này cho với khi trên những theo hoặc sau bằng phải nếu".Split(' '),
            StringComparer.OrdinalIgnoreCase);
        readonly string folder;

        internal ReferenceLibrary(string folder)
        {
            this.folder = folder;
        }

        internal string[] Files()
        {
            return Directory.Exists(folder) ? Directory.GetFiles(folder, "*.txt")
                .OrderBy(DisplayName, StringComparer.CurrentCultureIgnoreCase).ToArray() : new string[0];
        }

        internal static string DisplayName(string file)
        {
            return Path.GetFileNameWithoutExtension(file);
        }

        internal bool Import(string file, CancellationToken token)
        {
            Directory.CreateDirectory(folder);
            string output = Path.Combine(folder, Path.GetFileName(file) + ".txt");
            if (File.Exists(output)) throw new IOException("Đã có tài liệu cùng tên trong thư viện. Hãy đổi tên tệp trước khi nạp thêm.");
            if (Files().Length >= MaxDocuments) throw new IOException("Thư viện đã đạt giới hạn 60 tài liệu.");
            var document = DocumentReader.Read(file, token);
            string pending = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(pending, document.Text, new UTF8Encoding(false));
                token.ThrowIfCancellationRequested();
                File.Move(pending, output);
                return document.Partial;
            }
            finally { if (File.Exists(pending)) File.Delete(pending); }
        }

        internal void Remove(string file)
        {
            if (!Files().Contains(file, StringComparer.OrdinalIgnoreCase)) return;
            File.Delete(file);
        }

        internal sealed class Passage
        {
            internal string Name;
            internal string Text;
            internal HashSet<string> Terms;
        }

        static HashSet<string> Terms(string text)
        {
            return new HashSet<string>(Words.Matches(text.Normalize(NormalizationForm.FormC)).Cast<Match>()
                .Select(match => match.Value).Where(word => !Common.Contains(word)), StringComparer.OrdinalIgnoreCase);
        }

        internal List<Passage> Load(CancellationToken token)
        {
            var result = new List<Passage>();
            var files = Files();
            int perFile = files.Length == 0 ? 0 : Math.Min(PassagesPerFile, 12000 / files.Length);
            foreach (string file in files)
            {
                token.ThrowIfCancellationRequested();
                var text = File.ReadAllText(file, Encoding.UTF8);
                int start = 0;
                for (int part = 0; start < text.Length && part < perFile; part++)
                {
                    token.ThrowIfCancellationRequested();
                    int count = Math.Min(700, text.Length - start);
                    if (start + count < text.Length)
                    {
                        int end = text.LastIndexOf('\n', start + count - 1, count);
                        if (end < start + count / 2) end = text.LastIndexOf(' ', start + count - 1, count);
                        if (end >= start + count / 2) count = end - start + 1;
                        else if (Char.IsHighSurrogate(text[start + count - 1])) count--;
                    }
                    string section = text.Substring(start, count).Trim();
                    start += count;
                    if (section.Length == 0) continue;
                    result.Add(new Passage { Name = DisplayName(file), Text = section, Terms = Terms(section) });
                    if (result.Count == 12000) return result;
                }
            }
            return result;
        }

        internal static string Match(List<Passage> passages, string source)
        {
            if (passages.Count == 0) return "";
            var terms = Terms(source);
            return String.Join("\n\n", passages.Select(passage => new { Passage = passage, Score = terms.Count(passage.Terms.Contains) })
                .Where(hit => hit.Score >= 2).OrderByDescending(hit => hit.Score).Take(2)
                .Select(hit => "[" + hit.Passage.Name + "]\n" + hit.Passage.Text));
        }
    }
}
