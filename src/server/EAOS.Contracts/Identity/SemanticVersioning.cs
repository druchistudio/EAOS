using System.Globalization;
using System.Numerics;

namespace EAOS.Contracts.Identity;

/// <summary>
/// Semantic Version 2.0.0 core, prerelease, and build metadata.
/// Major, minor, and patch are non-negative integers of unbounded magnitude.
/// They are not limited to <see cref="int.MaxValue"/> and are never truncated.
/// Precedence compares those components numerically, then prerelease identifiers.
/// A prerelease is lower than its release. Build metadata does not affect precedence.
/// <see cref="Equals(SemanticVersion)"/> includes build metadata, so version identity
/// and precedence are not the same question.
/// </summary>
public sealed class SemanticVersion : IEquatable<SemanticVersion>, IComparable<SemanticVersion>
{
    private readonly string[] _prerelease;

    private SemanticVersion(BigInteger major, BigInteger minor, BigInteger patch, string[] prerelease, string? build)
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        _prerelease = prerelease;
        Build = build;
    }

    public BigInteger Major { get; }
    public BigInteger Minor { get; }
    public BigInteger Patch { get; }
    public IReadOnlyList<string> Prerelease => Array.AsReadOnly(_prerelease);
    public string? Build { get; }
    public bool IsPrerelease => _prerelease.Length > 0;

    public static SemanticVersion Parse(string? text) => Parse(text, "Version");

    public static int Compare(SemanticVersion left, SemanticVersion right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        var major = left.Major.CompareTo(right.Major);
        if (major != 0)
            return major;
        var minor = left.Minor.CompareTo(right.Minor);
        if (minor != 0)
            return minor;
        var patch = left.Patch.CompareTo(right.Patch);
        if (patch != 0)
            return patch;
        return ComparePrerelease(left._prerelease, right._prerelease);
    }

    public int CompareTo(SemanticVersion? other)
    {
        if (other is null)
            return 1;
        return Compare(this, other);
    }

    public bool Equals(SemanticVersion? other) =>
        other is not null
        && Major == other.Major
        && Minor == other.Minor
        && Patch == other.Patch
        && Build == other.Build
        && _prerelease.AsSpan().SequenceEqual(other._prerelease);

    public override bool Equals(object? obj) => Equals(obj as SemanticVersion);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Major);
        hash.Add(Minor);
        hash.Add(Patch);
        hash.Add(Build);
        foreach (var identifier in _prerelease)
            hash.Add(identifier);
        return hash.ToHashCode();
    }

    public override string ToString()
    {
        var version = $"{Major}.{Minor}.{Patch}";
        if (_prerelease.Length > 0)
            version += "-" + string.Join('.', _prerelease);
        if (Build is not null)
            version += "+" + Build;
        return version;
    }

    public static bool operator ==(SemanticVersion? left, SemanticVersion? right) => Equals(left, right);
    public static bool operator !=(SemanticVersion? left, SemanticVersion? right) => !Equals(left, right);

    internal static SemanticVersion Core(BigInteger major, BigInteger minor, BigInteger patch)
    {
        if (major.Sign < 0 || minor.Sign < 0 || patch.Sign < 0)
            throw new ArgumentOutOfRangeException(nameof(major), "Semantic version components cannot be negative.");
        return new SemanticVersion(major, minor, patch, [], null);
    }

    internal static SemanticVersion Parse(string? text, string concept)
    {
        var input = text?.Trim() ?? "";
        if (input.Length is < 5 or > IdentityLimits.SemanticVersionMaxLength)
            throw Invalid(concept);
        var index = 0;
        var major = ReadCoreNumber(input, ref index, concept);
        if (!Consume(input, ref index, '.'))
            throw Invalid(concept);
        var minor = ReadCoreNumber(input, ref index, concept);
        if (!Consume(input, ref index, '.'))
            throw Invalid(concept);
        var patch = ReadCoreNumber(input, ref index, concept);

        string[] prerelease = [];
        if (index < input.Length && input[index] == '-')
        {
            index++;
            prerelease = ReadIdentifiers(input, ref index, allowNumericLeadingZeros: false, concept);
        }

        string? build = null;
        if (index < input.Length && input[index] == '+')
        {
            index++;
            build = string.Join('.', ReadIdentifiers(input, ref index, allowNumericLeadingZeros: true, concept));
        }

        if (index != input.Length)
            throw Invalid(concept);
        return new SemanticVersion(major, minor, patch, prerelease, build);
    }

    private static int ComparePrerelease(string[] left, string[] right)
    {
        if (left.Length == 0 && right.Length == 0)
            return 0;
        if (left.Length == 0)
            return 1;
        if (right.Length == 0)
            return -1;

        var count = Math.Min(left.Length, right.Length);
        for (var i = 0; i < count; i++)
        {
            var comparison = CompareIdentifier(left[i], right[i]);
            if (comparison != 0)
                return comparison;
        }

        return left.Length.CompareTo(right.Length);
    }

    private static int CompareIdentifier(string left, string right)
    {
        var leftNumeric = IsDigits(left);
        var rightNumeric = IsDigits(right);
        if (leftNumeric && rightNumeric)
            return CompareNumeric(left, right);
        if (leftNumeric)
            return -1;
        if (rightNumeric)
            return 1;
        return string.CompareOrdinal(left, right);
    }

    private static int CompareNumeric(string left, string right)
    {
        var length = left.Length.CompareTo(right.Length);
        return length != 0 ? length : string.CompareOrdinal(left, right);
    }

    private static BigInteger ReadCoreNumber(string text, ref int index, string concept)
    {
        if (index >= text.Length || text[index] is < '0' or > '9')
            throw Invalid(concept);
        if (text[index] == '0')
        {
            index++;
            if (index < text.Length && text[index] is >= '0' and <= '9')
                throw Invalid(concept);
            return BigInteger.Zero;
        }

        var start = index;
        while (index < text.Length && text[index] is >= '0' and <= '9')
            index++;
        return BigInteger.Parse(text.AsSpan(start, index - start), NumberStyles.None, CultureInfo.InvariantCulture);
    }

    private static string[] ReadIdentifiers(string text, ref int index, bool allowNumericLeadingZeros, string concept)
    {
        var identifiers = new List<string>();
        while (true)
        {
            var start = index;
            while (index < text.Length && IsIdentifierCharacter(text[index]))
                index++;
            if (index == start)
                throw Invalid(concept);
            var token = text[start..index];
            if (!allowNumericLeadingZeros && IsDigits(token) && token.Length > 1 && token[0] == '0')
                throw Invalid(concept);
            identifiers.Add(token);
            if (index < text.Length && text[index] == '.')
            {
                index++;
                continue;
            }

            break;
        }

        return identifiers.ToArray();
    }

    private static bool Consume(string text, ref int index, char expected)
    {
        if (index >= text.Length || text[index] != expected)
            return false;
        index++;
        return true;
    }

    private static bool IsIdentifierCharacter(char character) =>
        character is (>= '0' and <= '9') or (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or '-';

    private static bool IsDigits(string value)
    {
        foreach (var character in value)
        {
            if (character is < '0' or > '9')
                return false;
        }

        return value.Length > 0;
    }

    private static ArgumentException Invalid(string concept) =>
        new($"{concept} must be a semantic version: major.minor.patch with an optional prerelease and build.", "text");
}

