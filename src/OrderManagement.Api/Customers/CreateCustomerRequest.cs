using System.ComponentModel.DataAnnotations;

namespace OrderManagement.Api.Customers;

public sealed record CreateCustomerRequest(
    [Required(
        ErrorMessage = "Customer name is required.")]
    [StringLength(
        200,
        MinimumLength = 1,
        ErrorMessage = "Customer name must contain between 1 and 200 characters.")]
    string Name,

    [Required(
        ErrorMessage = "Customer email is required.")]
    [EmailAddress(
        ErrorMessage = "Customer email must be a valid email address.")]
    [StringLength(
        320,
        ErrorMessage = "Customer email cannot exceed 320 characters.")]
    string Email);