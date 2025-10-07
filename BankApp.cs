using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BankingSystem
{
    public partial class BankApp : Form
    {
        private const string AccountsFile = "accounts.txt";
        private const string TransactionsFile = "transactions.txt";
        private Dictionary<string, (string Password, double Balance)> accounts;
        private string currentUser = null;

        private static class Theme
        {
            public static readonly Color Primary = Color.FromArgb(28, 100, 242);
            public static readonly Color PrimaryHover = Color.FromArgb(24, 90, 220);
            public static readonly Color Teal = Color.FromArgb(16, 185, 129);
            public static readonly Color Surface = Color.FromArgb(246, 248, 251);
            public static readonly Color Panel = Color.White;
            public static readonly Color Text = Color.FromArgb(17, 24, 39);
            public static readonly Color Subtle = Color.FromArgb(107, 114, 128);
            public static readonly Color Danger = Color.FromArgb(239, 68, 68);

            public const string FontFamily = "Segoe UI";
        }

        private readonly ToolTip tt = new ToolTip();

        public BankApp()
        {
            this.DoubleBuffered = true;
            this.MinimumSize = new Size(760, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "Modern Banking System";
            this.Font = new Font(Theme.FontFamily, 10f);
            this.BackColor = Theme.Surface;
            this.FormBorderStyle = FormBorderStyle.Sizable;

            this.Opacity = 0;
            var fade = new Timer { Interval = 10 };
            fade.Tick += (s, e) =>
            {
                this.Opacity = Math.Min(1, this.Opacity + 0.04);
                if (this.Opacity >= 1) ((Timer)s).Stop();
            };
            this.Load += (s, e) => fade.Start();

            LoadAccounts();
            ShowLoginScreen();
        }

        private void LoadAccounts()
        {
            accounts = new Dictionary<string, (string, double)>();
            if (!File.Exists(AccountsFile)) return;

            foreach (var line in File.ReadAllLines(AccountsFile))
            {
                var parts = line.Split(',');
                if (parts.Length == 3 && double.TryParse(parts[2], out double bal))
                    accounts[parts[0]] = (parts[1], bal);
            }
        }

        private void SaveAccounts()
        {
            var lines = accounts.Select(a => $"{a.Key},{a.Value.Password},{a.Value.Balance}");
            File.WriteAllLines(AccountsFile, lines);
        }

        private void LogTransaction(string username, string action, double amount, double balance, double fee = 0, string receiver = null)
        {
            string line = string.IsNullOrEmpty(receiver)
                ? $"{DateTime.Now}, {username}, {action}, {amount}, Fee: {fee}, Balance: {balance}"
                : $"{DateTime.Now}, {username}, {action} -> {receiver}, {amount}, Fee: {fee}, Balance: {balance}";

            File.AppendAllText(TransactionsFile, line + Environment.NewLine);
        }

        private void ClearScreen() => Controls.Clear();

        private static void Round(Control c, int radius = 10)
        {
            c.Resize += (s, e) =>
            {
                var path = new GraphicsPath();
                var rect = c.ClientRectangle;
                int d = radius * 2;
                path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                c.Region = new Region(path);
            };
        }

        private Button PrimaryButton(string text)
        {
            var b = new Button
            {
                Text = text,
                Height = 42,
                Dock = DockStyle.Top,
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(new FontFamily(Theme.FontFamily), 10.5f, FontStyle.Bold),
                TabStop = true
            };
            b.FlatAppearance.BorderSize = 0;
            Round(b, 8);
            b.MouseEnter += (s, e) => b.BackColor = Theme.PrimaryHover;
            b.MouseLeave += (s, e) => b.BackColor = Theme.Primary;
            b.MouseDown += (s, e) => b.BackColor = Color.FromArgb(20, 78, 200);
            b.MouseUp += (s, e) => b.BackColor = Theme.PrimaryHover;
            return b;
        }

        private Button GhostButton(string text)
        {
            var b = new Button
            {
                Text = text,
                Height = 40,
                Dock = DockStyle.Top,
                BackColor = Color.White,
                ForeColor = Theme.Text,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(Theme.FontFamily, 10f)
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(229, 231, 235);
            b.FlatAppearance.BorderSize = 1;
            Round(b, 8);
            b.MouseEnter += (s, e) => b.BackColor = Color.FromArgb(246, 248, 251);
            b.MouseLeave += (s, e) => b.BackColor = Color.White;
            return b;
        }

        private Panel CardPanel()
        {
            var p = new Panel
            {
                BackColor = Theme.Panel,
                Dock = DockStyle.Fill,
                Padding = new Padding(28),
                // margin so the shadow won’t look clipped next to neighbors
                Margin = new Padding(12)
            };

            Round(p, 14);

            // attach the normal drop shadow AFTER the panel has a parent
            this.Load += delegate
            {
                if (p.Parent != null)
                {
                    // cornerRadius: 14 (matches your Round), yOffset: 8, blur: 24, opacity ~15% (38)
                    AddDropShadow(p, cornerRadius: 14, yOffset: 5, blur: 15, maxAlpha: 10);


                }
            };

            p.Paint += delegate (object s, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(235, 238, 243)))
                {
                    var r = p.ClientRectangle; r.Width--; r.Height--;
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawRectangle(pen, r);
                }
            };
            return p;
        }


        private Label H1(string text) => new Label
        {
            Text = text,
            AutoSize = true,
            Font = new Font(Theme.FontFamily, 18f, FontStyle.Bold),
            ForeColor = Theme.Text,
            Padding = new Padding(0, 0, 0, 8),
            AccessibleName = "Heading"
        };

        private Label SubtleText(string text) => new Label
        {
            Text = text,
            AutoSize = true,
            ForeColor = Theme.Subtle
        };

        private TextBox ModernTextBox(bool password = false)
        {
            var tb = new TextBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font(Theme.FontFamily, 10f),
                Height = 34,
                Dock = DockStyle.Top
            };
            if (password) tb.UseSystemPasswordChar = true;
            tb.GotFocus += (s, e) => tb.BackColor = Color.FromArgb(250, 252, 255);
            tb.LostFocus += (s, e) => tb.BackColor = Color.White;
            return tb;
        }

        private TableLayoutPanel TwoColumn()
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Surface,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(24, 32, 24, 24)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 24)); // gutter
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            return grid;
        }

        // ============ Screens ============
        private void ShowLoginScreen()
        {
            ClearScreen();

            var grid = TwoColumn();
            Controls.Add(grid);

            var heroCard = CardPanel();
            var heroStack = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4 };
            heroStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            heroStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            heroStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            heroStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var title = H1("💳 Modern Banking \nSystem");
            var tagline = SubtleText("Fast, secure, and simple. \nManage deposits, withdrawals, transfers, \nand more.");

            heroStack.Controls.Add(title);
            heroStack.Controls.Add(tagline);
            heroCard.Controls.Add(heroStack);

            var loginCard = CardPanel();
            var formStack = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 10 };
            formStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            formStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
            formStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            formStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            formStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 6));
            formStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            formStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            formStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            formStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            formStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var loginTitle = H1("Sign in");
            var userLbl = new Label { Text = "Username", AutoSize = true, ForeColor = Theme.Text, Font = new Font(new FontFamily(Theme.FontFamily), 10f, FontStyle.Bold) };
            var userTb = ModernTextBox();
            userTb.AccessibleName = "Username field";
            userTb.AccessibleDescription = "Enter your username";
            var passLbl = new Label { Text = "Password", AutoSize = true, ForeColor = Theme.Text, Font = new Font(new FontFamily(Theme.FontFamily), 10f, FontStyle.Bold) };
            var passTb = ModernTextBox(password: true);
            passTb.AccessibleName = "Password field";
            passTb.AccessibleDescription = "Enter your password";

            var errorLbl = new Label { AutoSize = true, ForeColor = Theme.Danger, Visible = false };

            var loginBtn = PrimaryButton("Login");
            var createBtn = GhostButton("Create Account");

            tt.SetToolTip(loginBtn, "Sign in to your account");
            tt.SetToolTip(createBtn, "Create a new account");

            loginBtn.Click += (s, e) =>
            {
                string user = userTb.Text.Trim();
                string pass = passTb.Text.Trim();

                if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
                {
                    errorLbl.Text = "Please enter both username and password.";
                    errorLbl.Visible = true;
                    return;
                }

                if (accounts.ContainsKey(user) && accounts[user].Password == pass)
                {
                    currentUser = user;
                    ShowDashboard();
                }
                else
                {
                    errorLbl.Text = "Invalid credentials. Try again.";
                    errorLbl.Visible = true;
                }
            };

            createBtn.Click += (s, e) =>
            {
                var user = ShowInputDialog("Create Account", "Enter username:");
                if (string.IsNullOrWhiteSpace(user)) return;
                if (accounts.ContainsKey(user)) { MessageBox.Show("Account already exists!"); return; }

                var pass = ShowInputDialog("Create Account", "Set password:");
                if (string.IsNullOrWhiteSpace(pass)) return;

                accounts[user] = (pass, 0.0);
                SaveAccounts();
                MessageBox.Show($"Account created for {user}");
            };

            formStack.Controls.Add(loginTitle);
            formStack.Controls.Add(new Panel() { Height = 1, Dock = DockStyle.Top });
            formStack.Controls.Add(userLbl);
            formStack.Controls.Add(userTb);
            formStack.Controls.Add(new Panel() { Height = 6, Dock = DockStyle.Top });
            formStack.Controls.Add(passLbl);
            formStack.Controls.Add(passTb);
            formStack.Controls.Add(new Panel() { Height = 12, Dock = DockStyle.Top });
            formStack.Controls.Add(errorLbl);
            formStack.Controls.Add(loginBtn);
            formStack.Controls.Add(new Panel() { Height = 8, Dock = DockStyle.Top });
            formStack.Controls.Add(createBtn);

            // Put cards in grid
            grid.Controls.Add(heroCard, 0, 0);
            grid.Controls.Add(loginCard, 2, 0);
            loginCard.Controls.Add(formStack);

            // focus and tab order
            userTb.TabIndex = 0; passTb.TabIndex = 1; loginBtn.TabIndex = 2; createBtn.TabIndex = 3;
            userTb.Focus();
        }

        private void ShowDashboard()
        {
            ClearScreen();
            var shell = CardPanel();
            shell.Padding = new Padding(24, 24, 24, 24);
            Controls.Add(shell);

            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 10
            };
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
            for (int i = 0; i < 6; i++) stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var heading = H1($"👋 Welcome, {currentUser}");
            var subtitle = SubtleText("Choose an action below. Most common tasks are at the top.");

            stack.Controls.Add(heading);
            stack.Controls.Add(subtitle);

            // primary actions first
            stack.Controls.Add(DashboardButton("Deposit", Deposit, primary: true));
            stack.Controls.Add(DashboardButton("Withdraw", Withdraw));
            stack.Controls.Add(DashboardButton("Transfer Money", Transfer));
            stack.Controls.Add(DashboardButton("Check Balance", CheckBalance));
            stack.Controls.Add(DashboardButton("View Transactions", ViewTransactions));

            var logout = GhostButton("Logout");
            logout.BackColor = Color.Pink;
            logout.Click += (s, e) => { currentUser = null; ShowLoginScreen(); };
            stack.Controls.Add(new Panel() { Height = 10, Dock = DockStyle.Top });
            stack.Controls.Add(logout);

            logout.ForeColor = Color.FromArgb(220, 53, 69);           // red text
            logout.FlatStyle = FlatStyle.Flat;
            logout.FlatAppearance.BorderColor = Color.FromArgb(220, 53, 69);
            logout.FlatAppearance.BorderSize = 1;
            logout.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 245, 246); // light red hover
            logout.FlatAppearance.MouseDownBackColor = Color.FromArgb(255, 235, 238); // press

            shell.Controls.Add(stack);
        }

        private Control DashboardButton(string text, Action action, bool primary = false)
        {
            Button btn = primary ? PrimaryButton(text) : GhostButton(text);
            btn.Click += (s, e) => action();
            btn.AccessibleName = text + " button";
            btn.Margin = new Padding(0, 6, 0, 6);
            return btn;
        }

        private void Deposit()
        {
            string input = ShowInputDialog("Deposit", "Enter amount to deposit:");
            if (double.TryParse(input, out double amount) && amount > 0)
            {
                accounts[currentUser] = (accounts[currentUser].Password, accounts[currentUser].Balance + amount);
                SaveAccounts();
                LogTransaction(currentUser, "Deposit", amount, accounts[currentUser].Balance);
                MessageBox.Show($"Deposited {amount:N2}. New Balance: {accounts[currentUser].Balance:N2}");
            }
        }

        private void Withdraw()
        {
            string input = ShowInputDialog("Withdraw", "Enter amount to withdraw:");
            if (double.TryParse(input, out double amount) && amount > 0)
            {
                double fee = amount <= 500 ? 10 : (amount <= 2000 ? 20 : 50);
                double total = amount + fee;

                if (accounts[currentUser].Balance >= total)
                {
                    accounts[currentUser] = (accounts[currentUser].Password, accounts[currentUser].Balance - total);
                    SaveAccounts();
                    LogTransaction(currentUser, "Withdraw", amount, accounts[currentUser].Balance, fee);
                    MessageBox.Show($"Withdrew {amount:N2} (Fee: {fee:N2}). New Balance: {accounts[currentUser].Balance:N2}");
                }
                else
                {
                    MessageBox.Show("Insufficient balance!");
                }
            }
        }

        private void Transfer()
        {
            string receiver = ShowInputDialog("Transfer", "Enter receiver username:");
            if (string.IsNullOrWhiteSpace(receiver) || !accounts.ContainsKey(receiver))
            {
                MessageBox.Show("Receiver not found!");
                return;
            }

            string input = ShowInputDialog("Transfer", "Enter amount to transfer:");
            if (double.TryParse(input, out double amount) && amount > 0)
            {
                const double fee = 15;
                double total = amount + fee;

                if (accounts[currentUser].Balance >= total)
                {
                    accounts[currentUser] = (accounts[currentUser].Password, accounts[currentUser].Balance - total);
                    accounts[receiver] = (accounts[receiver].Password, accounts[receiver].Balance + amount);

                    SaveAccounts();
                    LogTransaction(currentUser, "Transfer Sent", amount, accounts[currentUser].Balance, fee, receiver);
                    LogTransaction(receiver, "Transfer Received", amount, accounts[receiver].Balance, 0, currentUser);

                    MessageBox.Show($"Transferred {amount:N2} to {receiver} (Fee: {fee:N2}). New Balance: {accounts[currentUser].Balance:N2}");
                }
                else
                {
                    MessageBox.Show("Insufficient balance!");
                }
            }
        }

        private void CheckBalance()
        {
            MessageBox.Show($"Your balance: {accounts[currentUser].Balance:N2}");
        }

        private void ViewTransactions()
        {
            if (!File.Exists(TransactionsFile))
            {
                MessageBox.Show("No transactions found.");
                return;
            }

            string[] lines = File.ReadAllLines(TransactionsFile);
            string history = string.Join(Environment.NewLine, lines.Where(line =>
            {
                var parts = line.Split(',');
                return parts.Length > 1 && parts[1].Trim() == currentUser;
            }));

            var historyForm = new Form
            {
                Text = "Transaction History",
                Width = 720,
                Height = 520,
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Theme.Surface,
                Font = new Font(Theme.FontFamily, 10f)
            };
            var card = CardPanel();
            card.Padding = new Padding(20);

            var title = H1("Transaction History");
            var box = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                Dock = DockStyle.Fill,
                ScrollBars = ScrollBars.Vertical,
                Text = string.IsNullOrWhiteSpace(history) ? "No transactions yet." : history,
                BackColor = Color.White
            };

            var stack = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3 };
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            stack.Controls.Add(title);
            stack.Controls.Add(new Panel() { Height = 1, Dock = DockStyle.Top });
            stack.Controls.Add(box);

            card.Controls.Add(stack);
            historyForm.Controls.Add(card);
            historyForm.ShowDialog(this);
        }

        // Modern input prompt (styled)
        private string ShowInputDialog(string title, string prompt)
        {
            var dlg = new Form
            {
                Width = 420,
                Height = 200,
                Text = title,
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Theme.Surface,
                Font = new Font(Theme.FontFamily, 10f)
            };

            var card = CardPanel();
            card.Padding = new Padding(18);

            var label = new Label { Text = prompt, AutoSize = true, ForeColor = Theme.Text, Font = new Font(new FontFamily(Theme.FontFamily), 10f, FontStyle.Bold) };
            var input = ModernTextBox();
            var ok = PrimaryButton("OK");
            ok.AutoSize = true;                    // let it size to content
            ok.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ok.Padding = new Padding(12, 6, 12, 6); // width/height control (smaller)
            ok.Margin = new Padding(8, 0, 0, 0);
            ok.Anchor = AnchorStyles.Right;

            ok.Click += (s, e) => dlg.DialogResult = DialogResult.OK;

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4 };
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
            grid.Controls.Add(label);
            grid.Controls.Add(new Panel() { Height = 1, Dock = DockStyle.Top });
            grid.Controls.Add(input);
            grid.Controls.Add(ok);

            card.Controls.Add(grid);
            dlg.Controls.Add(card);
            dlg.AcceptButton = ok;

            return dlg.ShowDialog(this) == DialogResult.OK ? input.Text : "";
        }
        // Rounded rectangle path
        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            var gp = new GraphicsPath();
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        // Attach a normal (soft) drop shadow drawn on the parent, under the panel
        private static void AddDropShadow(Panel child, int cornerRadius, int yOffset, int blur, int maxAlpha /*0-255*/)
        {
            if (child.Parent == null) return;

            // keep parent repainted when panel moves/resizes/visibility changes
            EventHandler invalidate = delegate (object s, EventArgs e) { if (child.Parent != null) child.Parent.Invalidate(); };
            child.Move += invalidate;
            child.SizeChanged += invalidate;
            child.VisibleChanged += invalidate;

            // draw the shadow on the parent surface
            child.Parent.Paint += delegate (object s, PaintEventArgs e)
            {
                if (!child.Visible) return;

                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                // base rect (same size as panel) shifted down for shadow
                Rectangle baseRect = new Rectangle(child.Left, child.Top + yOffset, child.Width, child.Height);

                // simple soft shadow by stacking expanded translucent rounded rects
                int layers = blur;                 // e.g., 20–28 feels natural
                for (int i = layers; i >= 1; i--)
                {
                    // outward growth per layer
                    int inflate = i;

                    // fade alpha toward the outside
                    float t = (float)i / (layers + 1);      // 1..0
                    int a = (int)(maxAlpha * (1f - t));     // center strongest, edges weaker

                    Rectangle r = Rectangle.Inflate(baseRect, inflate, inflate);
                    using (var path = RoundedRect(r, cornerRadius + inflate))
                    using (var br = new SolidBrush(Color.FromArgb(a, 0, 0, 0)))
                    {
                        g.FillPath(br, path);
                    }
                }
            };
        }
    }
}
