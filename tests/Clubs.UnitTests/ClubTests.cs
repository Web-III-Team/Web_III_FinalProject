using System.Globalization;
using Clubs.Domain.Entities;
using Clubs.Domain.Exceptions;

namespace Clubs.UnitTests;

public sealed class ClubTests
{
    [Fact]
    public void Constructor_ValidName_PreservesTrimmedDisplayAndStartsActive()
    {
        var id = Guid.NewGuid();
        var club = new Club(id, "  Chess Club  ");
        Assert.Equal(id, club.Id);
        Assert.Equal("Chess Club", club.Name);
        Assert.Equal("CHESS CLUB", club.NormalizedName);
        Assert.True(club.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\n")]
    public void Constructor_MissingName_RejectsInput(string? name) =>
        Assert.Throws<ClubDomainException>(() => new Club(Guid.NewGuid(), name));

    [Fact]
    public void Constructor_NameLengthBoundary_Accepts100Rejects101()
    {
        Assert.Equal(100, new Club(Guid.NewGuid(), new string('a', 100)).Name.Length);
        Assert.Throws<ClubDomainException>(() => new Club(Guid.NewGuid(), new string('a', 101)));
    }

    [Fact]
    public void Constructor_EmptyId_RejectsInput() =>
        Assert.Throws<ClubDomainException>(() => new Club(Guid.Empty, "Chess"));

    [Fact]
    public void Constructor_CaseAndCompatibilityVariants_ShareUniquenessKey()
    {
        var plain = new Club(Guid.NewGuid(), "Chess");
        var variant = new Club(Guid.NewGuid(), " ｃｈｅｓｓ ");
        Assert.Equal(plain.NormalizedName, variant.NormalizedName);
        Assert.Equal("ｃｈｅｓｓ", variant.Name);
    }

    [Fact]
    public void Constructor_ComposedAndDecomposedUnicode_ShareUniquenessKey()
    {
        Assert.Equal(new Club(Guid.NewGuid(), "Caf\u00e9").NormalizedName,
            new Club(Guid.NewGuid(), "Cafe\u0301").NormalizedName);
    }

    [Fact]
    public void Constructor_TurkishCurrentCulture_NormalizationRemainsInvariant()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Assert.Equal("INDIE", new Club(Guid.NewGuid(), "indie").NormalizedName);
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Fact]
    public void Constructor_InvalidUnicode_RejectsInput() =>
        Assert.Throws<ClubDomainException>(() => new Club(Guid.NewGuid(), "broken\ud800"));

    [Theory]
    [InlineData("Chess\0Club")]
    [InlineData("Chess\nClub")]
    [InlineData("Chess\tClub")]
    public void Constructor_InternalControlCharacter_RejectsInput(string name) =>
        Assert.Throws<ClubDomainException>(() => new Club(Guid.NewGuid(), name));

    [Fact]
    public void Constructor_OuterWhitespace_TrimsBeforeValidation()
    {
        var club = new Club(Guid.NewGuid(), "\t Chess \r\n");
        Assert.Equal("Chess", club.Name);
        Assert.Equal("CHESS", club.NormalizedName);
    }

    [Fact]
    public void Constructor_ExcessiveCompatibilityExpansion_RejectsInput() =>
        Assert.Throws<ClubDomainException>(() => new Club(Guid.NewGuid(), new string('\ufdfa', 100)));
}
