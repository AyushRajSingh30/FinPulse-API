using System.ComponentModel.DataAnnotations;
using leadtracker.Domain.Common;
using leadtracker.Domain.Entities;

namespace leadtracker.Application.DTOs.RequestDto
{
    public class CompanyRegisterDto
    {
        [Required(ErrorMessage = "User details are required.")]
        public UserCreateDto User { get; set; } = null!;

        [Required(ErrorMessage = "Company details are required.")]
        public CompanyCreateDto Company { get; set; } = null!;
    }

    public class CompanyCreateDto
    {
        [Required(ErrorMessage = "Company name is required.")]
        public string CompanyName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Company email is required.")]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string CompanyEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Company phone code is required.")]
        public string PhoneCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Company phone number is required.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required.")]
        public AddressDto Address { get; set; } = null!;
    }
}
