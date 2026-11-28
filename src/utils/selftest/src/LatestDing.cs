using Microsoft.Data.Sqlite;

namespace VideoForensics.Utils.SelfTest
{
    /// <summary>
    /// Reads the newest ready ding stored for one doorbot. The read is read-only and needs no credentials, so the tester
    /// can use a real ding for the ding-id endpoints without a --ding-id argument.
    /// </summary>
    /// <summary>
    /// Maps an account email to its stored Ring provider account id, read-only. The Ring account's own
    /// AccountEmail is not reliable, so the match goes through the saved profile email.
    /// </summary>
    internal static class RingAccountResolver
    {
        /// <summary>Returns the ProviderAccountId of the Ring account whose profile email matches, or null when none does.</summary>
        internal static Guid? FindProviderAccountId(string dbPath, string email)
        {
            using var connection = new SqliteConnection($"Data Source={dbPath};Mode=ReadOnly");
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            // Profile.RingAccountId holds the provider account id (ProviderAccounts.Id), not RingAccounts.Id.
            command.CommandText = "SELECT ra.ProviderAccountId FROM RingAccountProfiles p " +
                                  "JOIN RingAccounts ra ON ra.ProviderAccountId = p.RingAccountId " +
                                  "WHERE p.Email = $email COLLATE NOCASE LIMIT 1;";
            _ = command.Parameters.AddWithValue("$email", email);
            return command.ExecuteScalar() is string id ? Guid.Parse(id) : null;
        }
    }

    internal static class LatestDing
    {
        /// <summary>Returns the newest ready <c>DingIdString</c> for the doorbot, or null when none is stored.</summary>
        internal static string? Find(string dbPath, long doorbotId)
        {
            using var connection = new SqliteConnection($"Data Source={dbPath};Mode=ReadOnly");
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT DingIdString FROM RingLocationEvents " +
                                  "WHERE DoorbotId = $doorbot AND DingIdString IS NOT NULL AND RecordingStatus = 'ready' " +
                                  "ORDER BY rowid DESC LIMIT 1;";
            _ = command.Parameters.AddWithValue("$doorbot", doorbotId);
            return command.ExecuteScalar() as string;
        }
    }
}
