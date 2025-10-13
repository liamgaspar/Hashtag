using System;
using System.IO;
using LiteDB;

namespace Hashtag.Data;

/// <summary>
/// Provides access to the LiteDB database and manages shared storage paths.
/// </summary>
public sealed class LiteDbContext : IDisposable
{
    private bool _disposed;

    public LiteDbContext(string databaseName = "hashtag.db")
    {
        BaseDirectory = AppContext.BaseDirectory;
        DataDirectory = Path.Combine(BaseDirectory, "data");
        VaultDirectory = Path.Combine(BaseDirectory, "vault");

        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(VaultDirectory);

        var connectionString = new ConnectionString
        {
            Filename = Path.Combine(DataDirectory, databaseName),
            Connection = ConnectionType.Shared,
            Upgrade = true
        };

        Database = new LiteDatabase(connectionString);
        BsonMapper.Global.EnumAsInteger = false;
    }

    public string BaseDirectory { get; }

    public string DataDirectory { get; }

    public string VaultDirectory { get; }

    public LiteDatabase Database { get; }

    public ILiteCollection<T> GetCollection<T>(string name) => Database.GetCollection<T>(name);

    public string GetAssetPath(string fileName)
    {
        var safeFileName = Path.GetFileName(fileName);
        return Path.Combine(VaultDirectory, safeFileName);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Database?.Dispose();
        _disposed = true;
    }
}
