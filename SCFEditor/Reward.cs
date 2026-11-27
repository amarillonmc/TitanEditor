using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace TitanEditor
{
    public partial class Reward : Form
    {
        bool ReloadAccount = false;
        public Reward()
        {
            InitializeComponent();
        }

        private void Reward_Load(object sender, EventArgs e)
        {
            equipEditor1.LoadData();
        }

        private void addReward_Click(object sender, EventArgs e)
        {
            string result = SaveReward();
            MessageBox.Show(result, "Titan Editor");
        }

        internal string SaveReward()
        {
            string account = comboAccount.Text, name = comboChar.Text;
            if (account.Length == 0 || name.Length == 0)
                throw new ArgumentException("Select an account and its character.");
            int zen, vip;
            short days = 0;
            if (!int.TryParse(Zen.Text, out zen) || zen < 0 || !int.TryParse(VIPMoney.Text, out vip) || vip < 0 ||
                (itemcheckBox.Checked && (!short.TryParse(Days.Text, out days) || days < 0)))
                throw new ArgumentException("Enter non-negative amounts and item duration.");

            EquipItem item = itemcheckBox.Checked ? equipEditor1.EditItem : null;
            if (itemcheckBox.Checked && item == null) throw new ArgumentException("Select an item first.");
            int itemId = -1, excellent = 0;
            if (item != null)
            {
                equipEditor1.updateData(item);
                byte option = item.getCodes()[7];
                itemId = item.Type * 512 + EquipItem.getItemCode(item.CodeType);
                excellent = option & 0x3F;
            }

            string memo = "     " + (item == null ? "" : string.Format(ini.Mail1, item.Name)) +
                (zen == 0 ? "" : string.Format(ini.Mail2, zen)) + (vip == 0 ? "" : string.Format(ini.Mail3, vip)) + ini.Mail4;
            byte[] body = Encoding.Default.GetBytes(memo);
            if (body.Length > 1000) throw new ArgumentException("Reward mail exceeds 1000 bytes.");
            string result = "Reward added.";
            DBLite.dbMu.ExecuteTransaction(db =>
            {
                db.Read("SELECT cLevel FROM `Character` WHERE AccountID=? AND Name=? FOR UPDATE", account, name);
                if (!db.Fetch()) throw new InvalidOperationException("Character does not belong to this account.");
                int level = db.GetAsInteger("cLevel");
                db.Close();
                db.ExecuteRequired("INSERT INTO Titan_Rewards (AccountID,Name,Zen,VIPMoney,Num,Lvl,Opt,Luck,Skill,Dur,Excellent," +
                    "Ancient,JOH,Sock1,Sock2,Sock3,Sock4,Sock5,Days) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                    account, name, zen, vip, itemId, item == null ? 0 : item.Level, item == null ? 0 : item.Ext,
                    item != null && item.XY ? 1 : 0, item != null && item.JN ? 1 : 0,
                    item == null ? 0 : item.Durability, excellent, item == null ? 0 : item.Set, item == null ? 0 : item.Harmony,
                    item == null ? 0 : item.Socket1, item == null ? 0 : item.Socket2, item == null ? 0 : item.Socket3,
                    item == null ? 0 : item.Socket4, item == null ? 0 : item.Socket5, (int)days);
                // Preserve TT_WriteMemoMail's level, mailbox and 50-letter limits.
                db.Read("SELECT GUID,MemoCount,MemoTotal FROM T_FriendMain WHERE Name=? FOR UPDATE", name);
                if (!db.Fetch() || level < 6 || db.GetAsInteger("MemoTotal") >= 50)
                {
                    db.Close();
                    result = "Reward added. The character cannot receive reward mail yet or its mailbox is full.";
                    return;
                }
                int guid = db.GetAsInteger("GUID"), next = db.GetAsInteger("MemoCount") + 1;
                db.Close();
                db.ExecuteRequired("UPDATE T_FriendMain SET MemoCount=?, MemoTotal=COALESCE(MemoTotal,0)+1 WHERE GUID=?", next, guid);
                db.ExecuteRequired("INSERT INTO T_FriendMail (MemoIndex,GUID,FriendName,wDate,Subject,Memo,bRead,Dir,Act) " +
                    "VALUES (?,?,?,NOW(),?,?,0,143,27)", next, guid, ini.MailSender, ini.MailSubject, body);
            });
            return result;
        }

        public void Account_Reload()
        {
            ReloadAccount = true;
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

        private void account_Rld_Click(object sender, EventArgs e)
        {
            Account_Reload();
        }

        private void comboAccount_SelectedIndexChanged(object sender, EventArgs e)
        {
            Character_Reload();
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
                    comboAccount.Text = Extra.FindResult.AccountID;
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
                    if (!found)
                        comboAccount.Items.Add(Extra.FindResult.AccountID);
                    comboAccount.Text = Extra.FindResult.AccountID;
                }
            }
        }

        private void itemcheckBox_CheckedChanged(object sender, EventArgs e)
        {
            groupBox1.Enabled = itemcheckBox.Checked;
        }

        private void charFind_Click(object sender, EventArgs e)
        {
            Find formFind = new Find();
            formFind.isAccount = false;
            if (formFind.ShowDialog() == DialogResult.OK)
            {
                comboAccount.Text = Extra.FindResult.AccountID;
                comboChar.Text = Extra.FindResult.Character;
            }
        }
    }
}
