using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OD.AI;

namespace SampleSupport;

/// <summary>Stores sample records under the current Windows user's local application data.</summary>
internal sealed class WindowsSampleVault(string area) : IChatGptAccountVault, IProfileCredentialWriter
{
    private readonly string _directory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OD.AI.Samples", area);

    /// <inheritdoc />
    public async ValueTask<IAsyncDisposable> AcquireLeaseAsync(string applicationName, string? reference,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);
        string lockPath = RecordPath(applicationName, reference) + ".lock";
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException error) when ((error.HResult & 0xffff) is 32 or 33)
            {
                await Task.Delay(50, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public string? Read(string applicationName, string? reference)
    {
        string path = RecordPath(applicationName, reference);
        if (!File.Exists(path))
            return null;

        byte[] plaintext = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
        try
        {
            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    /// <inheritdoc />
    public void Write(string applicationName, string? reference, string value)
    {
        Directory.CreateDirectory(_directory);
        string path = RecordPath(applicationName, reference);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        byte[] plaintext = Encoding.UTF8.GetBytes(value);
        try
        {
            byte[] ciphertext = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(temporary, ciphertext);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
            File.Delete(temporary);
        }
    }

    /// <inheritdoc />
    public void Remove(string applicationName, string? reference)
    {
        string path = RecordPath(applicationName, reference);
        if (File.Exists(path))
            File.Delete(path);
    }

    /// <inheritdoc />
    public Task StoreApiKeyAsync(string reference, string apiKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Write("Profile API keys", reference, apiKey);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RemoveAsync(string reference, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Remove("Profile API keys", reference);
        return Task.CompletedTask;
    }

    private string RecordPath(string applicationName, string? reference)
    {
        byte[] identity = JsonSerializer.SerializeToUtf8Bytes(new[] { applicationName, reference });
        return Path.Combine(_directory, Convert.ToHexString(SHA256.HashData(identity)) + ".bin");
    }
}
