using System.ComponentModel.DataAnnotations;

namespace Laboratoire.Domain.Entity;

public class Client
{
    // The client that holds the protocols reserved before the real client is known.
    public const string SpotTaxId = "00000000000";

    [Required]
    public Guid? ClientId { get; set; }
    [Required]
    public Guid? UserId { get; set; }
    [Required]
    public string? ClientName { get; set; }
    [Required]
    public string? ClientTaxId { get; set; }
    [EmailAddress]
    public string? ClientEmail { get; set; }
    [RegularExpression(@"^(\(?\d{2}\)?\s?)?\d{5}-?\d{4}$")]
    public string? ClientPhone { get; set; }

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != this.GetType()) return false;
        var other = obj as Client;
        return this.ClientTaxId == other?.ClientTaxId &&
        this.ClientEmail == other?.ClientEmail;
    }

    public override int GetHashCode()
    => HashCode.Combine(this.ClientTaxId, this.ClientId);

    // A client signs in with the tax id, so changing it renames the user.
    public User CreateUser()
    => new() { RoleId = Role.ClientRoleId, Username = ClientTaxId, IsActive = true };

    public bool HasSameTaxId(Client other)
    => ClientTaxId == other.ClientTaxId;
}
