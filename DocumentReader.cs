using System;
using System.IO;
using System.Text;
using System.Threading;

namespace TramMa
{
    internal static class DocumentReader
    {
        internal const string Filters =
            "Tài liệu và sách|*.docx;*.xlsx;*.pptx;*.epub;*.mobi;*.prc;*.azw;*.azw3;*.azw4;*.pdf;*.txt;*.md;*.csv;*.tsv|" +
            "Sách điện tử|*.epub;*.mobi;*.prc;*.azw;*.azw3;*.azw4;*.pdf|" +
            "Tệp văn phòng|*.docx;*.xlsx;*.pptx;*.csv;*.tsv|Văn bản|*.txt;*.md|Tất cả tệp|*.*";

        internal static DocumentExcerpt Read(string file, CancellationToken token)
        {
            var path = LocalDocument.LocalPath(file);
            var extension = Path.GetExtension(path).ToLowerInvariant();
            var result = new DocumentExcerpt(DocumentExcerpt.ReaderLimit) { Scope = extension.TrimStart('.').ToUpperInvariant() };
            switch (extension)
            {
                case ".epub": result = ReadEpub(path, token); break;
                case ".docx": case ".xlsx": case ".pptx":
                    result = DocumentPackage.Read(path, extension, "", token, whole: true);
                    break;
                case ".mobi": case ".prc": case ".azw": case ".azw3": case ".azw4": case ".kfx":
                    result = KindleText.Read(path, extension, "", token, whole: true);
                    break;
                case ".pdf":
                    var pages = LocalDocument.IndexPdf(path, (page, total) => { }, token);
                    bool hasText = false;
                    foreach (var page in pages)
                    {
                        token.ThrowIfCancellationRequested();
                        bool empty = String.IsNullOrWhiteSpace(page.Value);
                        hasText |= !empty;
                        result.Add("Trang " + page.Key, empty ? "Trang này cần OCR để đọc chữ." : page.Value, DocumentExcerpt.ReaderLimit);
                    }
                    if (!hasText) throw new IOException("PDF không có lớp chữ. Hãy OCR tài liệu trước khi mở.");
                    break;
                case ".txt": case ".md": case ".csv": case ".tsv":
                    using (var reader = new StreamReader(path, new UTF8Encoding(false, true), true))
                    {
                        var text = new char[DocumentExcerpt.ReaderLimit];
                        int count = reader.ReadBlock(text, 0, text.Length);
                        result.Partial = reader.Peek() != -1;
                        result.Add("Văn bản", new string(text, 0, count), DocumentExcerpt.ReaderLimit);
                    }
                    break;
                case ".doc": case ".xls": case ".ppt":
                    throw new IOException("Hãy lưu tệp Office đời cũ dưới dạng DOCX, XLSX hoặc PPTX rồi mở lại.");
                default:
                    throw new IOException("AI dịch thuật chưa hỗ trợ định dạng này.");
            }
            token.ThrowIfCancellationRequested();
            if (result.Text.Length == 0)
                throw new IOException("Không tìm thấy văn bản có thể đọc trong tệp.");
            return result;
        }

        internal static DocumentExcerpt ReadEpub(string path, CancellationToken token)
        {
            var result = new DocumentExcerpt(DocumentExcerpt.ReaderLimit) { Scope = "EPUB" };
            foreach (var section in DocumentPackage.ForTranslation(path, token))
            {
                token.ThrowIfCancellationRequested();
                result.Add("Mục " + section.Key, section.Value, DocumentExcerpt.ReaderLimit);
            }
            return result;
        }
    }
}
