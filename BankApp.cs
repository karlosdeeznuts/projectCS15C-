using System;
using System.Collections.Generic;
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

        public BankApp()
        {
           
            LoadAccounts();
            ShowLoginScreen();
        }

        // ---------------- File Helpers ----------------
        private void LoadAccounts()
        {
            accounts = new Dictionary<string, (string, double)>();
            if (File.Exists(AccountsFile))
            {
                foreach (var line in File.ReadAllLines(AccountsFile))
                {
                    var parts = line.Split(',');
                    if (parts.Length == 3)
                    {
                        string username = parts[0];
                        string password = parts[1];
                        double balance = double.Parse(parts[2]);
                        accounts[username] = (password, balance);
                    }
                }
            }
        }

        private void SaveAccounts()
        {
            var lines = accounts.Select(a => $"{a.Key},{a.Value.Password},{a.Value.Balance}");
            File.WriteAllLines(AccountsFile, lines);
        }

        private void LogTransaction(string username, string action, double amount, double balance, double fee = 0, string receiver = null)
        {
            string line;
            if (!string.IsNullOrEmpty(receiver))
                line = $"{DateTime.Now}, {username}, {action} -> {receiver}, {amount}, Fee: {fee}, Balance: {balance}";
            else
                line = $"{DateTime.Now}, {username}, {action}, {amount}, Fee: {fee}, Balance: {balance}";

            File.AppendAllText(TransactionsFile, line + Environment.NewLine);
        }

        // ---------------- GUI Screens ----------------
        private void ClearScreen()
        {
            Controls.Clear();
        }

        private void ShowLoginScreen()
        {
            ClearScreen();

            Label title = new Label { Text = "💳 Modern Banking System", Font = new System.Drawing.Font("Arial", 16, System.Drawing.FontStyle.Bold), AutoSize = true, Top = 30, Left = 100 };
            Controls.Add(title);

            Label userLabel = new Label { Text = "Username:", Top = 100, Left = 50 };
            TextBox usernameBox = new TextBox { Top = 120, Left = 50, Width = 200 };
            Controls.Add(userLabel);
            Controls.Add(usernameBox);

            Label passLabel = new Label { Text = "Password:", Top = 160, Left = 50 };
            TextBox passwordBox = new TextBox { Top = 180, Left = 50, Width = 200, PasswordChar = '*' };
            Controls.Add(passLabel);
            Controls.Add(passwordBox);

            Button loginBtn = new Button { Text = "Login", Top = 220, Left = 50, Width = 200 };
            loginBtn.Click += (s, e) =>
            {
                string user = usernameBox.Text.Trim();
                string pass = passwordBox.Text.Trim();
                if (accounts.ContainsKey(user) && accounts[user].Password == pass)
                {
                    currentUser = user;
                    ShowDashboard();
                }
                else
                {
                    MessageBox.Show("Invalid username or password");
                }
            };
            Controls.Add(loginBtn);

            Button createBtn = new Button { Text = "Create Account", Top = 260, Left = 50, Width = 200 };
            createBtn.Click += (s, e) =>
            {
              string user = ShowInputDialog("Create Account", "Enter username:");

                if (string.IsNullOrEmpty(user)) return;
                if (accounts.ContainsKey(user))
                {
                    MessageBox.Show("Account already exists!");
                    return;
                }

                string pass = ShowInputDialog("Set password:", "Create Account");
                if (string.IsNullOrEmpty(pass)) return;

                accounts[user] = (pass, 0.0);
                SaveAccounts();
                MessageBox.Show($"Account created for {user}");
            };
            Controls.Add(createBtn);
        }

        private void ShowDashboard()
        {
            ClearScreen();

            Label welcome = new Label { Text = $"👋 Welcome, {currentUser}", Font = new System.Drawing.Font("Arial", 14, System.Drawing.FontStyle.Bold), AutoSize = true, Top = 30, Left = 100 };
            Controls.Add(welcome);

            int top = 80;
            AddDashboardButton("Deposit", top, Deposit);
            AddDashboardButton("Withdraw", top + 40, Withdraw);
            AddDashboardButton("Transfer Money", top + 80, Transfer);
            AddDashboardButton("Check Balance", top + 120, CheckBalance);
            AddDashboardButton("View Transactions", top + 160, ViewTransactions);

            Button logoutBtn = new Button { Text = "Logout", Top = top + 220, Left = 100, Width = 200 };
            logoutBtn.Click += (s, e) =>
            {
                currentUser = null;
                ShowLoginScreen();
            };
            Controls.Add(logoutBtn);
        }

        private void AddDashboardButton(string text, int top, Action action)
        {
            Button btn = new Button { Text = text, Top = top, Left = 100, Width = 200 };
            btn.Click += (s, e) => action();
            Controls.Add(btn);
        }

        // ---------------- Actions ----------------
        private void Deposit()
        {
            string input = ShowInputDialog("Enter amount to deposit:", "Deposit");
            if (double.TryParse(input, out double amount) && amount > 0)
            {
                accounts[currentUser] = (accounts[currentUser].Password, accounts[currentUser].Balance + amount);
                SaveAccounts();
                LogTransaction(currentUser, "Deposit", amount, accounts[currentUser].Balance);
                MessageBox.Show($"Deposited {amount}. New Balance: {accounts[currentUser].Balance}");
            }
        }

        private void Withdraw()
        {
            string input = ShowInputDialog("Enter amount to withdraw:", "Withdraw");
            if (double.TryParse(input, out double amount) && amount > 0)
            {
                double fee = amount <= 500 ? 10 : (amount <= 2000 ? 20 : 50);
                double total = amount + fee;

                if (accounts[currentUser].Balance >= total)
                {
                    accounts[currentUser] = (accounts[currentUser].Password, accounts[currentUser].Balance - total);
                    SaveAccounts();
                    LogTransaction(currentUser, "Withdraw", amount, accounts[currentUser].Balance, fee);
                    MessageBox.Show($"Withdrew {amount} (Fee: {fee}). New Balance: {accounts[currentUser].Balance}");
                }
                else
                {
                    MessageBox.Show("Insufficient balance!");
                }
            }
        }

        private void Transfer()
        {
            string receiver = ShowInputDialog("Enter receiver username:", "Transfer");
            if (string.IsNullOrEmpty(receiver) || !accounts.ContainsKey(receiver))
            {
                MessageBox.Show("Receiver not found!");
                return;
            }

            string input = ShowInputDialog("Enter amount to transfer:", "Transfer");
            if (double.TryParse(input, out double amount) && amount > 0)
            {
                double fee = 15;
                double total = amount + fee;

                if (accounts[currentUser].Balance >= total)
                {
                    accounts[currentUser] = (accounts[currentUser].Password, accounts[currentUser].Balance - total);
                    accounts[receiver] = (accounts[receiver].Password, accounts[receiver].Balance + amount);

                    SaveAccounts();
                    LogTransaction(currentUser, "Transfer Sent", amount, accounts[currentUser].Balance, fee, receiver);
                    LogTransaction(receiver, "Transfer Received", amount, accounts[receiver].Balance, 0, currentUser);

                    MessageBox.Show($"Transferred {amount} to {receiver} (Fee: {fee}). New Balance: {accounts[currentUser].Balance}");
                }
                else
                {
                    MessageBox.Show("Insufficient balance!");
                }
            }
        }

        private void CheckBalance()
        {
            MessageBox.Show($"Your balance: {accounts[currentUser].Balance}");
        }

        private void ViewTransactions()
        {
            if (!File.Exists(TransactionsFile))
            {
                MessageBox.Show("No transactions found.");
                return;
            }

            string[] lines = File.ReadAllLines(TransactionsFile);
            string history = string.Join(Environment.NewLine, lines.Where(line => line.Split(',')[1].Trim() == currentUser));

            Form historyForm = new Form { Text = "Transaction History", Width = 500, Height = 400 };
            TextBox box = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, Text = history };
            historyForm.Controls.Add(box);
            historyForm.ShowDialog();
        }private string ShowInputDialog(string title, string prompt)
{
    Form promptForm = new Form()
    {
        Width = 400,
        Height = 150,
        Text = title
    };

    Label textLabel = new Label() { Left = 20, Top = 20, Text = prompt, AutoSize = true };
    TextBox inputBox = new TextBox() { Left = 20, Top = 50, Width = 340 };
    Button okButton = new Button() { Text = "OK", Left = 280, Width = 80, Top = 80, DialogResult = DialogResult.OK };

    promptForm.Controls.Add(textLabel);
    promptForm.Controls.Add(inputBox);
    promptForm.Controls.Add(okButton);

    promptForm.AcceptButton = okButton;

    return promptForm.ShowDialog() == DialogResult.OK ? inputBox.Text : "";
}

    }
}
