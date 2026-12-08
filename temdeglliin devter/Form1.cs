using System.Diagnostics;
using System.Drawing.Printing;

namespace temdeglliin_devter
{
    public partial class Form1 : Form
    {
        // ====== Uuriinhoo medeelliig ene 2 mor deer soliorooi ======
        private const string StudentName = "Б.Бат-Оргил";
        private const string StudentCode = "M.IT24D040";

        private TabControl xTabs;
        private MenuStrip xMenu;
        private ToolStrip xTool;
        private StatusStrip xStatus;
        private int xCounter = 0;

        public Form1()
        {
            InitializeComponent();
            XInit();
        }

        // ================= Control-uudiig olj holboh =================
        private static List<Control> XGetAll(Control root)
        {
            var list = new List<Control>();
            foreach (Control c in root.Controls)
            {
                list.Add(c);
                list.AddRange(XGetAll(c));
            }
            return list;
        }

        private void XInit()
        {
            var all = XGetAll(this);
            xTabs = all.OfType<TabControl>().FirstOrDefault();
            xMenu = all.OfType<MenuStrip>().FirstOrDefault();
            xStatus = all.OfType<StatusStrip>().FirstOrDefault();
            xTool = all.OfType<ToolStrip>().FirstOrDefault(t => !(t is MenuStrip) && !(t is StatusStrip));

            if (xTabs == null)
            {
                MessageBox.Show("TabControl oldsongui!");
                return;
            }

            xCounter = xTabs.TabPages.Count;
            foreach (TabPage tp in xTabs.TabPages) XPreparePage(tp);
            xTabs.SelectedIndexChanged += (s, e) => XUpdateStatus();

            XBuildMenu();
            XWireToolbar();
            XWireMyInfo();
            XUpdateStatus();
        }

        // ================= Tab / RichTextBox =================
        private void XPreparePage(TabPage tp)
        {
            var rtb = tp.Controls.OfType<RichTextBox>().FirstOrDefault();
            if (rtb == null)
            {
                rtb = new RichTextBox();
                rtb.Dock = DockStyle.Fill;
                rtb.BorderStyle = BorderStyle.None;
                rtb.Font = new Font("Segoe UI", 12F);
                tp.Controls.Add(rtb);
            }
            rtb.TextChanged += (s, e) => XSetModified(tp, true);
            rtb.SelectionChanged += (s, e) => XUpdateStatus();
        }

        private RichTextBox XRtb()
        {
            return xTabs?.SelectedTab?.Controls.OfType<RichTextBox>().FirstOrDefault();
        }

        private void XSetModified(TabPage tp, bool modified)
        {
            string t = tp.Text.TrimEnd('*');
            tp.Text = modified ? t + "*" : t;
        }

        private TabPage XNewTab(string title)
        {
            var tp = new TabPage(title);
            xTabs.TabPages.Add(tp);
            XPreparePage(tp);
            xTabs.SelectedTab = tp;
            return tp;
        }

        // ================= Файл =================
        private void DoNew()
        {
            xCounter++;
            XNewTab("Тэмдэглэл" + xCounter);
            XUpdateStatus();
        }

        private void DoOpen()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Текст (*.txt)|*.txt|RichText (*.rtf)|*.rtf|Бүгд (*.*)|*.*";
                if (ofd.ShowDialog() != DialogResult.OK) return;

