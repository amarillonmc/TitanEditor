using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace TitanEditor.Character
{
    public partial class Edit : Form
    {
        public Edit()
        {
            InitializeComponent();
        }

        private Dictionary<TextBox, string> numbers;
        private Dictionary<RadioButton, int> classes;
        private Dictionary<RadioButton, int> statuses;
        private readonly Dictionary<string, string> original = new Dictionary<string, string>();
        private byte[] quest;
        private int initialClass, initialStatus;
        private int originalQuestIndex;
        private int originalGensIndex;
        private string originalSpouseDisplay;
        private bool originalMarried;
        private static readonly byte[] QuestStates = { 255, 254, 250, 234, 170, 0xB0, 0xB3, 0xB5, 0xBA };
        public string AccountName;
        public string CharacterName;

        private void Edit_Load(object sender, EventArgs e)
        {
            numbers = new Dictionary<TextBox, string> {
                {tbox_lvl,"cLevel"}, {tbox_lvluppts,"LevelUpPoint"}, {tbox_exp,"Experience"},
                {tbox_str,"Strength"}, {tbox_dex,"Dexterity"}, {tbox_vit,"Vitality"}, {tbox_ene,"Energy"},
                {tbox_cmd,"Leadership"}, {tbox_life,"Life"}, {tbox_mana,"Mana"}, {tbox_zen,"Money"},
                {tbox_reset,ini.ResetField}, {tbox_map,"MapNumber"}, {tbox_x,"MapPosX"}, {tbox_y,"MapPosY"},
                {tbox_pk_lvl,"PkLevel"}, {tbox_pk_cnt,"PkCount"}, {tbox_pk_time,"PkTime"},
                {tbox_pcpoints,"SCFPCPoints"}, {tbox_MLevel,"SCFMasterLevel"}, {tbox_MPoints,"SCFMasterPoints"},
                {tbox_GensCont,"SCFGensContribution"}, {textbox_ExtInv,"SCFExtInventory"}
            };
            classes = new Dictionary<RadioButton, int> {
                {dw,0},{sm,1},{gm,2},{dk,16},{bk,17},{bm,18},{elf,32},{me,33},{he,34},
                {mg,48},{dm_mg,50},{dl,64},{le,66},{su,80},{bs,81},{dm_su,82},{rf,96},{lf,97}
            };
            statuses = new Dictionary<RadioButton, int> {
                {radio_status_normal,0},{radio_status_gm,32},{radio_status_gm_inv,8},
                {radio_status_ban_char,1},{radio_status_ban_item,17}
            };
            labelAccName.Text = AccountName;
            labelChrName.Text = CharacterName;
            DBLite db = DBLite.dbMu;
            db.Read("SELECT Name FROM `Character` WHERE Name<>? ORDER BY Name", CharacterName);
            while (db.Fetch()) comboMarry.Items.Add(db.GetAsString("Name"));
            db.Close();
            List<string> columns = new List<string>(numbers.Values);
            columns.AddRange(new string[] { "Class","CtlCode","Quest","SCFGensFamily","SCFMarried","SCFMarryHusbandWife" });
            db.Read("SELECT `" + string.Join("`,`", columns.ToArray()) + "` FROM `Character` WHERE AccountID=? AND Name=?", AccountName, CharacterName);
            if (!db.Fetch()) { db.Close(); Close(); throw new InvalidOperationException("Character no longer exists."); }
            foreach (string column in columns)
                if (column != "Quest") original.Add(column, db.GetAsString(column));
            foreach (KeyValuePair<TextBox, string> field in numbers)
                field.Key.Text = original[field.Value];
            initialClass = db.GetAsInteger("Class");
            initialStatus = db.GetAsInteger("CtlCode");
            foreach (KeyValuePair<RadioButton, int> entry in classes) entry.Key.Checked = entry.Value == initialClass;
            foreach (KeyValuePair<RadioButton, int> entry in statuses) entry.Key.Checked = entry.Value == initialStatus;
            int family = db.GetAsInteger("SCFGensFamily");
            originalGensIndex = family >= 0 && family < comboGens.Items.Count ? family : -1;
            comboGens.SelectedIndex = originalGensIndex;
            originalMarried = db.GetAsInteger("SCFMarried") != 0;
            checkMarry.Checked = originalMarried;
            comboMarry.Text = db.GetAsString("SCFMarryHusbandWife");
            originalSpouseDisplay = comboMarry.Text;
            quest = db.GetAsBinary("Quest");
            db.Close();
            originalQuestIndex = -1;
            if (quest != null && quest.Length > 0)
            {
                byte value = quest[0];
                if (value == 0xB1 || value == 0xB2) value = 0xB0;
                else if (value == 0xB4) value = 0xB3;
                else if (value == 0xB6) value = 0xB5;
                originalQuestIndex = Array.IndexOf(QuestStates, value);
            }
            combo_Quest.SelectedIndex = originalQuestIndex;
        }

        private void button_Close_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void button_Save_Click(object sender, EventArgs e)
        {
            SaveChanges();
            MessageBox.Show("Character Edited", "Titan Editor", MessageBoxButtons.OK);
            Close();
        }

        internal void SaveChanges()
        {
            Dictionary<string, object> changed = new Dictionary<string, object>();
            foreach (KeyValuePair<TextBox, string> entry in numbers)
            {
                string column = entry.Value;
                string input = entry.Key.Text;
                if (input == original[column]) continue;
                if (column == "Life" || column == "Mana")
                {
                    float amount;
                    if (!float.TryParse(input, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.CurrentCulture, out amount) ||
                        float.IsInfinity(amount) || float.IsNaN(amount) || amount < 0)
                        throw new ArgumentException("Invalid " + column + ".");
                    changed.Add(column, amount);
                }
                else
                {
                    long amount;
                    if (!long.TryParse(input, out amount) || amount < 0 ||
                        (column == "cLevel" && amount == 0) ||
                        ((column == "MapPosX" || column == "MapPosY" || column == "MapNumber") && amount > 255))
                        throw new ArgumentException("Invalid " + column + ".");
                    changed.Add(column, amount);
                }
            }
            foreach (KeyValuePair<RadioButton, int> entry in classes)
                if (entry.Key.Checked && entry.Value != initialClass) changed.Add("Class", entry.Value);
            foreach (KeyValuePair<RadioButton, int> entry in statuses)
                if (entry.Key.Checked && entry.Value != initialStatus) changed.Add("CtlCode", entry.Value);
            if (comboGens.SelectedIndex >= 0 && comboGens.SelectedIndex != originalGensIndex)
                changed.Add("SCFGensFamily", comboGens.SelectedIndex);
            if (checkMarry.Checked != originalMarried) changed.Add("SCFMarried", checkMarry.Checked ? 1 : 0);
            if (comboMarry.Text != originalSpouseDisplay || checkMarry.Checked != originalMarried)
                changed.Add("SCFMarryHusbandWife", checkMarry.Checked ? comboMarry.Text : "");
            if (combo_Quest.SelectedIndex >= 0 && combo_Quest.SelectedIndex != originalQuestIndex)
            {
                byte[] edited = quest == null || quest.Length == 0 ? new byte[50] : (byte[])quest.Clone();
                edited[0] = QuestStates[combo_Quest.SelectedIndex];
                changed.Add("Quest", edited);
            }
            if (changed.Count == 0) return;
            Extra.EditOffline(AccountName, delegate(DBLite db)
            {
                List<string> assignments = new List<string>();
                List<object> values = new List<object>();
                List<string> columns = new List<string>(changed.Keys);
                db.Read("SELECT `" + string.Join("`,`", columns.ToArray()) + "` FROM `Character` WHERE AccountID=? AND Name=? FOR UPDATE", AccountName, CharacterName);
                if (!db.Fetch()) throw new InvalidOperationException("Character no longer exists.");
                foreach (string column in columns)
                {
                    bool matches = column == "Quest" ?
                        System.Collections.StructuralComparisons.StructuralEqualityComparer.Equals(quest, db.GetAsBinary(column)) :
                        original[column] == db.GetAsString(column);
                    if (!matches) throw new InvalidOperationException(column + " changed since this character was opened. Reopen the character and retry.");
                    assignments.Add("`" + column + "`=?");
                    values.Add(changed[column]);
                }
                db.Close();
                if (changed.ContainsKey("MapNumber") || changed.ContainsKey("MapPosX") || changed.ContainsKey("MapPosY"))
                    assignments.Add("HasSavedPosition=1");
                values.Add(AccountName);
                values.Add(CharacterName);
                db.ExecuteRequired("UPDATE `Character` SET " + string.Join(",", assignments.ToArray()) + " WHERE AccountID=? AND Name=?", values.ToArray());
            });
        }

        private void button_Skills_Click(object sender, EventArgs e)
        {
            Character.SkillsEdition formSkillsChr = new Character.SkillsEdition();
            formSkillsChr.AccountName = AccountName;
            formSkillsChr.CharacterName = CharacterName;
            formSkillsChr.ShowDialog();
        }

        private void button_Inv_Click(object sender, EventArgs e)
        {
            Character.Item formInv = new Character.Item();
            formInv.CharName = CharacterName;
            formInv.ShowDialog();
        }

        private void checkMarry_CheckedChanged(object sender, EventArgs e)
        {
            if (checkMarry.Checked == false)
            {
                comboMarry.Text = "";
                comboMarry.Enabled = false;
            }
            else
            {
                comboMarry.Enabled = true;
                if(comboMarry.Items.Count > 0)
                    comboMarry.SelectedIndex = 0;
            }
        }
    }
}
