using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using EAOS.PluginPackaging;

static int Usage()
{
    Console.Error.WriteLine("""
        EAOS Plugin Package Tool

        pack <manifest.json> <artifact-root> <output.eaospkg> <key-id> <algorithm> <private-key.pem>
        verify <package.eaospkg> <publisher-id> <key-id> <algorithm> <public-key.pem>

        Algorithms: Ed25519, ECDSA-P256-SHA256, RSA-PSS-SHA256
        """);
    return 2;
}

try
{
    if (args.Length == 0)
        return Usage();

    if (string.Equals(args[0], "pack", StringComparison.OrdinalIgnoreCase))
    {
        if (args.Length != 7)
            return Usage();
        var privatePem = File.ReadAllText(args[6]);
        var digest = PluginPackageBuilder.Build(args[1], args[2], args[3], args[4], args[5], privatePem);
        Console.WriteLine($"Package created: {Path.GetFullPath(args[3])}");
        Console.WriteLine($"Package SHA-256: {digest}");
        return 0;
    }

    if (string.Equals(args[0], "verify", StringComparison.OrdinalIgnoreCase))
    {
        if (args.Length != 6)
            return Usage();
        var resolver = new InMemoryPluginPublisherKeyResolver();
        resolver.Add(args[2], args[3], args[4], File.ReadAllText(args[5]));
        var result = PluginPackageValidator.Validate(args[1], resolver);
        Console.WriteLine("Package validation: PASSED");
        Console.WriteLine($"Plugin: {result.Manifest.Plugin.Id} {result.Manifest.Plugin.Version}");
        Console.WriteLine($"Publisher: {result.Manifest.Plugin.PublisherId}");
        Console.WriteLine($"Package SHA-256: {result.PackageSha256}");
        Console.WriteLine($"Manifest SHA-256: {result.ManifestSha256}");
        Console.WriteLine($"Signature: {result.SignatureAlgorithm} ({result.PublisherKeyId})");
        Console.WriteLine($"Artifacts: {result.ArtifactPaths.Count}");
        return 0;
    }

    return Usage();
}
catch (Exception ex) when (ex is PluginPackageException or IOException or UnauthorizedAccessException or CryptographicException or ArgumentException or InvalidOperationException or FormatException or NotSupportedException)
{
    Console.Error.WriteLine($"Package operation failed: {ex.Message}");
    return 1;
}
