using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Common.Models;
using OrderManagement.Application.Products;
using OrderManagement.Application.Products.CreateProduct;
using OrderManagement.Application.Products.DeleteProduct;
using OrderManagement.Application.Products.GetProduct;
using OrderManagement.Application.Products.UpdateProduct;
using Microsoft.AspNetCore.Authorization;

namespace OrderManagement.Api.Products
{
    [Route("api/products")]
    [ApiController]
    public sealed class ProductsController : ControllerBase
    {
        private readonly CreateProductHandler _createProductHandler;
        private readonly GetProductByIdHandler _getProductByIdHandler;
        private readonly GetAllProductsHandler _getAllProductsHandler;
        private readonly UpdateProductHandler _updateProductHandler;
        private readonly DeleteProductHandler _deleteProductHandler;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(
            CreateProductHandler createProductHandler,
            GetProductByIdHandler getProductByIdHandler,
            GetAllProductsHandler getAllProductsHandler,
            UpdateProductHandler updateProductHandler,
            DeleteProductHandler deleteProductHandler,
            ILogger<ProductsController> logger)
        {
            _createProductHandler = createProductHandler;
            _getProductByIdHandler = getProductByIdHandler;
            _getAllProductsHandler = getAllProductsHandler;
            _updateProductHandler = updateProductHandler;
            _deleteProductHandler = deleteProductHandler;
            _logger = logger;
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpPost]
        [ProducesResponseType<ProductResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<ProductResponse>> CreateProduct(
            CreateProductRequest request,
            CancellationToken cancellationToken)
        {
            var command = new CreateProductCommand(
                request.Name,
                request.Price,
                request.StockQuantity);

            var response = await _createProductHandler.HandleAsync(command, cancellationToken);

            _logger.LogInformation("Product {ProductId} was created.", response.Id);

            return CreatedAtAction(nameof(GetProductById), new {id = response.Id }, response);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductResponse>> GetProductById(Guid id, CancellationToken cancellationToken)
        {
            var response = await _getProductByIdHandler.HandleAsync(id, cancellationToken);
            
            return Ok(response);
        }

        [HttpGet]
        [ProducesResponseType<PagedResponse<ProductResponse>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResponse<ProductResponse>>> GetAllProducts(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            CancellationToken cancellationToken = default)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = new GetProductsQuery(
                pageNumber,
                pageSize,
                search);

            var response = await _getAllProductsHandler.HandleAsync(
                query,
                cancellationToken);

            return Ok(response);
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpPut("{id:guid}")]
        [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductResponse>> UpdateProduct(
            Guid id,
            UpdateProductRequest request,
            CancellationToken cancellationToken = default)
        {
            var command = new UpdateProductCommand(
                id,
                request.Name,
                request.Price,
                request.StockQuantity);
            
            var response = await _updateProductHandler.HandleAsync(
                command,
                cancellationToken);

            _logger.LogInformation("Product {ProductId} was updated.", response.Id);
            
            return Ok(response);
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteProduct(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            await _deleteProductHandler.HandleAsync(
                id,
                cancellationToken);

            _logger.LogInformation("Product {ProductId} was deleted.", id);

            return NoContent();
        }
        
        
        
    }
}