public enum SemanticVersionOperator
{
    Equal,
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual
}

/// <summary>One structured comparison. Satisfaction uses semantic precedence, not the version text.</summary>
public readonly struct SemanticVersionConstraint : IEquatable<SemanticVersionConstraint>
{
    public SemanticVersionConstraint(SemanticVersionOperator @operator, SemanticVersion version)
    {
        if (!Enum.IsDefined(@operator))
            throw new ArgumentException("Version operator is not valid.", nameof(@operator));
        ArgumentNullException.ThrowIfNull(version);
        Operator = @operator;
        Version = version;
    }

    public SemanticVersionOperator Operator { get; }
    public SemanticVersion Version { get; }

    public bool IsSatisfiedBy(SemanticVersion candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        var comparison = SemanticVersion.Compare(candidate, Version);
        return Operator switch
        {
            SemanticVersionOperator.Equal => comparison == 0,
            SemanticVersionOperator.GreaterThan => comparison > 0,
            SemanticVersionOperator.GreaterThanOrEqual => comparison >= 0,
            SemanticVersionOperator.LessThan => comparison < 0,
            SemanticVersionOperator.LessThanOrEqual => comparison <= 0,
            _ => throw new ArgumentException("Version operator is not valid.")
        };
    }

    public bool Equals(SemanticVersionConstraint other) => Operator == other.Operator && Version == other.Version;
    public override bool Equals(object? obj) => obj is SemanticVersionConstraint other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Operator, Version);
    public static bool operator ==(SemanticVersionConstraint left, SemanticVersionConstraint right) => left.Equals(right);
    public static bool operator !=(SemanticVersionConstraint left, SemanticVersionConstraint right) => !left.Equals(right);
}

