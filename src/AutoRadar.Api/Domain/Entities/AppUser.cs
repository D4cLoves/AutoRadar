using Microsoft.AspNetCore.Identity;

namespace AutoRadar.Api.Domain.Entities;

public class AppUser : IdentityUser<Guid>
{
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
