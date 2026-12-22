using System;
using System.Net.Mail;

namespace LostAndFound.Models
{
    /// <summary>A person who can sign in (Student, Professor or Guard).</summary>
    public class UserAccount
    {
        public UserAccount(string idNumber, string password, string fullName, string role,
                           string courseOrDept, string contact, string email)
        {
            IdNumber = Validation.Text(idNumber, "ID number", 30);

            if (string.IsNullOrEmpty(password) || password.Length < 4)
                throw new BusinessRuleException("Password must be at least 4 characters.", "Password");
            Password = password;

            FullName = Validation.Text(fullName, "Full name", 100);

            if (Array.IndexOf(UserRoles.All, role) < 0)
                throw new BusinessRuleException("Please choose a role.", "Role");
            Role = role;

            CourseOrDept = Validation.Text(courseOrDept, "Course / department", 100);
            Contact = Validation.Text(contact, "Contact number", 30);
            Email = ValidEmail(email);
        }

        // Used only to rebuild an account that was read from the database (the password is not kept).
        private UserAccount() { }

        internal static UserAccount FromDatabase(string idNumber, string fullName, string role,
                                                 string courseOrDept, string contact, string email)
        {
            UserAccount user = new UserAccount();
            user.IdNumber = idNumber;
            user.FullName = fullName;
            user.Role = role;
            user.CourseOrDept = courseOrDept;
            user.Contact = contact;
            user.Email = email;
            return user;
        }

        public string IdNumber { get; private set; }

        /// <summary>Plain password, only filled while registering. The store saves a hash of it.</summary>
        internal string Password { get; private set; }
        public string FullName { get; private set; }
        public string Role { get; private set; }
        public string CourseOrDept { get; private set; }
        public string Contact { get; private set; }
        public string Email { get; private set; }

        private static string ValidEmail(string email)
        {
            string text = Validation.Text(email, "Email", 100);
            try { new MailAddress(text); }
            catch (FormatException) { throw new BusinessRuleException("Please enter a valid email address.", "Email"); }
            return text;
        }
    }
}
