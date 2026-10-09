using taskmanager.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class CompanyUpdateDetailsDto
    {
        public string? CompanyName { get; set; }

        [EmailAddress]
        public string? CompanyEmail { get; set; }

        public string? PhoneCode { get; set; }

        public string? PhoneNumber { get; set; }

        public string? LogoUrl { get; set; }
 
        public AddressDto? Address { get; set; }
    }
}
