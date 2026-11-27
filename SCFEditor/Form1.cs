using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace TitanEditor
{
    public partial class Form1 : Form
    {

        private bool ReloadAccount = true;

        public Form1()
        {
            InitializeComponent();
        }

        public void Account_Reload()
        {
            comboChar.Text = "";
            comboChar.Items.Clear();
            comboAccount.Text = "";
            comboAccount.Items.Clear();
            DBLite.dbMe.Read("SELECT memb___id FROM MEMB_INFO ORDER BY memb___id");
            while (DBLite.dbMe.Fetch())
            {
                comboAccount.Items.Add(DBLite.dbMe.GetAsString("memb___id"));
            }
            DBLite.dbMe.Close();
        }

        public void Character_Reload()
        {
            comboChar.Text = "";
            comboChar.Items.Clear();
            if (comboAccount.SelectedItem != null)
            {
                DBLite.dbMu.Read("SELECT Name FROM `Character` WHERE AccountID=? ORDER BY Name", comboAccount.Text);
                while (DBLite.dbMu.Fetch())
                {
                    comboChar.Items.Add(DBLite.dbMu.GetAsString("Name"));
                }
                DBLite.dbMu.Close();
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            string Path = System.IO.Path.Combine(Application.StartupPath, "Config.ini");
            string driver = ini.ReadString("MySQL", "Driver", "MySQL ODBC 8.0 Unicode Driver", Path);
            string host = ini.ReadString("MySQL", "Host", "127.0.0.1", Path);
            int port = ini.ReadInt("MySQL", "Port", "33307", Path);
            string database = ini.ReadString("MySQL", "Database", "tt_s6", Path);
            string user = ini.ReadString("MySQL", "User", "tt_link", Path);
            string password = Environment.GetEnvironmentVariable("TT_MYSQL_PASSWORD");
            ini.ResetField = ini.ReadString("Common", "ResetField", "Resets", Path);
            if (!Regex.IsMatch(ini.ResetField, @"\A[A-Za-z_][A-Za-z0-9_]*\z"))
            {
                MessageBox.Show("Invalid ResetField setting in Config.ini.", "Titan Editor");
                Close();
                return;
            }
            ReloadAccount = ini.ReadInt("Common", "ReloadAccounts", "1", Path) != 0;

            ini.MailSender = ini.ReadString("MuMail", "Sender", "", Path);
            ini.MailSubject = ini.ReadString("MuMail", "Subject", "", Path);
            ini.Mail1 = ini.ReadString("MuMail", "Mail1", "", Path);
            ini.Mail2 = ini.ReadString("MuMail", "Mail2", "", Path);
            ini.Mail3 = ini.ReadString("MuMail", "Mail3", "", Path);
            ini.Mail4 = ini.ReadString("MuMail", "Mail4", "", Path);

            DBLite.dbMu = new DBLite();
            DBLite.dbMe = DBLite.dbMu;
            if (!DBLite.dbMu.ConnectMySql(driver, host, port, database, user, password))
            {
                MessageBox.Show("Could not connect to MySQL: " + DBLite.dbMu.ExError, "Titan Editor");
                Close();
                return;
            }
            DBLite.mdb = new DBLite(System.IO.Path.Combine(Application.StartupPath, "TitanEditor.mdb"), "");
            if (!DBLite.mdb.Connect())
            {
                MessageBox.Show("Could not open TitanEditor.mdb: " + DBLite.mdb.ExError, "Titan Editor");
                Close();
                return;
            }
            if (ReloadAccount) Account_Reload();
            this.Focus();
        }

        private void account_Rld_Click(object sender, EventArgs e)
        {
            Account_Reload();
        }

        private void account_Del_Click(object sender, EventArgs e)
        {
            if (comboAccount.Text != "")
            {
                if (comboAccount.SelectedItem != null)
                {
                    if (MessageBox.Show("Do you want to remove the account " + comboAccount.Text + "?", "Titan Editor", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        Extra.DeleteAccount(comboAccount.Text);
                        comboAccount.Items.Remove(comboAccount.SelectedItem);
                        comboAccount.Text = "";
                    }
                }                
            }
        }

        private void comboAccount_SelectedIndexChanged(object sender, EventArgs e)
        {
            Character_Reload();
        }

        private void charDel_Click(object sender, EventArgs e)
        {
            if (comboChar.Text != "")
            {
                if (comboChar.SelectedItem != null)
                {
                    if (MessageBox.Show("Do you want to remove the character " + comboChar.Text + "?", "Titan Editor", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        Extra.DeleteCharacter(comboAccount.Text, comboChar.Text);
                        comboChar.Items.Remove(comboChar.SelectedItem);
                        comboChar.Text = "";
                    }
                }                
            }
        }

        private void accountAdd_Click(object sender, EventArgs e)
        {
            Account.Account formAcc = new Account.Account();
            formAcc.name = null;
            if (formAcc.ShowDialog() == DialogResult.OK)
                if (ReloadAccount)
                    Account_Reload();
        }

        private void accountEdit_Click(object sender, EventArgs e)
        {
            if (comboAccount.SelectedItem != null)
            {
                Account.Account formAcc = new Account.Account();
                formAcc.name = comboAccount.Text;
                if (formAcc.ShowDialog() == DialogResult.OK)
                    if (ReloadAccount)
                        Account_Reload();
            }
        }

        private void charAdd_Click(object sender, EventArgs e)
        {
            if (comboAccount.SelectedItem != null)
            {
                if (comboChar.Items.Count < 5)
                {
                    Character.Add formAddChr = new Character.Add();
                    formAddChr.name = comboAccount.Text;
                    if (formAddChr.ShowDialog() == DialogResult.OK)
                        Character_Reload();
                }
            }
        }

        private void accountFind_Click(object sender, EventArgs e)
        {
            Find formFind = new Find();
            formFind.isAccount = true;
            if (formFind.ShowDialog() == DialogResult.OK)
            {
                comboChar.Text = "";
                comboChar.Items.Clear();
                if (ReloadAccount)
                    comboAccount.SelectedItem = Extra.FindResult.AccountID;
                else
                {
                    bool found = false;
                    for (int i = 0; i < comboAccount.Items.Count; i++)
                    {
                        if (comboAccount.Items[i].ToString() == Extra.FindResult.AccountID)
                        {
                            found = true;
                            break;
                        }
                    }
                    if(!found)
                        comboAccount.Items.Add(Extra.FindResult.AccountID);
                    comboAccount.SelectedItem = Extra.FindResult.AccountID;
                }
                Character_Reload();
            }
        }

        private void charFind_Click(object sender, EventArgs e)
        {
            Find formFind = new Find();
            formFind.isAccount = false;
            if (formFind.ShowDialog() == DialogResult.OK)
            {
                if (!comboAccount.Items.Contains(Extra.FindResult.AccountID))
                    comboAccount.Items.Add(Extra.FindResult.AccountID);
                comboAccount.SelectedItem = Extra.FindResult.AccountID;
                Character_Reload();
                comboChar.SelectedItem = Extra.FindResult.Character;
            }
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
            {
                notifyIcon1.Visible = true;
                Hide();
                ShowInTaskbar = false;
            }
        }

        private void notifyIcon1_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Show();
                WindowState = FormWindowState.Normal;
                ShowInTaskbar = true;
                notifyIcon1.Visible = false;
                Focus();
            }
            else if (e.Button == MouseButtons.Right)
            {
                notifyIcon1.Visible = false;
                Application.Exit();
            }
        }

        private void charEdit_Click(object sender, EventArgs e)
        {
            if (comboAccount.SelectedItem != null && comboChar.SelectedItem != null)
            {
                Character.Edit formEditChr = new Character.Edit();
                formEditChr.AccountName = comboAccount.Text;
                formEditChr.CharacterName = comboChar.Text;
                formEditChr.ShowDialog();
            }
        }

        private void accountWare_Click(object sender, EventArgs e)
        {
            if (comboAccount.SelectedItem != null)
            {
                Account.Warehouse formWare = new Account.Warehouse();
                formWare.AccountName = comboAccount.Text;
                formWare.ShowDialog();
            }
        }

        private void rewardsBtn_Click(object sender, EventArgs e)
        {
            Reward formFew = new Reward();
            if (formFew.ShowDialog() == DialogResult.OK)
            {
                comboAccount.Text = Extra.FindResult.AccountID;
                comboChar.Text = Extra.FindResult.Character;
            }
        }

        private void vipBtn_Click(object sender, EventArgs e)
        {
            Account.VIP formVIP = new Account.VIP();
            formVIP.ShowDialog();
        }

        private void extraAccBtn_Click(object sender, EventArgs e)
        {
            if (comboAccount.SelectedItem != null)
            {
                Account.ExtraAcc formExt = new Account.ExtraAcc();
                formExt.name = comboAccount.Text;
                formExt.ShowDialog();
            }
        }
    }
}
