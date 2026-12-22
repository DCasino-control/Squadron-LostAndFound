using System;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Models;

namespace LostAndFound
{
    // Login and Register behavior. The layout lives in LoginForm.cs / LoginForm.Designer.cs and is unchanged.
    public partial class LoginForm
    {
        private const string Title = "Campus Lost and Found System";

        /// <summary>The account that signed in. Set only when the form closes with OK.</summary>
        public UserAccount LoggedInUser { get; private set; }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            btnRegister.Click += btnRegister_Click;

            // Enter key presses the button of whichever panel is showing.
            AcceptButton = btnLogin;
            pnlRegister.VisibleChanged += (s, args) =>
                AcceptButton = pnlRegister.Visible ? btnRegister : btnLogin;
        }

        // btnLogin closes the form with OK. Only let it close when the ID, password and role are right.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK)
            {
                UserAccount user = UserStore.Authenticate(
                    txtIDNumber.Text, txtPassword.Text, roleDropdown.SelectedRole);

                if (user == null)
                {
                    MessageBox.Show(this, "Incorrect ID number, password or role.", Title,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    e.Cancel = true;
                    txtPassword.Clear();
                    txtPassword.Focus();
                    return;
                }

                LoggedInUser = user;
            }

            base.OnFormClosing(e);
        }

        private void btnRegister_Click(object sender, EventArgs e)
        {
            UserAccount account;

            try
            {
                if (txtRegPassword.Text != txtConfirmPassword.Text)
                    throw new BusinessRuleException("Passwords do not match.", "Confirm password");

                account = new UserAccount(
                    txtRegID.Text, txtRegPassword.Text, txtFullName.Text, registerRoleDropdown.SelectedRole,
                    txtCourse.Text, txtContactNumber.Text, txtEmail.Text);

                UserStore.Register(account);
            }
            catch (BusinessRuleException ex)
            {
                MessageBox.Show(this, ex.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(this, "Account created. You can now sign in.", Title,
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            txtRegID.Clear();
            txtFullName.Clear();
            txtCourse.Clear();
            txtContactNumber.Clear();
            txtEmail.Clear();
            txtRegPassword.Clear();
            txtConfirmPassword.Clear();

            lnkSignIn_Click(this, EventArgs.Empty);     // back to the sign-in panel
            txtIDNumber.Text = account.IdNumber;
            txtPassword.Clear();
            txtPassword.Focus();
        }
    }
}