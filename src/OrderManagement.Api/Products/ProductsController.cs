using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Products.CreateProduct;
using OrderManagement.Application.Products.GetProduct;

namespace OrderManagement.Api.Products
{
    [Route("api/products")]
    [ApiController]
    public sealed class ProductsController : ControllerBase
    {
        private readonly CreateProductHandler _createProductHandler;
        private readonly GetProductByIdHandler _getProductByIdHandler;
        public ProductsController(
            CreateProductHandler createProductHandler,
            GetProductByIdHandler getProductByIdHandler)
        {
            _createProductHandler = createProductHandler;
            _getProductByIdHandler = getProductByIdHandler;
        }

        [HttpPost]
        [ProducesResponseType<ProductResponse>(StatusCodes.Status201Created)]
        public async Task<ActionResult<ProductResponse>> CreateProduct(
            CreateProductRequest request,
            CancellationToken cancellationToken)
        {
            var command = new CreateProductCommand(
                request.Name,
                request.Price,
                request.StockQuantity);

            var response = await _createProductHandler.HandleAsync(command, cancellationToken);

            return CreatedAtAction(nameof(GetProductById), new {id = response.Id }, response);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductResponse>> GetProductById(Guid id, CancellationToken cancellationToken)
        {
            var response = await _getProductByIdHandler.HandleAsync(id, cancellationToken);
            
            if (response is null)
            {
                return NotFound();
            }

            return Ok(response);
        }
        
    }
}
