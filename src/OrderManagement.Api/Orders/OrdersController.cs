using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Orders;
using OrderManagement.Application.Orders.PlaceOrder;
using OrderManagement.Application.Orders.GetOrder;
using OrderManagement.Application.Orders.CancelOrder;
using OrderManagement.Application.Common.Models;

namespace OrderManagement.Api.Orders;

[Authorize(Policy = "AdminOnly")]
[ApiController]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly GetOrderByIdHandler _getOrderByIdHandler;
    private readonly GetAllOrdersHandler _getAllOrdersHandler;
    private readonly PlaceOrderHandler _placeOrderHandler;
    private readonly CancelOrderHandler _cancelOrderHandler;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        GetOrderByIdHandler getOrderByIdHandler,
        GetAllOrdersHandler getAllOrdersHandler,
        PlaceOrderHandler placeOrderHandler,
        CancelOrderHandler cancelOrderHandler,
        ILogger<OrdersController> logger)
    {
        _getOrderByIdHandler = getOrderByIdHandler;
        _getAllOrdersHandler = getAllOrdersHandler;
        _placeOrderHandler = placeOrderHandler;
        _cancelOrderHandler = cancelOrderHandler;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> PlaceOrder(
        PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        var command = new PlaceOrderCommand(
            request.CustomerId,
            request.Items
                .Select(item => new PlaceOrderItem(
                    item.ProductId,
                    item.Quantity))
                .ToList());

        var response = await _placeOrderHandler.HandleAsync(
            command,
            cancellationToken);

        _logger.LogInformation(
            "Order {OrderId} was placed for customer {CustomerId}.",
            response.Id,
            response.CustomerId);

        return CreatedAtAction(
            nameof(GetOrderById),
            new { id = response.Id },
            response);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsResponse>> GetOrderById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var response = await _getOrderByIdHandler.HandleAsync(
            id,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet]
    [ProducesResponseType<PagedResponse<OrderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<OrderResponse>>>
        GetAllOrders(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = new GetOrdersQuery(
            pageNumber,
            pageSize);

        var response = await _getAllOrdersHandler.HandleAsync(
            query,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> CancelOrder(
        Guid id,
        CancellationToken cancellationToken)
    {
        var command = new CancelOrderCommand(id);

        var response = await _cancelOrderHandler.HandleAsync(
            command,
            cancellationToken);

        _logger.LogInformation(
            "Order {OrderId} has cancellation status {OrderStatus}.",
            response.Id,
            response.Status);

        return Ok(response);
    }
}