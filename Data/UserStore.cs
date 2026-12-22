using LostAndFound.Models;
using MySql.Data.MySqlClient;
using System;
using System.Data.SqlClient;

namespace LostAndFound.Data
{
    /// <summary>Saves and checks user accounts in the Users table.</summary>
    public static class UserStore
    {
        /// <summary>Adds the demo account (ID 1234 / password 1234, Student) when there are no users yet.</summary>
        public static void EnsureDemoAccount()
        {
            using (MySqlConnection connection = Database.Open())
            using (MySqlCommand count = Database.Command(connection, null, "SELECT COUNT(*) FROM users"))
            {
                if (Convert.ToInt32(count.ExecuteScalar()) > 0) return;
            }

            Register(new UserAccount("1234", "1234", "Maria Santos", UserRoles.Student,
                                     "BSIT", "0917 123 4567", "maria@example.com"));
        }

        public static bool Exists(string idNumber)
        {
            using (MySqlConnection connection = Database.Open())
            using (MySqlCommand command = Database.Command(connection, null,
                "SELECT COUNT(*) FROM users WHERE IdNumber = @id",
                Database.Param("@id", (idNumber ?? "").Trim())))
            {
                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        public static void Register(UserAccount account)
        {
            if (Exists(account.IdNumber))
                throw new BusinessRuleException("That ID number is already registered.", "ID number");

            using (MySqlConnection connection = Database.Open())
            using (MySqlCommand command = Database.Command(connection, null,
                "INSERT INTO users (IdNumber, PasswordHash, FullName, Role, CourseOrDept, Contact, Email) " +
                "VALUES (@id, @hash, @name, @role, @course, @contact, @email)",
                Database.Param("@id", account.IdNumber),
                Database.Param("@hash", PasswordHasher.Hash(account.Password)),
                Database.Param("@name", account.FullName),
                Database.Param("@role", account.Role),
                Database.Param("@course", account.CourseOrDept),
                Database.Param("@contact", account.Contact),
                Database.Param("@email", account.Email)))
            {
                command.ExecuteNonQuery();
            }
        }

        /// <summary>Returns the account when ID, password and role all match, otherwise null.</summary>
        public static UserAccount Authenticate(string idNumber, string password, string role)
        {
            using (MySqlConnection connection = Database.Open())
            using (MySqlCommand command = Database.Command(connection, null,
                "SELECT IdNumber, PasswordHash, FullName, Role, CourseOrDept, Contact, Email " +
                "FROM users WHERE IdNumber = @id AND Role = @role",
                Database.Param("@id", (idNumber ?? "").Trim()),
                Database.Param("@role", role)))
            using (MySqlDataReader r = command.ExecuteReader())
            {
                if (!r.Read()) return null;
                if (!PasswordHasher.Verify(password ?? "", (string)r["PasswordHash"])) return null;

                return UserAccount.FromDatabase((string)r["IdNumber"], (string)r["FullName"], (string)r["Role"],
                                                (string)r["CourseOrDept"], (string)r["Contact"], (string)r["Email"]);
            }
        }
    }
}
