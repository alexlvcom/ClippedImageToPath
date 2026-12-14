/// <summary>One image in the recent clipboard cache. Never retain upload credentials here.</summary>
internal sealed class SavedImagePath(string quotedPath, string filePath)
{
    internal string QuotedPath { get; } = quotedPath;
    internal string FilePath { get; } = filePath;
    private UploadDestination? _destination;
    private string? _remote;

    internal void Uploaded(UploadDestination destination, string remotePath)
    {
        if (string.IsNullOrWhiteSpace(remotePath) || remotePath.Any(char.IsControl)) return;
        _destination = destination;
        // Keep ordinary paths double-quoted. Avoid shell expansion in special directory names.
        _remote = remotePath.IndexOfAny(['$', '`', '"', '\\', '!']) < 0
            ? $"\"{remotePath}\""
            : "'" + remotePath.Replace("'", "'\\''") + "'";
    }

    internal string ForPaste(AppSettings settings) =>
        _remote != null && settings.RemoteUploadEnabled && settings.CopyRemotePathAfterUpload
            && settings.GetActiveServer() is { } server
            && _destination == UploadDestination.From(server) ? _remote : QuotedPath;

    internal bool OwnsText(string? text) => text != null && (text == QuotedPath || text == _remote);

    internal static string AbsoluteRemotePath(string workingDirectory, string path)
    {
        if (path.StartsWith('/')) return path;
        return CombineRemotePath(workingDirectory, path.StartsWith("./", StringComparison.Ordinal) ? path[2..] : path);
    }

    internal static string CombineRemotePath(string directory, string fileName) =>
        string.IsNullOrEmpty(directory) ? fileName : directory.TrimEnd('/') + "/" + fileName;
}

internal sealed record UploadDestination(string Name, string Protocol, string Host, int Port, string User, string Directory)
{
    internal static UploadDestination From(RemoteServer server) =>
        new(server.Name, server.Protocol, server.Host, server.Port, server.User, server.RemoteDirectory);
}
