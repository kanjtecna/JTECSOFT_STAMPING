using System;
using System.Data.SqlClient;
using System.Configuration;

namespace asyncDataSoltec
{
    /// <summary>
    /// Central jtecweb2 connection factory. Legacy raw SQL helpers were removed
    /// because they embedded STOCKMANAGEMENT production credentials and targets.
    /// </summary>
    internal static class DataAccess
    {
        public static SqlConnection CreateConnection()
        {
            string connectionString = Environment.GetEnvironmentVariable("JTEC_MAIN_DATABASE");
            if (String.IsNullOrWhiteSpace(connectionString))
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["MainDatabase"];
                connectionString = settings == null ? null : settings.ConnectionString;
            }

            if (String.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Thiếu MainDatabase/JTEC_MAIN_DATABASE.");

            var builder = new SqlConnectionStringBuilder(connectionString);
            if (!String.Equals(builder.InitialCatalog, "jtecweb2", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chỉ cho phép kết nối ghi vào database jtecweb2.");

            return new SqlConnection(connectionString);
        }
    }
}
