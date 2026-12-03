using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Customers;
using OrderManagement.Application.Customers.CreateCustomer;
using OrderManagement.Application.Customers.GetCustomer;
using OrderManagement.Application.Orders;
using OrderManagement.Application.Orders.GetOrder;

namespace OrderManagement.Api.Customers;

[Authorize(Policy = "AdminOnly")]
[ApiController]
[Route("api/customers")]
public sealed class CustomersController : ControllerBase
{
    private readonly CreateCustomerHandler _createCustomerHandler;
    private readonly GetCustomerByIdHandler _getCustomerByIdHandler;
    private readonly GetAllCustomersHandler _getAllCustomersHandler;
    private readonly GetOrdersByCustomerIdHandler _getOrdersByCustomerIdHandler;
    private readonly ILogger<CustomersController> _logger;

    public CustomersController(
        CreateCustomerHandler createCustomerHandler,
        GetCustomerByIdHandler getCustomerByIdHandler,
        GetAllCustomersHandler getAllCustomersHandler,
        GetOrdersByCustomerIdHandler getOrdersByCustomerIdHandler,
        ILogger<CustomersController> logger)
    {
        _createCustomerHandler = createCustomerHandler;
        _getCustomerByIdHandler = getCustomerByIdHandler;
        _getAllCustomersHandler = getAllCustomersHandler;
        _getOrdersByCustomerIdHandler = getOrdersByCustomerIdHandler;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CustomerResponse>> CreateCustomer(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateCustomerCommand(
            request.Name,
            request.Email);

        var response = await _createCustomerHandler.HandleAsync(
            command,
            cancellationToken);

        _logger.LogInformation(
            "Customer {CustomerId} was created.",
            response.Id);

        return CreatedAtAction(
            nameof(GetCustomerById),
            new { id = response.Id },
            response);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> GetCustomerById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var response = await _getCustomerByIdHandler.HandleAsync(
            id,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet]
    [ProducesResponseType<PagedResponse<CustomerResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<CustomerResponse>>>
        GetAllCustomers(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = new GetCustomersQuery(
            pageNumber,
            pageSize,
            search);

        var response = await _getAllCustomersHandler.HandleAsync(
            query,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("{customerId:guid}/orders")]
    [ProducesResponseType<PagedResponse<OrderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<OrderResponse>>>
        GetOrdersByCustomerId(
            Guid customerId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = new GetOrdersQuery(
            pageNumber,
            pageSize);

        var response =
            await _getOrdersByCustomerIdHandler.HandleAsync(
                customerId,
                query,
                cancellationToken);

        return Ok(response);
    }
}