using System.Text;
using Clubs.Domain.Exceptions;

namespace Clubs.Domain.Entities;

/// <summary>A club with a display name and a canonical uniqueness key.</summary>
public sealed class Club
{
    /// <summary>Maximum display-name length in UTF-16 code units.</summary>
    public const int MaxNameLength = 100;
    /// <summary>Maximum canonical-name length, bounded for PostgreSQL unique indexing.</summary>
    public const int MaxNormalizedNameLength = 256;

    private Club() { }

    /// <summary>Creates a new active club from validated input.</summary>
    public Club(Guid id, string? name)
    {
        if (id == Guid.Empty) throw new ClubDomainException("Club ID must be nonzero.");
        var displayName = name?.Trim();
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > MaxNameLength || displayName.Any(char.IsControl))
            throw new ClubDomainException($"Club name must contain 1 to {MaxNameLength} characters.");
        string normalized;
        try { normalized = displayName.Normalize(NormalizationForm.FormKC).ToUpperInvariant(); }
        catch (ArgumentException) { throw new ClubDomainException("Club name contains invalid Unicode."); }
        if (normalized.Length > MaxNormalizedNameLength)
            throw new ClubDomainException("The normalized club name is too long.");
        Id = id;
        Name = displayName;
        NormalizedName = normalized;
        IsActive = true;
    }

    /// <summary>Unique club identifier.</summary>
    public Guid Id { get; private set; }
    /// <summary>Trimmed display name.</summary>
    public string Name { get; private set; } = string.Empty;
    /// <summary>Compatibility-normalized invariant uppercase uniqueness key.</summary>
    public string NormalizedName { get; private set; } = string.Empty;
    /// <summary>Whether the club is active.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Sets availability; repeating the current status is harmless.</summary>
    public void SetActive(bool isActive) => IsActive = isActive;
}
