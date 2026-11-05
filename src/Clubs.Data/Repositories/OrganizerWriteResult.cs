namespace Clubs.Data.Repositories;

/// <summary>Expected outcomes of an atomic organizer assignment.</summary>
public enum OrganizerWriteResult
{
    /// <summary>The assignment was created.</summary>
    Added,
    /// <summary>The exact club/organizer pair already exists.</summary>
    Duplicate,
    /// <summary>The locally referenced club does not exist.</summary>
    ClubNotFound
}
