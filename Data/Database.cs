using MySql.Data.MySqlClient;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;

namespace LostAndFound.Data
{
    /// <summary>Connection helper. Every database call in the app starts here.</summary>
    internal static class Database
    {
        private const string ConnectionName = "LostFoundDB";            // name inside App.config
        private const string ScriptResource = "LostAndFound.LostFoundDB.sql";

        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings[ConnectionName];
                if (settings == null)
                    throw new InvalidOperationException("App.config has no connection string named '" + ConnectionName + "'.");
                return settings.ConnectionString;
            }
        }

        public static MySqlConnection Open()
        {
            MySqlConnection connection = new MySqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        /// <summary>A query parameter. A null value is saved as SQL NULL.</summary>
        public static MySqlParameter Param(string name, object value)
        {
            return new MySqlParameter(name, value ?? DBNull.Value);
        }

        public static MySqlCommand Command(MySqlConnection connection, MySqlTransaction transaction,
                                           string sql, params MySqlParameter[] parameters)
        {
            MySqlCommand command = new MySqlCommand(sql, connection, transaction);
            command.Parameters.AddRange(parameters);
            return command;
        }

        /// <summary>
        /// Creates the lostfounddb database and its tables when they are missing, by running
        /// Database/LostFoundDB.sql (embedded in the program). Safe to call every time the app starts.
        /// </summary>
        public static void EnsureCreated()
        {
            // Connect without a database name first, because lostfounddb may not exist yet.
            MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder(ConnectionString);
            builder.Database = "";

            using (MySqlConnection connection = new MySqlConnection(builder.ConnectionString))
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(ReadScript(), connection))
                    command.ExecuteNonQuery();      // the script holds several statements; MySQL runs them in order
            }
        }

        private static string ReadScript()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ScriptResource))
            {
                if (stream == null)
                    throw new InvalidOperationException("The database script is missing from the program.");

                using (StreamReader reader = new StreamReader(stream))
                    return reader.ReadToEnd();
            }
        }
    }
}
