namespace EAOS.DruChi.Studio.Domain;

public sealed class StudioDomainException : Exception
{
    public StudioDomainException(string code, string message) : base(message) => Code = code;

    public string Code { get; }
}