/// <summary>
/// Space-separated semantic version constraints combined with AND.
/// Caret and tilde expand to an inclusive lower bound and an exclusive numeric upper bound.
/// Upper bounds use arbitrary-precision increment and do not overflow.
/// <list type="bullet">
/// <item><description>^1.2.3 is &gt;=1.2.3 and &lt;2.0.0. A non-zero major advances to the next major.</description></item>
/// <item><description>^0.2.3 is &gt;=0.2.3 and &lt;0.3.0. Major 0 with a non-zero minor advances to the next minor.</description></item>
/// <item><description>^0.0.3 is &gt;=0.0.3 and &lt;0.0.4. Major 0 and minor 0 advance to the next patch.</description></item>
/// <item><description>~major.minor.patch is &gt;=major.minor.patch and &lt;major.(minor+1).0 for every major, including zero. ~1.2.3 is &lt;1.3.0, ~0.2.3 is &lt;0.3.0, and ~0.0.3 is &lt;0.1.0.</description></item>
/// </list>
/// The owner confirmed this next-minor tilde rule on 3 December 2026. Caret rules are unchanged: ^0.0.3 remains &lt;0.0.4.
/// A tilde range has no highest included patch: every patch at or above the declared patch and below the next minor is included.
/// A prerelease satisfies the range only when a constraint names a prerelease of that same major.minor.patch.
/// The lower bound stays inclusive and keeps a prerelease when the declared version has one.
/// Alternative ranges (||), commas, wildcards, and partial versions are rejected.
/// An inverted range such as &gt;2.0.0 &lt;1.0.0 is a valid AND that matches no version. It is not rejected.
/// </summary>
public sealed class SemanticVersionRange
{
    private readonly SemanticVersionConstraint[] _constraints;

    private SemanticVersionRange(string declaredText, SemanticVersionConstraint[] constraints)
    {
        DeclaredText = declaredText;
        _constraints = constraints;
    }

    public string DeclaredText { get; }
    public IReadOnlyList<SemanticVersionConstraint> Constraints => Array.AsReadOnly(_constraints);

