using System;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Models;

namespace LostAndFound
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// Flow: LoginForm opens first. A successful login opens Form1 for that user.
        /// Log out in Form1 returns to a fresh LoginForm. Closing either window exits the app.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Any unexpected error shows a normal message box instead of crashing the app.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show(e.Exception.Message, "Campus Lost and Found System",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

            // Creates LostFoundDB and its tables the first time, then adds the demo account and sample reports.
            try
            {
                Database.EnsureCreated();
                UserStore.EnsureDemoAccount();
                ReportRepository.Instance.SeedSampleData();    // remove this line for a clean start
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "The app could not reach its database.\n\n" + ex.Message + "\n\n" +
                    "Check that SQL Server LocalDB (or SQL Express) is installed and that the connection string " +
                    "in App.config is correct.",
                    "Campus Lost and Found System", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            while (true)
            {
                UserAccount user;

                using (LoginForm login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK)
                        break;                       // login window closed: exit the app

                    user = login.LoggedInUser;
                }

                using (Form1 main = new Form1(user.FullName, user.Role))
                {
                    main.ShowDialog();

                    if (!main.LoggedOut)
                        break;                       // main window closed with X: exit the app
                }
            }
        }
    }
}
