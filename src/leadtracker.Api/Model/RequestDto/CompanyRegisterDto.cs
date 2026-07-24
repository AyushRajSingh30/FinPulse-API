using System.ComponentModel.DataAnnotations;
using leadtracker.Api.Common;

namespace LeadTracker.Model.RequestDto
{
    public class CompanyRegisterDto
    {
        // Primary User Details
        [Required(ErrorMessage = AppMessage.FirstNameRequired)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.LastNameRequired)]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.EmailRequired)]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Designation is required.")]
        public string Designation { get; set; } = string.Empty;

        public string? PhoneCode { get; set; }
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = AppMessage.PasswordRequired)]
        [MinLength(6, ErrorMessage = AppMessage.PasswordMinLength)]
        public string Password { get; set; } = string.Empty;

        // Company Details
        [Required(ErrorMessage = "Company name is required.")]
        public string CompanyName { get; set; } = string.Empty;

        public string? GstNumber { get; set; }

        [Required(ErrorMessage = "Company email is required.")]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string CompanyEmail { get; set; } = string.Empty;

        public string? CompanyPhoneCode { get; set; }
        public string? CompanyPhoneNumber { get; set; }

        // Address Details
        [Required(ErrorMessage = "Street 1 is required.")]
        public string Street1 { get; set; } = string.Empty;

        public string? Street2 { get; set; }
        public string? Landmark { get; set; }

        [Required(ErrorMessage = "City is required.")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "State is required.")]
        public string State { get; set; } = string.Empty;

        [Required(ErrorMessage = "Pincode is required.")]
        public string PinCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Country is required.")]
        public string Country { get; set; } = string.Empty;

        [Required(ErrorMessage = "Currency is required.")]
        public string Currency { get; set; } = string.Empty;
    }
}
