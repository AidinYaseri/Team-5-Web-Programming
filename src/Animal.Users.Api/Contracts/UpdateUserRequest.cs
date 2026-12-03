using System.ComponentModel.DataAnnotations;

namespace Animal.Users.Api.Contracts
{
    public sealed record UpdateUserRequest
    {
        [Required]
        [StringLength(100)]
        public string Name { get; init; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(254)]
        public string Email { get; init; } = string.Empty;

        [Required]
        [Phone]
        [StringLength(20)]
        public string PhoneNumber { get; init; } = string.Empty;
    }
}
