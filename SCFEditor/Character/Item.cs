using System;
using System.Windows.Forms;

namespace TitanEditor.Character
{
    public partial class Item : Form
    {
        public string CharName;
        private string account;
        private byte[] original;
        private string[] initialPanels;
        private int[] offsets;

        public Item() { InitializeComponent(); }

        private string[] PanelCodes()
        {
            return new string[] { charPanel1.getEquipCodes(), equipPanel1.getEquipCodes(), equipPanel2.getEquipCodes(),
                equipPanel3.getEquipCodes(), equipPanel4.getEquipCodes() };
        }

        private void Item_Load(object sender, EventArgs e)
        {
            Text = CharName + " Inventory";
            charPanel1.Editor = equipEditor1;
            EquipPanel[] panels = { equipPanel1, equipPanel2, equipPanel3, equipPanel4 };
            for (int i = 0; i < panels.Length; i++)
            {
                panels[i].setSize(8, i == 0 ? 8 : 4);
                panels[i].Editor = equipEditor1;
            }
            equipEditor1.LoadData();
            DBLite db = DBLite.dbMu;
            try
            {
                db.Read("SELECT AccountID,Inventory FROM `Character` WHERE Name=?", CharName);
                if (!db.Fetch()) throw new InvalidOperationException("This character no longer exists.");
                account = db.GetAsString("AccountID");
                original = db.GetAsBinary("Inventory");
            }
            finally { db.Close(); }
            if (original == null || (original.Length != 3776 && original.Length != 1728))
                throw new InvalidOperationException("The inventory does not contain a supported 16-byte slot layout.");

            // 12 equipped slots, 64 pack slots, two visible 32-slot expansions and the player's shop.
            offsets = original.Length == 3776 ? new int[] { 0,12,76,108,204 } : new int[] { 0,12,-1,-1,76 };
            charPanel1.clearData();
            charPanel1.loadItemsByCodes(original, 0, CharPanel.EquipNum * EquipItem.ITEM_SIZE);
            for (int i = 0; i < panels.Length; i++)
            {
                panels[i].clearData();
                panels[i].Enabled = offsets[i+1] >= 0;
                if (panels[i].Enabled)
                    panels[i].loadItemsByCodes(original, offsets[i+1] * EquipItem.ITEM_SIZE, panels[i].XNum * panels[i].YNum * EquipItem.ITEM_SIZE);
            }
            initialPanels = PanelCodes();
        }

        private void SaveInventory()
        {
            if (initialPanels == null) throw new InvalidOperationException("Load the inventory before saving.");
            byte[] result = (byte[])original.Clone();
            string[] edits = PanelCodes();
            for (int i = 0; i < edits.Length; i++)
                if (offsets[i] >= 0) EquipItem.CopyChangedSlots(result, offsets[i], initialPanels[i], edits[i]);

            Extra.EditOffline(account, delegate(DBLite db)
            {
                if (db.ExecuteRequired("UPDATE `Character` SET Inventory=? WHERE Name=? AND AccountID=? AND Inventory=?",result,CharName,account,original) != 1)
                    throw new InvalidOperationException("The inventory has changed. Reopen it before saving.");
            });
        }

        private void button1_Click(object sender, EventArgs e)
        {
            SaveInventory();
            MessageBox.Show("Inventory Edited", "Titan Editor", MessageBoxButtons.OK);
            Close();
        }

        private void button2_Click(object sender, EventArgs e) { Close(); }
    }
}
