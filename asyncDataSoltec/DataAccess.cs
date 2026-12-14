using System;
using System.Configuration;
using System.Data.SqlClient;

namespace asyncDataSoltec
{
    /// <summary>
    /// Central connection factory for the approved jtecweb2 test database.
    /// It intentionally refuses connection strings targeting another catalog.
    /// </summary>
    internal static class DataAccess
    {
        public static string GetMainConnectionString()
        {
            string connectionString = Environment.GetEnvironmentVariable("JTEC_MAIN_DATABASE");
            if (String.IsNullOrWhiteSpace(connectionString))
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["MainDatabase"];
                connectionString = settings == null ? null : settings.ConnectionString;
            }

            ValidateMainDatabase(connectionString);
            return connectionString;
        }

        public static void ValidateMainDatabase(string connectionString)
        {
            if (String.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Thiếu MainDatabase/JTEC_MAIN_DATABASE.");

            var builder = new SqlConnectionStringBuilder(connectionString);
            if (!String.Equals(builder.InitialCatalog, "jtecweb2", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    "Chỉ cho phép kết nối ghi vào database jtecweb2 trong nhánh thử nghiệm.");
        }

        public static SqlConnection CreateConnection(string connectionString)
        {
            ValidateMainDatabase(connectionString);
            return new SqlConnection(connectionString);
        }
    }
}