                var tp = XNewTab(Path.GetFileName(ofd.FileName));
                var rtb = tp.Controls.OfType<RichTextBox>().First();
                if (Path.GetExtension(ofd.FileName).ToLower() == ".rtf")
                    rtb.LoadFile(ofd.FileName, RichTextBoxStreamType.RichText);
                else
                    rtb.LoadFile(ofd.FileName, RichTextBoxStreamType.PlainText);
                tp.Tag = ofd.FileName;
                XSetModified(tp, false);
            }
        }

        private bool DoSave()
        {
            var tp = xTabs.SelectedTab;
            if (tp == null) return false;
            string path = tp.Tag as string;
            if (string.IsNullOrEmpty(path)) return DoSaveAs();
            return XWriteFile(tp, path);
        }

        private bool DoSaveAs()
        {
            var tp = xTabs.SelectedTab;
            if (tp == null) return false;
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Текст (*.txt)|*.txt|RichText (*.rtf)|*.rtf";
                sfd.FileName = tp.Text.TrimEnd('*');
                if (sfd.ShowDialog() != DialogResult.OK) return false;
                return XWriteFile(tp, sfd.FileName);
            }
        }

        private bool XWriteFile(TabPage tp, string path)
        {
            var rtb = tp.Controls.OfType<RichTextBox>().FirstOrDefault();
            if (rtb == null) return false;
            try
            {
                if (Path.GetExtension(path).ToLower() == ".rtf")
                    rtb.SaveFile(path, RichTextBoxStreamType.RichText);
                else
                    rtb.SaveFile(path, RichTextBoxStreamType.PlainText);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Хадгалж чадсангүй: " + ex.Message);
                return false;
            }
            tp.Tag = path;
            tp.Text = Path.GetFileName(path);
            return true;
        }

        private void DoPrint()
        {
            var rtb = XRtb();
            if (rtb == null) return;
            string text = rtb.Text;
            int pos = 0;
            var pd = new PrintDocument();
            pd.PrintPage += (s, e) =>
            {
                var fmt = new StringFormat();
                var font = rtb.Font;
                string rest = text.Substring(pos);
                e.Graphics.MeasureString(rest, font, e.MarginBounds.Size, fmt, out int chars, out int lines);
                e.Graphics.DrawString(rest.Substring(0, chars), font, Brushes.Black, e.MarginBounds, fmt);
                pos += chars;
                e.HasMorePages = pos < text.Length;
            };
            using (var dlg = new PrintDialog())
            {
                dlg.Document = pd;
                if (dlg.ShowDialog() == DialogResult.OK) pd.Print();
            }
        }

        private void DoCloseTab()
        {
            var tp = xTabs.SelectedTab;
            if (tp == null) return;
            if (tp.Text.EndsWith("*"))
            {
                var r = MessageBox.Show("Хадгалах уу?", "Тэмдэглэлийн дэвтэр",
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return;
                if (r == DialogResult.Yes && !DoSave()) return;
            }
            xTabs.TabPages.Remove(tp);
            if (xTabs.TabPages.Count == 0) DoNew();
            XUpdateStatus();
        }

        // ================= Засвар =================
        private void DoUndo() { XRtb()?.Undo(); }
        private void DoRedo() { XRtb()?.Redo(); }
        private void DoCut() { XRtb()?.Cut(); }
        private void DoCopy() { XRtb()?.Copy(); }
        private void DoPaste() { XRtb()?.Paste(); }
        private void DoSelectAll() { XRtb()?.SelectAll(); }

        private void DoFind()
        {
            var rtb = XRtb();
            if (rtb == null) return;
            string q = XPrompt("Хайх", "Хайх текстээ бичнэ үү:");
            if (string.IsNullOrEmpty(q)) return;

            int start = rtb.SelectionStart + rtb.SelectionLength;
            int idx = rtb.Find(q, start, RichTextBoxFinds.None);
            if (idx < 0) idx = rtb.Find(q, 0, RichTextBoxFinds.None);
            if (idx < 0) MessageBox.Show("Олдсонгүй.");
            else rtb.Focus();
        }

        private string XPrompt(string title, string label)
        {
            using (var f = new Form())
            {
                f.Text = title;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.ClientSize = new Size(320, 110);
                var lbl = new Label { Text = label, Left = 12, Top = 12, AutoSize = true };
                var tb = new TextBox { Left = 12, Top = 38, Width = 296 };
                var ok = new Button { Text = "OK", Left = 150, Top = 72, Width = 75, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Болих", Left = 233, Top = 72, Width = 75, DialogResult = DialogResult.Cancel };
                f.Controls.AddRange(new Control[] { lbl, tb, ok, cancel });
                f.AcceptButton = ok;
                f.CancelButton = cancel;
                return f.ShowDialog(this) == DialogResult.OK ? tb.Text : null;
            }
        }

        // ================= Үзэх =================
        private void DoFont()
        {
            var rtb = XRtb();
            if (rtb == null) return;
            using (var d = new FontDialog())
            {
                d.Font = rtb.SelectionFont ?? rtb.Font;
                if (d.ShowDialog() == DialogResult.OK) rtb.SelectionFont = d.Font;
            }
        }

        private void DoColor()
        {
            var rtb = XRtb();
            if (rtb == null) return;
            using (var d = new ColorDialog())
            {
                if (d.ShowDialog() == DialogResult.OK) rtb.SelectionColor = d.Color;
            }
        }

        private void DoOpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show("Нээж чадсангүй: " + ex.Message); }
        }

        // ================= Бусад =================
        private void DoDateTime()
        {
            var rtb = XRtb();
            if (rtb == null) return;
            rtb.SelectionStart = rtb.TextLength;
            rtb.SelectionLength = 0;
            rtb.SelectionFont = new Font(rtb.Font, FontStyle.Italic);
            rtb.SelectionColor = Color.DarkOrange;
            rtb.SelectedText = "Сайн байна уу? " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n";
            rtb.SelectionFont = rtb.Font;
            rtb.SelectionColor = rtb.ForeColor;
        }

        private void DoImage()
        {
            var rtb = XRtb();
            if (rtb == null) return;
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Зураг|*.jpg;*.jpeg;*.png;*.bmp;*.gif";
                if (ofd.ShowDialog() != DialogResult.OK) return;
                using (var temp = Image.FromFile(ofd.FileName))
                {
                    Clipboard.SetImage(new Bitmap(temp));
                }
                rtb.Paste();
            }
        }

        private void DoAbout()
        {
            using (var f = new Form())
            {
                f.Text = "About";
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.ClientSize = new Size(520, 400);
                f.BackColor = Color.FromArgb(0, 128, 128);

                string[] lines =
                {
                    "Тэмдэглэлийн дэвтэр",
                    "Version 1.0",
                    "Copyright : © 2026 МЗБ-3 (МУБИС)",
                    "All rights reserved",
                    "Оюутан: " + StudentName,
                    "Оюутны код: " + StudentCode
                };
                int y = 24;
                foreach (var t in lines)
                {
                    f.Controls.Add(new Label
                    {
                        Text = t,
                        ForeColor = Color.White,
                        Font = new Font("Segoe UI", 13F),
                        AutoSize = true,
                        Left = 30,
                        Top = y
                    });
                    y += 52;
                }
                var ok = new Button
                {
                    Text = "OK",
                    DialogResult = DialogResult.OK,
                    Left = 420,
                    Top = 355,
                    Width = 80,
                    BackColor = Color.White
                };
                f.Controls.Add(ok);
                f.AcceptButton = ok;
                f.ShowDialog(this);
            }
        }

        // ================= Tses =================
        private ToolStripMenuItem XTop(string key)
        {
            if (xMenu == null) return null;
            return xMenu.Items.OfType<ToolStripMenuItem>()
                .FirstOrDefault(m => m.Text.Replace("&", "").Trim().Contains(key));
        }

        private void XAdd(ToolStripMenuItem parent, string text, Action act, string hint = null)
        {
            var it = new ToolStripMenuItem(text);
            if (hint != null) it.ShortcutKeyDisplayString = hint;
            it.Click += (s, e) => act();
            parent.DropDownItems.Add(it);
        }

        private void XBuildMenu()
        {
            if (xMenu == null) return;

            var file = XTop("Файл");
            if (file != null && file.DropDownItems.Count == 0)
            {
                XAdd(file, "Шинэ", DoNew, "Ctrl+N");
                XAdd(file, "Нээх...", DoOpen, "Ctrl+O");
                XAdd(file, "Хадгалах", () => DoSave(), "Ctrl+S");
                XAdd(file, "Өөр нэрээр хадгалах...", () => DoSaveAs());
                XAdd(file, "Хэвлэх...", DoPrint, "Ctrl+P");
                file.DropDownItems.Add(new ToolStripSeparator());
                XAdd(file, "Гарах", () => Close());
            }

            var edit = XTop("Засвар");
            if (edit != null && edit.DropDownItems.Count == 0)
            {
                XAdd(edit, "Буцаах", DoUndo, "Ctrl+Z");
                XAdd(edit, "Дахих", DoRedo, "Ctrl+Y");
                edit.DropDownItems.Add(new ToolStripSeparator());
                XAdd(edit, "Таслах", DoCut, "Ctrl+X");
                XAdd(edit, "Хуулах", DoCopy, "Ctrl+C");
                XAdd(edit, "Буулгах", DoPaste, "Ctrl+V");
                XAdd(edit, "Бүгдийг сонгох", DoSelectAll, "Ctrl+A");
                edit.DropDownItems.Add(new ToolStripSeparator());
                XAdd(edit, "Хайх...", DoFind, "Ctrl+F");
            }

            var view = XTop("Үзэх");
            if (view != null && view.DropDownItems.Count == 0)
            {
                XAdd(view, "Фонт...", DoFont);
                XAdd(view, "Өнгө...", DoColor);
                var wrap = new ToolStripMenuItem("Мөр таслах") { Checked = true, CheckOnClick = true };
                wrap.Click += (s, e) =>
                {
                    foreach (TabPage tp in xTabs.TabPages)
                        foreach (var r in tp.Controls.OfType<RichTextBox>())
                            r.WordWrap = wrap.Checked;
                };
                view.DropDownItems.Add(wrap);
            }

            var web = XTop("Вэб");
            if (web != null && web.DropDownItems.Count == 0)
            {
                XAdd(web, "Google", () => DoOpenUrl("https://www.google.com"));
                XAdd(web, "YouTube", () => DoOpenUrl("https://www.youtube.com"));
            }

            var win = XTop("Цонх");
            if (win != null && win.DropDownItems.Count == 0)
            {
                XAdd(win, "Дараагийн таб", () =>
                {
                    if (xTabs.TabCount > 0)
                        xTabs.SelectedIndex = (xTabs.SelectedIndex + 1) % xTabs.TabCount;
                });
                XAdd(win, "Өмнөх таб", () =>
                {
                    if (xTabs.TabCount > 0)
                        xTabs.SelectedIndex = (xTabs.SelectedIndex - 1 + xTabs.TabCount) % xTabs.TabCount;
                });
                XAdd(win, "Таб хаах", DoCloseTab);
            }

            var help = XTop("Тусламж");
            if (help != null && help.DropDownItems.Count == 0)
            {
                XAdd(help, "Программын тухай", DoAbout);
            }

            var other = XTop("Бусад");
            if (other != null && other.DropDownItems.Count == 0)
            {
                XAdd(other, "Огноо, цаг оруулах", DoDateTime);
                XAdd(other, "Зураг оруулах...", DoImage);
            }
        }

        // ================= Tovchnii murr =================
        private void XWireToolbar()
        {
            if (xTool == null) return;
            var btns = xTool.Items.OfType<ToolStripButton>().ToList();

            Action[] acts =
            {
                DoNew, DoOpen, () => DoSave(), () => DoSaveAs(), DoPrint,
                DoCut, DoCopy, DoPaste, DoUndo, DoRedo,
                DoFind, DoDateTime, DoImage
            };
            string[] tips =
            {
                "Шинэ", "Нээх", "Хадгалах", "Өөр нэрээр хадгалах", "Хэвлэх",
                "Таслах", "Хуулах", "Буулгах", "Буцаах", "Дахих",
                "Хайх", "Огноо, цаг", "Зураг оруулах"
            };

            for (int i = 0; i < btns.Count && i < acts.Length; i++)
            {
                var act = acts[i];
                btns[i].ToolTipText = tips[i];
                btns[i].Click += (s, e) => act();
            }
        }

        private void XWireMyInfo()
        {
            var items = new List<ToolStripItem>();
            if (xMenu != null) items.AddRange(xMenu.Items.Cast<ToolStripItem>());
            if (xTool != null) items.AddRange(xTool.Items.Cast<ToolStripItem>());
            var my = items.FirstOrDefault(i => i.Text != null && i.Text.Contains("Миний"));
            if (my != null) my.Click += (s, e) => DoAbout();
        }

        // ================= Status =================
        private void XUpdateStatus()
        {
            if (xStatus == null) return;
            var rtb = XRtb();
            if (rtb == null) return;

            int idx = rtb.SelectionStart;
            int line = rtb.GetLineFromCharIndex(idx);
            int col = idx - rtb.GetFirstCharIndexFromLine(line);

            var labels = xStatus.Items.OfType<ToolStripStatusLabel>().ToList();
            string mor = "Мөр: " + (line + 1);
            string bag = "Багана: " + (col + 1);
            string ln = "Line: " + (line + 1);

            if (labels.Count >= 4)
            {
                labels[0].Text = "Ready";
                labels[1].Text = mor;
                labels[2].Text = bag;
                labels[3].Text = ln;
            }
            else if (labels.Count >= 2)
            {
                labels[0].Text = "Ready";
                labels[labels.Count - 1].Text = mor + "  " + bag + "  " + ln;
            }
            else if (labels.Count == 1)
            {
                labels[0].Text = "Ready  " + mor + "  " + bag + "  " + ln;
            }
        }

        private void toolStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {

        }
    }
}