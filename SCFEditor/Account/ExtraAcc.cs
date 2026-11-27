using System;
using System.Windows.Forms;

namespace TitanEditor.Account
{
    public partial class ExtraAcc : Form
    {
        public string name;
        private readonly int[] original = new int[5];

        public ExtraAcc() { InitializeComponent(); }

        private void button_Ok_Click(object sender, EventArgs e)
        {
            int lucky, coin, points, goblin;
            byte warehouses;
            if (!int.TryParse(tbox_LuckyCoins.Text, out lucky) || lucky < 0 ||
                !byte.TryParse(tbox_ExtWare.Text, out warehouses) ||
                !int.TryParse(tbox_WCoins.Text, out coin) || coin < 0 ||
                !int.TryParse(tbox_WCoinsP.Text, out points) || points < 0 ||
                !int.TryParse(tbox_GoblinCoins.Text, out goblin) || goblin < 0)
                throw new ArgumentException("Enter non-negative coin amounts and 0 to 255 warehouse expansions.");

            Extra.EditOffline(name, db =>
            {
                if (db.ExecuteRequired("UPDATE MEMB_INFO SET SCFLuckyCoins=?,SCFExtWarehouse=?,WCoin=?,WCoinP=?,GoblinCoin=? " +
                    "WHERE memb___id=? AND SCFLuckyCoins=? AND SCFExtWarehouse=? AND WCoin=? AND WCoinP=? AND GoblinCoin=?",
                    lucky, (int)warehouses, coin, points, goblin, name, original[0], original[1], original[2], original[3], original[4]) != 1)
                    throw new InvalidOperationException("Account balances changed. Reopen this account before saving.");
            });
            DialogResult = DialogResult.OK;
            Close();
        }

        private void Extra_Load(object sender, EventArgs e)
        {
            var db = DBLite.dbMe;
            try
            {
                db.Read("SELECT SCFLuckyCoins,SCFExtWarehouse,WCoin,WCoinP,GoblinCoin FROM MEMB_INFO WHERE memb___id=?", name);
                if (!db.Fetch()) throw new InvalidOperationException("Account not found.");
                string[] columns = { "SCFLuckyCoins", "SCFExtWarehouse", "WCoin", "WCoinP", "GoblinCoin" };
                TextBox[] inputs = { tbox_LuckyCoins, tbox_ExtWare, tbox_WCoins, tbox_WCoinsP, tbox_GoblinCoins };
                for (int i = 0; i < inputs.Length; i++)
                {
                    original[i] = db.GetAsInteger(columns[i]);
                    inputs[i].Text = original[i].ToString();
                }
            }
            finally { db.Close(); }
        }

        private void button_Cancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void tbox_LuckyCoins_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = !char.IsControl(e.KeyChar) && (e.KeyChar < '0' || e.KeyChar > '9');
        }
        private void tbox_ExtWare_KeyPress(object sender, KeyPressEventArgs e) { tbox_LuckyCoins_KeyPress(sender, e); }
        private void tbox_WCoins_KeyPress(object sender, KeyPressEventArgs e) { tbox_LuckyCoins_KeyPress(sender, e); }
        private void tbox_WCoinsP_KeyPress(object sender, KeyPressEventArgs e) { tbox_LuckyCoins_KeyPress(sender, e); }
        private void tbox_GoblinCoins_KeyPress(object sender, KeyPressEventArgs e) { tbox_LuckyCoins_KeyPress(sender, e); }
    }
}
