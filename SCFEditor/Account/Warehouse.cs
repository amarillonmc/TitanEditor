using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace TitanEditor.Account
{
    public partial class Warehouse : Form
    {
        public string AccountName;
        private class Vault
        {
            internal int Number;
            internal byte[] Items;
            internal int Money;
            internal bool Extended;
            public override string ToString() { return Number.ToString(); }
        }
        private byte[] displayed;
        private string initialMain, initialExtension;

        public Warehouse() { InitializeComponent(); }

        private void ReadVaults(bool extended)
        {
            DBLite db = DBLite.dbMu;
            try
            {
                string sql = extended ? "SELECT SCFExtWare AS VaultNum,Items,Money FROM ExtendedWarehouse WHERE AccountID=? ORDER BY SCFExtWare"
                    : "SELECT 0 AS VaultNum,Items,Money FROM warehouse WHERE AccountID=?";
                db.Read(sql,AccountName);
                while (db.Fetch())
                    comboVault.Items.Add(new Vault { Number=db.GetAsInteger("VaultNum"), Items=db.GetAsBinary("Items"),
                        Money=db.GetAsInteger("Money"), Extended=extended });
            }
            finally { db.Close(); }
        }

        private void Warehouse_Load(object sender, EventArgs e)
        {
            Text = AccountName + " Warehouse";
            equipPanel1.setSize(8, 15);
            equipPanel1.Editor = equipEditor1;
            equipPanel2.setSize(8, 15);
            equipPanel2.Editor = equipEditor1;
            equipEditor1.LoadData();
            ReadVaults(false);
            ReadVaults(true);
            if (comboVault.Items.Count > 0) comboVault.SelectedIndex = 0;
            else
            {
                MessageBox.Show("Open the warehouse in game first.", "Titan Editor");
                Close();
            }
        }

        private void button2_Click(object sender, EventArgs e) { Close(); }

        private void SaveWarehouse()
        {
            Vault vault = comboVault.SelectedItem as Vault;
            if (vault == null || displayed == null) throw new InvalidOperationException("Select a loaded warehouse before saving.");
            int money;
            if (!Int32.TryParse(tbox_zen.Text, out money) || money < 0)
                throw new ArgumentException("Enter a non-negative warehouse Zen amount.");
            byte[] result = (byte[])displayed.Clone();
            EquipItem.CopyChangedSlots(result,0,initialMain,equipPanel1.getEquipCodes());
            if (equipPanel2.Enabled)
                EquipItem.CopyChangedSlots(result,120,initialExtension,equipPanel2.getEquipCodes());
            // Keep a never-used warehouse NULL when only its Zen changes.
            object items = vault.Items == null && initialMain == equipPanel1.getEquipCodes() && initialExtension == equipPanel2.getEquipCodes()
                ? (object)DBNull.Value : result;
            Extra.EditOffline(AccountName, delegate(DBLite db)
            {
                string sql = vault.Extended ? "UPDATE ExtendedWarehouse SET Items=?,Money=? WHERE AccountID=? AND Items <=> ? AND COALESCE(Money,0)=? AND SCFExtWare=?"
                    : "UPDATE warehouse SET Items=?,Money=? WHERE AccountID=? AND Items <=> ? AND COALESCE(Money,0)=?";
                List<object> values = new List<object> { items,money,AccountName,vault.Items,vault.Money };
                if (vault.Extended) values.Add(vault.Number);
                if (db.ExecuteRequired(sql,values.ToArray()) != 1)
                    throw new InvalidOperationException("The warehouse has changed. Reopen it before saving.");
            });
        }

        private void button1_Click(object sender, EventArgs e)
        {
            SaveWarehouse();
            MessageBox.Show("Warehouse Edited", "Titan Editor", MessageBoxButtons.OK);
            Close();
        }

        private void comboVault_SelectedIndexChanged(object sender, EventArgs e)
        {
            Vault vault = comboVault.SelectedItem as Vault;
            displayed = null;
            if (vault == null) return;
            byte[] bytes = vault.Items ?? EquipItem.EmptySlots(240);
            if (bytes.Length != 1920 && bytes.Length != 3840)
                throw new InvalidOperationException("Unsupported warehouse slot layout.");
            equipPanel1.clearData();
            equipPanel2.clearData();
            equipPanel1.loadItemsByCodes(bytes,0,1920);
            equipPanel2.Enabled = bytes.Length == 3840;
            if (equipPanel2.Enabled) equipPanel2.loadItemsByCodes(bytes,1920,1920);
            tbox_zen.Text = vault.Money.ToString();
            initialMain=equipPanel1.getEquipCodes();
            initialExtension=equipPanel2.getEquipCodes();
            displayed=bytes;
        }
    }
}
