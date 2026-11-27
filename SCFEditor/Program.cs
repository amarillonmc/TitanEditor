using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace TitanEditor
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.Message, "Titan Editor", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new Form1());
        }
    }
}
