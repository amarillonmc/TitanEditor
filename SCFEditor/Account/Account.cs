using System;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace TitanEditor.Account
{
    public partial class Account : Form
    {
        public string name;

        public Account()
        {
            InitializeComponent();
            tbox_Account.MaxLength = tbox_Name.MaxLength = tbox_Password.MaxLength = 10;
            tbox_Email.MaxLength = tbox_Question.MaxLength = tbox_Answer.MaxLength = 50;
            tbox_Password.UseSystemPasswordChar = true;
        }

        private void Account_Load(object sender, EventArgs e)
        {
            if (name == null) return;

            tbox_Account.Text = name;
            tbox_Account.ReadOnly = true;
            var db = DBLite.dbMe;
            try
            {
                db.Read("SELECT memb_name,mail_addr,fpas_ques,fpas_answ FROM MEMB_INFO WHERE memb___id=?", name);
                if (!db.Fetch()) throw new InvalidOperationException("Account not found.");
                tbox_Name.Text = db.GetAsString("memb_name");
                tbox_Email.Text = db.GetAsString("mail_addr");
                tbox_Question.Text = db.GetAsString("fpas_ques");
                tbox_Answer.Text = db.GetAsString("fpas_answ");
            }
            finally { db.Close(); }
        }

        internal void SaveChanges()
        {
            string id = name ?? tbox_Account.Text;
            if (!Regex.IsMatch(id, @"\A[A-Za-z0-9_]{1,10}\z"))
                throw new ArgumentException("Use 1 to 10 letters, digits or underscores for the account ID.");

            string display = tbox_Name.Text, mail = tbox_Email.Text;
            string question = tbox_Question.Text, answer = tbox_Answer.Text;
            string password = tbox_Password.Text;
            if (name == null || password.Length > 0)
            {
                byte[] salt;
                byte[] hash = DBLite.CreatePasswordHash(password, out salt);
                if (name == null)
                {
                    DBLite.dbMe.ExecuteRequired(
                        "INSERT INTO MEMB_INFO (memb___id,memb__pwd,pwd_salt,pwd_iterations,memb_name,sno__numb," +
                        "mail_addr,fpas_ques,fpas_answ,appl_days,modi_days,out__days,true_days,mail_chek,bloc_code,ctl1_code) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,NOW(),NOW(),NOW(),NOW(),'1','0','0')",
                        id, hash, salt, DBLite.PasswordIterations, display, DBLite.CreatePersonalId(), mail, question, answer);
                }
                else if (DBLite.dbMe.ExecuteRequired(
                        "UPDATE MEMB_INFO SET memb_name=?,mail_addr=?,fpas_ques=?,fpas_answ=?,memb__pwd=?," +
                        "pwd_salt=?,pwd_iterations=?,modi_days=NOW() WHERE memb___id=?",
                        display, mail, question, answer, hash, salt, DBLite.PasswordIterations, id) != 1)
                    throw new InvalidOperationException("Account no longer exists.");
            }
            else if (DBLite.dbMe.ExecuteRequired("UPDATE MEMB_INFO SET memb_name=?,mail_addr=?,fpas_ques=?,fpas_answ=?,modi_days=NOW() WHERE memb___id=?",
                    display, mail, question, answer, id) != 1)
                throw new InvalidOperationException("Account no longer exists.");
        }

        private void button_Ok_Click(object sender, EventArgs e)
        {
            SaveChanges();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void button_Cancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
