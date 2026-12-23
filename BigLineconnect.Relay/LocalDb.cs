using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace BigLineconnect.Relay
{
    /// <summary>
    /// Railway içi kalıcı, sıfır dış portlu, kripto riski %0 yerel veritabanı (SQLite WAL + Volume /app/data).
    /// BCONNECT_SQL_CONN ortam değişkeni tanımlı değilse harici MSSQL'e asla bağlanmaz (0 ms timeout).
    /// </summary>
    public static class LocalDb
    {
        private static readonly object InitLock = new();
        private static bool _initialized = false;

        public static string DataDir { get; } = ResolveDataDir();
        public static string DbPath => Path.Combine(DataDir, "bconnect.db");
        public static string ExternalSqlConnStr => Environment.GetEnvironmentVariable("BCONNECT_SQL_CONN") ?? "";
        public static bool UseExternalSql => !string.IsNullOrWhiteSpace(ExternalSqlConnStr);

        private static string ResolveDataDir()
        {
            string? envDir = Environment.GetEnvironmentVariable("BCONNECT_DATA_DIR")
                          ?? Environment.GetEnvironmentVariable("DATA_DIR");
            string chosen;
            if (!string.IsNullOrWhiteSpace(envDir))
            {
                chosen = envDir.Trim();
            }
            else if (Directory.Exists("/app/data"))
            {
                chosen = "/app/data";
            }
            else
            {
                chosen = Path.Combine(AppContext.BaseDirectory, "data");
            }

            try
            {
                if (!Directory.Exists(chosen))
                    Directory.CreateDirectory(chosen);
            }
            catch
            {
                chosen = Path.Combine(AppContext.BaseDirectory, "data");
                if (!Directory.Exists(chosen))
                    Directory.CreateDirectory(chosen);
            }
            return chosen;
        }

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            lock (InitLock)
            {
                if (_initialized) return;
                using var conn = OpenRawConnection();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
PRAGMA journal_mode=WAL;
PRAGMA synchronous=NORMAL;
PRAGMA busy_timeout=5000;

CREATE TABLE IF NOT EXISTS DownloadLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TimestampTr TEXT NOT NULL,
    EventType TEXT NOT NULL,
    FileName TEXT NOT NULL,
    ClientIp TEXT NOT NULL,
    LocationIsp TEXT NOT NULL,
    DeviceInfo TEXT NOT NULL,
    SourceInfo TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS IDX_DownloadLogs_EventType ON DownloadLogs(EventType);
CREATE INDEX IF NOT EXISTS IDX_DownloadLogs_ClientIp ON DownloadLogs(ClientIp);

CREATE TABLE IF NOT EXISTS DealerBrands (
    DealerCode TEXT PRIMARY KEY,
    BrandName TEXT NOT NULL,
    Phone TEXT NOT NULL DEFAULT '',
    CreatedAt TEXT NOT NULL DEFAULT ''
);";
                cmd.ExecuteNonQuery();
                _initialized = true;
                Console.WriteLine($"[LocalDb] Kalici SQLite veritabani hazir: {DbPath}");
            }
        }

        private static SqliteConnection OpenRawConnection()
        {
            var conn = new SqliteConnection($"Data Source={DbPath};Cache=Shared");
            conn.Open();
            return conn;
        }

        public static SqliteConnection OpenConnection()
        {
            EnsureInitialized();
            var conn = OpenRawConnection();
            using var pragma = conn.CreateCommand();
            pragma.CommandText = "PRAGMA busy_timeout=5000;";
            pragma.ExecuteNonQuery();
            return conn;
        }
    }
}
