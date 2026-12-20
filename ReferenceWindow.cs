using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TramMa
{
    internal sealed class ReferenceWindow : Form
    {
        readonly ReferenceLibrary library;
        readonly ListBox files = new ListBox { Dock = DockStyle.Fill, AccessibleName = "Tài liệu đã nạp" };
        readonly Button add = new Button { Text = "Nạp tài liệu…", AutoSize = true };
        readonly Button remove = new Button { Text = "Gỡ khỏi thư viện", AutoSize = true };
        readonly Label status = new Label { AutoSize = true, Text = "Các đoạn liên quan sẽ được dùng làm tham khảo khi dịch." };
        CancellationTokenSource importing;

        internal ReferenceWindow(ReferenceLibrary library)
        {
            this.library = library;
            Text = "Tài liệu tham khảo · AI dịch thuật";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(680, 430);
            MinimumSize = new Size(470, 300);
            Font = new Font("Segoe UI", 10);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            bar.Controls.AddRange(new Control[] { add, remove });
            layout.Controls.Add(bar, 0, 0);
            layout.Controls.Add(files, 0, 1);
            layout.Controls.Add(status, 0, 2);
            Controls.Add(layout);
            files.Format += (sender, args) => args.Value = ReferenceLibrary.DisplayName((string)args.ListItem);
            files.FormattingEnabled = true;
            files.SelectedIndexChanged += (sender, args) => UpdateButtons();
            add.Click += async (sender, args) => await AddFiles();
            remove.Click += (sender, args) => RemoveSelected();
            Shown += (sender, args) => RefreshFiles();
            UpdateButtons();
        }

        void RefreshFiles()
        {
            try
            {
                files.Items.Clear();
                files.Items.AddRange(library.Files());
            }
            catch (IOException ex) { status.Text = ex.Message; }
            catch (UnauthorizedAccessException ex) { status.Text = ex.Message; }
            UpdateButtons();
        }

        void UpdateButtons()
        {
            add.Enabled = importing == null;
            remove.Enabled = importing == null && files.SelectedItem != null;
        }

        async Task AddFiles()
        {
            string[] selection;
            using (var dialog = new OpenFileDialog { Filter = DocumentReader.Filters, Multiselect = true,
                Title = "Chọn tài liệu tham khảo", CheckFileExists = true, RestoreDirectory = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                selection = dialog.FileNames;
            }

            using (var cancellation = new CancellationTokenSource())
            {
                importing = cancellation;
                UpdateButtons();
                int saved = 0;
                int partial = 0;
                var failures = new System.Collections.Generic.List<string>();
                try
                {
                    foreach (string file in selection)
                    {
                        if (IsDisposed) return;
                        status.Text = "Đang nạp " + Path.GetFileName(file) + "…";
                        try
                        {
                            if (await Task.Run(() => library.Import(file, cancellation.Token), cancellation.Token)) partial++;
                            saved++;
                        }
                        catch (OperationCanceledException) { return; }
                        catch (Exception ex) { failures.Add(Path.GetFileName(file) + " · " + ex.Message); }
                    }
                    if (IsDisposed) return;
                    status.Text = "Đã nạp " + saved + " tài liệu." +
                        (partial > 0 ? " " + partial + " tài liệu chỉ trích được một phần." : "");
                    if (failures.Count > 0)
                        MessageBox.Show(this, String.Join(Environment.NewLine, failures), "Tệp chưa nạp được",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                finally
                {
                    importing = null;
                    if (!IsDisposed) RefreshFiles();
                }
            }
        }

        void RemoveSelected()
        {
            var file = files.SelectedItem as string;
            if (file == null) return;
            if (MessageBox.Show(this, "Gỡ bản văn bản tham khảo “" + ReferenceLibrary.DisplayName(file) + "”?",
                "Gỡ tài liệu", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { library.Remove(file); status.Text = "Đã gỡ tài liệu tham khảo."; }
            catch (IOException ex) { status.Text = ex.Message; }
            catch (UnauthorizedAccessException ex) { status.Text = ex.Message; }
            RefreshFiles();
        }

        protected override void OnFormClosed(FormClosedEventArgs args)
        {
            if (importing != null) importing.Cancel();
            base.OnFormClosed(args);
        }
    }
}
