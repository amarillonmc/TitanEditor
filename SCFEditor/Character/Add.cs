using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace TitanEditor.Character
{
    public partial class Add : Form
    {
        public Add()
        {
            InitializeComponent();
        }

        public string name;

        private void Add_Load(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            CreateCharacter();
            MessageBox.Show("Character Added", "Titan Editor", MessageBoxButtons.OK);
            DialogResult = DialogResult.OK;
            Close();
        }

        internal void CreateCharacter()
        {
            int clase = 0;

            if (radioButton1.Checked == true)
                clase = 0;
            else if (radioButton2.Checked == true)
                clase = 16;
            else if (radioButton3.Checked == true)
                clase = 32;
            else if (radioButton4.Checked == true)
                clase = 80;
            else if (radioButton5.Checked == true)
                clase = 48;
            else if (radioButton6.Checked == true)
                clase = 64;
            else if (radioButton7.Checked == true)
                clase = 96;

            string character = textBox1.Text;
            Encoding gameEncoding = Encoding.GetEncoding(936);
            byte[] wireName = gameEncoding.GetBytes(character);
            if (wireName.Length == 0 || wireName.Length > 10 ||
                gameEncoding.GetString(wireName) != character ||
                character.IndexOfAny(new char[] { ' ', '\'', '%', '\0' }) >= 0)
                throw new ArgumentException("Use a character name accepted by the game, up to 10 bytes, without spaces, quotes or percent signs.");
            DBLite.dbMu.Read("CALL WZ_CreateCharacter(?,?,?)", name, character, clase);
            if (!DBLite.dbMu.Fetch()) throw new InvalidOperationException("Character creation returned no result.");
            int result = DBLite.dbMu.GetAsInteger("Result");
            DBLite.dbMu.Close();
            if (result != 1)
                throw new InvalidOperationException(result == 3 ? "All five character slots are occupied." :
                    result == 0 ? "This character name is already in use." : "The account or class does not exist.");
        }
    }
}
