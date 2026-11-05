using Clubs.Domain.Entities;
using Clubs.Domain.Exceptions;

namespace Clubs.UnitTests;

public sealed class ClubManagementTests
{
    [Fact]
    public void SetActive_RepeatedChanges_PreserveClubIdentityAndName()
    {
        var club = new Club(Guid.NewGuid(), "Chess");
        club.SetActive(false);
        club.SetActive(false);
        Assert.False(club.IsActive);
        club.SetActive(true);
        club.SetActive(true);
        Assert.True(club.IsActive);
        Assert.Equal("Chess", club.Name);
        Assert.Equal("CHESS", club.NormalizedName);
    }

    [Fact]
    public void OrganizerAssignment_ValidIds_PreservesBothReferences()
    {
        var clubId = Guid.NewGuid();
        var organizerId = Guid.NewGuid();
        var assignment = new ClubOrganizer(clubId, organizerId);
        Assert.Equal(clubId, assignment.ClubId);
        Assert.Equal(organizerId, assignment.OrganizerId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OrganizerAssignment_EmptyReference_RejectsInput(bool emptyClub)
    {
        Assert.Throws<ClubDomainException>(() => new ClubOrganizer(
            emptyClub ? Guid.Empty : Guid.NewGuid(), emptyClub ? Guid.NewGuid() : Guid.Empty));
    }
}
