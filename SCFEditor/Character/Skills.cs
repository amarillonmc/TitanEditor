using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace TitanEditor.Character
{
    public partial class SkillsEdition : Form
    {
        // The ordinary TT GameServer uses 45 three-byte slots inside a 180-byte column.
        private const int SlotCount=45;
        public string CharacterName;
        public string AccountName;
        private byte[] original;
        private byte[] skills;
        private bool changed;
        private readonly Dictionary<int, string> names = new Dictionary<int, string>();
        private readonly Dictionary<string, List<Skill>> classes = new Dictionary<string, List<Skill>>();
        private class Skill
        {
            internal int Id;
            internal string Name;
            public override string ToString() { return Name; }
        }
        public SkillsEdition() { InitializeComponent(); }

        private void GetMDBSkills()
        {
            DBLite db=DBLite.mdb;
            try
            {
                db.Read("SELECT [ID],[Class],[Name] FROM [SKILLS] ORDER BY [Class],[ID]");
                while (db.Fetch())
                {
                    int id=db.GetAsInteger("ID");
                    string group=db.GetAsString("Class");
                    string name=db.GetAsString("Name");
                    if (!classes.ContainsKey(group))
                    {
                        classes.Add(group,new List<Skill>());
                        ComboBox1.Items.Add(group);
                    }
                    classes[group].Add(new Skill { Id=id,Name=name });
                    names[id]=name;
                }
            }
            finally { db.Close(); }
        }

        private void Skills_Load(object sender, EventArgs e)
        {
            GetMDBSkills();
            DBLite db=DBLite.dbMu;
            try
            {
                db.Read("SELECT AccountID,MagicList FROM `Character` WHERE Name=?",CharacterName);
                if (!db.Fetch()) throw new InvalidOperationException("This character no longer exists.");
                AccountName=db.GetAsString("AccountID");
                original=db.GetAsBinary("MagicList");
            }
            finally { db.Close(); }
            if (original != null && original.Length != 180)
                throw new InvalidOperationException("Unsupported skill list length.");
            skills=original == null ? new byte[180] : (byte[])original.Clone();
            if (original == null) for (int i=0;i<skills.Length;i++) skills[i]=0xFF;
            for (int slot=0;slot<SlotCount;slot++)
            {
                int id=ReadId(slot);
                if (id != 65535) ShowSkill(slot,id);
            }
        }

        private int ReadId(int slot) { return skills[3*slot] | (skills[3*slot+1] << 8); }

        private void ShowSkill(int slot,int id)
        {
            string label;
            if (!names.TryGetValue(id,out label)) label="Unknown ("+id+")";
            ListViewItem item=listView1.Items.Add(id.ToString());
            item.Tag=slot;
            item.SubItems.Add(label);
        }

        private void ClearSlot(int slot)
        {
            skills[3*slot]=0xFF;
            skills[3*slot+1]=0xFF;
            skills[3*slot+2]=0;
            changed=true;
        }

        private void Button2_Click(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count==0) return;
            ListViewItem item=listView1.SelectedItems[0];
            ClearSlot((int)item.Tag);
            listView1.Items.Remove(item);
        }

        private void Button3_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem item in listView1.Items) ClearSlot((int)item.Tag);
            listView1.Items.Clear();
        }

        private void SaveSkills()
        {
            if (skills==null) throw new InvalidOperationException("Load the skills before saving.");
            if (changed)
            {
                Extra.EditOffline(AccountName,delegate(DBLite db)
                {
                    if (db.ExecuteRequired("UPDATE `Character` SET MagicList=? WHERE Name=? AND AccountID=? AND MagicList <=> ?",skills,CharacterName,AccountName,original)!=1)
                        throw new InvalidOperationException("The skill list has changed. Reopen it before saving.");
                });
            }
        }

        private void Button4_Click(object sender, EventArgs e)
        {
            SaveSkills();
            MessageBox.Show("Skill Saved","Titan Editor",MessageBoxButtons.OK);
            Close();
        }

        private void ComboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox2.Items.Clear();
            List<Skill> list;
            if (classes.TryGetValue(ComboBox1.Text,out list))
                ComboBox2.Items.AddRange(list.ToArray());
        }

        private void Button1_Click(object sender, EventArgs e)
        {
            Skill selected=ComboBox2.SelectedItem as Skill;
            if (selected==null || skills==null) return;
            int free=-1;
            for (int slot=0;slot<SlotCount;slot++)
            {
                int id=ReadId(slot);
                if (id==selected.Id) return;
                if (free<0 && id==65535) free=slot;
            }
            if (free<0) throw new InvalidOperationException("All skill slots are occupied.");
            skills[3*free]=(byte)selected.Id;
            skills[3*free+1]=(byte)(selected.Id>>8);
            skills[3*free+2]=0;
            changed=true;
            ShowSkill(free,selected.Id);
        }
        private void Button5_Click(object sender, EventArgs e) { Close(); }
    }
}
