using System;
using System.Windows.Forms;

namespace TitanEditor.Account
{
    public partial class VIP : Form
    {
        private const string DaysRemaining = "GREATEST(0, SCFVipDays - COALESCE(DATEDIFF(CURDATE(),out__days),0))";
        private string loadedAccount;
        private int loadedDays, loadedMoney, loadedWarehouses;
        public VIP() { InitializeComponent(); }

        private void vipmoneyBtn_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = !char.IsControl(e.KeyChar) && (e.KeyChar < '0' || e.KeyChar > '9');
        }

        private void vipdaysBtn_KeyPress(object sender, KeyPressEventArgs e)
        {
            vipmoneyBtn_KeyPress(sender, e);
        }

        private void account_Rld_Click(object sender, EventArgs e)
        {
            comboAccount.Items.Clear();
            var db = DBLite.dbMe;
            try
            {
                db.Read("SELECT memb___id FROM MEMB_INFO WHERE " + DaysRemaining +
                        (normalRBtn.Checked ? " = 0" : " > 0") + " ORDER BY memb___id");
                while (db.Fetch()) comboAccount.Items.Add(db.GetAsString("memb___id"));
            }
            finally { db.Close(); }
        }

        private void comboAccount_SelectedIndexChanged(object sender, EventArgs e) { SearchData(); }

        private void normalRBtn_CheckedChanged(object sender, EventArgs e)
        {
            comboAccount.Items.Clear();
            comboAccount.Text = "";
            loadedAccount = null;
            vipmoneyTxt.Text = vipdaysTxt.Text = wareTxt.Text = "0";
        }

        private void vipRBtn_CheckedChanged(object sender, EventArgs e) { normalRBtn_CheckedChanged(sender, e); }

        private void SearchData()
        {
            vipmoneyTxt.Text = vipdaysTxt.Text = wareTxt.Text = "0";
            loadedAccount = null;
            if (comboAccount.Text.Length == 0) return;

            var db = DBLite.dbMe;
            try
            {
                db.Read("SELECT " + DaysRemaining + " AS RemainingDays,SCFVipMoney,SCFWareVipCount " +
                        "FROM MEMB_INFO WHERE memb___id=?", comboAccount.Text);
                if (!db.Fetch()) return;
                loadedAccount = comboAccount.Text;
                loadedDays = db.GetAsInteger("RemainingDays");
                loadedMoney = db.GetAsInteger("SCFVipMoney");
                loadedWarehouses = db.GetAsInteger("SCFWareVipCount");
                vipdaysTxt.Text = loadedDays.ToString();
                vipmoneyTxt.Text = loadedMoney.ToString();
                wareTxt.Text = loadedWarehouses.ToString();
            }
            finally { db.Close(); }
        }

        private void button_Save_Click(object sender, EventArgs e)
        {
            SaveChanges();
            MessageBox.Show("Account updated.", "Titan Editor");
        }

        internal void SaveChanges()
        {
            int days, money, warehouses;
            if (loadedAccount == null || loadedAccount != comboAccount.Text || !int.TryParse(vipdaysTxt.Text, out days) || days < 0 ||
                !int.TryParse(vipmoneyTxt.Text, out money) || money < 0 ||
                !int.TryParse(wareTxt.Text, out warehouses) || warehouses < 0)
                throw new ArgumentException("Select an account and enter non-negative numbers.");

            string account = comboAccount.Text;
            Extra.EditOffline(account, db =>
            {
                string where = " WHERE memb___id=? AND SCFVipMoney=? AND SCFWareVipCount=? AND " + DaysRemaining + "=?";
                int matched = days == loadedDays
                    ? db.ExecuteRequired("UPDATE MEMB_INFO SET SCFWareVipCount=?,SCFVipMoney=?" + where,
                        warehouses,money,account,loadedMoney,loadedWarehouses,loadedDays)
                    : db.ExecuteRequired("UPDATE MEMB_INFO SET SCFWareVipCount=?,SCFVipMoney=?,SCFVipDays=?,SCFIsVip=?,out__days=NOW()" + where,
                        warehouses,money,days,days > 0 ? 1 : 0,account,loadedMoney,loadedWarehouses,loadedDays);
                if (matched != 1) throw new InvalidOperationException("VIP values changed. Reload the account before saving.");
            });

            if ((normalRBtn.Checked && days > 0) || (vipRBtn.Checked && days == 0))
                comboAccount.Items.Remove(account);
            SearchData();
        }

        private void accountFind_Click(object sender, EventArgs e)
        {
            using (var find = new Find { isAccount = true })
            {
                if (find.ShowDialog() != DialogResult.OK) return;
                comboAccount.Text = Extra.FindResult.AccountID;
                SearchData();
            }
        }
    }
}
