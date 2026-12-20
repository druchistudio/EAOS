using System.Security.Cryptography;
using System.Text;
using NSec.Cryptography;

namespace EAOS.PluginPackaging;

public static class PluginPackageSignatures
{
    public const string Ed25519 = "Ed25519";
    public const string EcdsaP256Sha256 = "ECDSA-P256-SHA256";
    public const string RsaPssSha256 = "RSA-PSS-SHA256";

    public static PluginPackageSignatureDocument Sign(
        ReadOnlySpan<byte> manifestBytes,
        string keyId,
        string algorithm,
        string privateKeyPem)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(privateKeyPem);
        if (keyId.Length > 128 || !System.Text.RegularExpressions.Regex.IsMatch(keyId, "^[A-Za-z0-9][A-Za-z0-9._:-]*$", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new PluginPackageException("Publisher key id is invalid.");
        var data = manifestBytes.ToArray();
        byte[] signature = algorithm switch
        {
            Ed25519 => SignEd25519(data, privateKeyPem),
            EcdsaP256Sha256 => SignEcdsa(data, privateKeyPem),
            RsaPssSha256 => SignRsa(data, privateKeyPem),
            _ => throw new PluginPackageException($"Unsupported signature algorithm '{algorithm}'.")
        };
        return new PluginPackageSignatureDocument
        {
            FormatVersion = "1.0",
            Algorithm = algorithm,
            KeyId = keyId,
            SignedManifestSha256 = Convert.ToHexStringLower(SHA256.HashData(data)),
            Signature = Convert.ToBase64String(signature)
        };
    }

    public static bool Verify(
        ReadOnlySpan<byte> manifestBytes,
        PluginPackageSignatureDocument envelope,
        string publicKeyPem)
    {
        if (envelope is null || envelope.FormatVersion != "1.0"
            || string.IsNullOrWhiteSpace(envelope.KeyId)
            || string.IsNullOrWhiteSpace(envelope.Algorithm)
            || string.IsNullOrWhiteSpace(envelope.Signature)
            || string.IsNullOrWhiteSpace(envelope.SignedManifestSha256)
            || envelope.KeyId.Length > 128
            || !System.Text.RegularExpressions.Regex.IsMatch(envelope.KeyId, "^[A-Za-z0-9][A-Za-z0-9._:-]*$", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            return false;
        byte[] signature;
        try { signature = Convert.FromBase64String(envelope.Signature); }
        catch (FormatException) { return false; }
        var data = manifestBytes.ToArray();
        var digest = Convert.ToHexStringLower(SHA256.HashData(data));
        if (envelope.SignedManifestSha256.Length != digest.Length
            || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(digest), Encoding.ASCII.GetBytes(envelope.SignedManifestSha256)))
            return false;
        try
        {
            return envelope.Algorithm switch
            {
                Ed25519 => VerifyEd25519(data, signature, publicKeyPem),
                EcdsaP256Sha256 => VerifyEcdsa(data, signature, publicKeyPem),
                RsaPssSha256 => VerifyRsa(data, signature, publicKeyPem),
                _ => false
            };
        }
        catch (CryptographicException) { return false; }
        catch (FormatException) { return false; }
        catch (ArgumentException) { return false; }
    }

    private static byte[] SignEd25519(byte[] data, string pem)
    {
        using var key = Key.Import(SignatureAlgorithm.Ed25519, Encoding.UTF8.GetBytes(pem), KeyBlobFormat.PkixPrivateKeyText);
        return SignatureAlgorithm.Ed25519.Sign(key, data);
    }

    private static bool VerifyEd25519(byte[] data, byte[] signature, string pem)
    {
        var key = PublicKey.Import(SignatureAlgorithm.Ed25519, Encoding.UTF8.GetBytes(pem), KeyBlobFormat.PkixPublicKeyText);
        return SignatureAlgorithm.Ed25519.Verify(key, data, signature);
    }

    private static byte[] SignEcdsa(byte[] data, string pem)
    {
        using var key = ECDsa.Create();
        key.ImportFromPem(pem);
        if (key.KeySize != 256)
            throw new PluginPackageException("ECDSA-P256-SHA256 requires a P-256 key.");
        return key.SignData(data, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
    }

    private static bool VerifyEcdsa(byte[] data, byte[] signature, string pem)
    {
        using var key = ECDsa.Create();
        key.ImportFromPem(pem);
        if (key.KeySize != 256)
            return false;
        return key.VerifyData(data, signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
    }

    private static byte[] SignRsa(byte[] data, string pem)
    {
        using var key = RSA.Create();
        key.ImportFromPem(pem);
        if (key.KeySize < 3072)
            throw new PluginPackageException("RSA-PSS-SHA256 requires a key of at least 3072 bits.");
        return key.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
    }

    private static bool VerifyRsa(byte[] data, byte[] signature, string pem)
    {
        using var key = RSA.Create();
        key.ImportFromPem(pem);
        if (key.KeySize < 3072)
            return false;
        return key.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
    }
}
