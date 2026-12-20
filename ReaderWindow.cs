using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TramMa
{
    internal sealed class ReaderWindow : Form
    {
        readonly Button open = new Button { Text = "Mở tệp…", AutoSize = true };
        readonly Button stop = new Button { Text = "Dừng", AutoSize = true, Enabled = false };
        readonly TextBox query = new TextBox { Width = 204, AccessibleName = "Từ cần tìm" };
        readonly Button find = new Button { Text = "Tìm tiếp", AutoSize = true, Enabled = false };
        readonly TextBox page = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, Multiline = true,
            ScrollBars = ScrollBars.Vertical, BackColor = Color.White, AccessibleName = "Nội dung tài liệu" };
        readonly Label status = new Label { AutoSize = true, Text = "Mở sách hoặc tài liệu để đọc văn bản." };
        CancellationTokenSource loading;
        string previousQuery;

        internal ReaderWindow()
        {
            Text = "Đọc tài liệu · AI dịch thuật";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(860, 640);
            MinimumSize = new Size(520, 360);
            Font = new Font("Segoe UI", 10);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var controls = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
            controls.Controls.AddRange(new Control[] { open, stop, query, find });
            layout.Controls.Add(controls, 0, 0);
            layout.Controls.Add(page, 0, 1);
            layout.Controls.Add(status, 0, 2);
            Controls.Add(layout);

            open.Click += async (sender, args) => await OpenDocument();
            stop.Click += (sender, args) => { if (loading != null) loading.Cancel(); };
            query.TextChanged += (sender, args) => UpdateButtons();
            find.Click += (sender, args) => FindNext();
            AcceptButton = find;
        }

        async Task OpenDocument()
        {
            if (loading != null) return;
            string file;
            using (var picker = new OpenFileDialog { Title = "Mở sách hoặc tài liệu", Filter = DocumentReader.Filters,
                CheckFileExists = true, RestoreDirectory = true })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                file = picker.FileName;
            }
            using (var cancellation = new CancellationTokenSource())
            {
                loading = cancellation;
                UpdateButtons();
                status.Text = "Đang đọc " + Path.GetFileName(file) + "…";
                try
                {
                    var token = cancellation.Token;
                    var document = await Task.Run(() => DocumentReader.Read(file, token), token);
                    if (IsDisposed) return;
                    token.ThrowIfCancellationRequested();
                    page.Text = document.Text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
                    page.SelectionStart = 0;
                    page.SelectionLength = 0;
                    previousQuery = null;
                    Text = Path.GetFileName(file) + " · AI dịch thuật";
                    status.Text = document.Partial ? "Chỉ hiển thị phần văn bản trích được trong giới hạn đọc." : document.Scope;
                }
                catch (OperationCanceledException)
                {
                    if (!IsDisposed) status.Text = "Đã dừng mở tài liệu.";
                }
                catch (Exception error)
                {
                    if (!IsDisposed) status.Text = error.Message;
                }
                finally
                {
                    loading = null;
                    if (!IsDisposed) UpdateButtons();
                }
            }
        }

        void UpdateButtons()
        {
            open.Enabled = loading == null;
            stop.Enabled = loading != null;
            find.Enabled = loading == null && page.TextLength > 0 && !String.IsNullOrWhiteSpace(query.Text);
        }

        void FindNext()
        {
            if (!find.Enabled) return;
            var term = query.Text.Trim();
            var text = page.Text;
            int start = term == previousQuery ? Math.Min(text.Length, page.SelectionStart + page.SelectionLength) : 0;
            int hit = text.IndexOf(term, start, StringComparison.CurrentCultureIgnoreCase);
            if (hit < 0 && start > 0) hit = text.IndexOf(term, StringComparison.CurrentCultureIgnoreCase);
            if (hit < 0)
            {
                status.Text = "Không tìm thấy “" + term + "”.";
                return;
            }
            previousQuery = term;
            page.Focus();
            page.Select(hit, term.Length);
            page.ScrollToCaret();
            status.Text = "Đã tìm thấy “" + term + "”.";
        }

        protected override void OnFormClosed(FormClosedEventArgs args)
        {
            if (loading != null) loading.Cancel();
            base.OnFormClosed(args);
        }
    }
}
