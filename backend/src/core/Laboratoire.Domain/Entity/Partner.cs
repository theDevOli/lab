using System.ComponentModel.DataAnnotations;

namespace Laboratoire.Domain.Entity;

public class Partner
{
    [Required]
    public Guid? PartnerId { get; set; }
    [Required]
    public Guid? OfficeId { get; set; }
    [Required]
    public Guid? UserId { get; set; }
    [Required]
    public string? PartnerName { get; set; }
    [Required]
    public string? PartnerPhone { get; set; }
    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != this.GetType())
            return false;

        Partner other = (Partner)obj;

        return other.PartnerId == this.PartnerId
        && other.OfficeId == this.OfficeId
        && other.PartnerName == this.PartnerName;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(PartnerName,OfficeId, PartnerId);
    }

    // The username is generated from the partner's name when the user is saved.
    public User CreateUser()
    => new() { RoleId = Role.PartnerRoleId, IsActive = true };
}