    public static SemanticVersionRange Parse(string? text)
    {
        var input = text?.Trim() ?? "";
        if (input.Length is 0 or > IdentityLimits.SemanticVersionMaxLength * 4)
            throw new ArgumentException("Version range is required.", nameof(text));
        if (input.Contains("||", StringComparison.Ordinal) || input.Contains(',', StringComparison.Ordinal))
            throw new ArgumentException("Version range must be space-separated comparisons. Alternative ranges are not part of this contract.", nameof(text));

        var constraints = new List<SemanticVersionConstraint>();
        foreach (var token in input.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            AddToken(token, constraints);
        if (constraints.Count == 0)
            throw new ArgumentException("Version range is required.", nameof(text));
        return new SemanticVersionRange(input, constraints.ToArray());
    }

    public bool IsSatisfiedBy(SemanticVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        if (version.IsPrerelease && !HasPrereleaseConstraintFor(version))
            return false;
        foreach (var constraint in _constraints)
        {
            if (!constraint.IsSatisfiedBy(version))
                return false;
        }

        return true;
    }

    private bool HasPrereleaseConstraintFor(SemanticVersion version)
    {
        foreach (var constraint in _constraints)
        {
            var boundary = constraint.Version;
            if (boundary.IsPrerelease
                && boundary.Major == version.Major
                && boundary.Minor == version.Minor
                && boundary.Patch == version.Patch)
                return true;
        }

        return false;
    }

    private static void AddToken(string token, List<SemanticVersionConstraint> constraints)
    {
        if (TryTakePrefix(token, "^", out var caret))
        {
            var version = SemanticVersion.Parse(caret, "Version range");
            constraints.Add(new SemanticVersionConstraint(SemanticVersionOperator.GreaterThanOrEqual, version));
            constraints.Add(new SemanticVersionConstraint(SemanticVersionOperator.LessThan, CaretUpper(version)));
            return;
        }

        if (TryTakePrefix(token, "~", out var tilde))
        {
            var version = SemanticVersion.Parse(tilde, "Version range");
            constraints.Add(new SemanticVersionConstraint(SemanticVersionOperator.GreaterThanOrEqual, version));
            constraints.Add(new SemanticVersionConstraint(SemanticVersionOperator.LessThan, TildeUpper(version)));
            return;
        }

        var (op, raw) = SplitOperator(token);
        constraints.Add(new SemanticVersionConstraint(op, SemanticVersion.Parse(raw, "Version range")));
    }

    private static SemanticVersion CaretUpper(SemanticVersion version)
    {
        if (version.Major > 0)
            return BumpMajor(version.Major);
        if (version.Minor > 0)
            return BumpMinor(0, version.Minor);
        return BumpPatch(0, 0, version.Patch);
    }

    private static SemanticVersion TildeUpper(SemanticVersion version) =>
        BumpMinor(version.Major, version.Minor);

    private static SemanticVersion BumpMajor(BigInteger major) =>
        SemanticVersion.Core(major + BigInteger.One, BigInteger.Zero, BigInteger.Zero);

    private static SemanticVersion BumpMinor(BigInteger major, BigInteger minor) =>
        SemanticVersion.Core(major, minor + BigInteger.One, BigInteger.Zero);

    private static SemanticVersion BumpPatch(BigInteger major, BigInteger minor, BigInteger patch) =>
        SemanticVersion.Core(major, minor, patch + BigInteger.One);

    private static (SemanticVersionOperator Operator, string Version) SplitOperator(string token)
    {
        if (token.StartsWith(">=", StringComparison.Ordinal))
            return (SemanticVersionOperator.GreaterThanOrEqual, token[2..].Trim());
        if (token.StartsWith("<=", StringComparison.Ordinal))
            return (SemanticVersionOperator.LessThanOrEqual, token[2..].Trim());
        if (token.StartsWith("==", StringComparison.Ordinal))
            return (SemanticVersionOperator.Equal, token[2..].Trim());
        if (token.StartsWith(">", StringComparison.Ordinal))
            return (SemanticVersionOperator.GreaterThan, token[1..].Trim());
        if (token.StartsWith("<", StringComparison.Ordinal))
            return (SemanticVersionOperator.LessThan, token[1..].Trim());
        if (token.StartsWith("=", StringComparison.Ordinal))
            return (SemanticVersionOperator.Equal, token[1..].Trim());
        return (SemanticVersionOperator.Equal, token);
    }

    private static bool TryTakePrefix(string token, string prefix, out string rest)
    {
        if (!token.StartsWith(prefix, StringComparison.Ordinal))
        {
            rest = "";
            return false;
        }

        rest = token[prefix.Length..].Trim();
        return true;
    }
}
