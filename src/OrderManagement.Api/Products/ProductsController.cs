using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Products.CreateProduct;
using OrderManagement.Application.Products.DeleteProduct;
using OrderManagement.Application.Products.GetProduct;
using OrderManagement.Application.Products.UpdateProduct;
using OrderManagement.Domain.Products;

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

        public ProductsController(
            CreateProductHandler createProductHandler,
            GetProductByIdHandler getProductByIdHandler,
            GetAllProductsHandler getAllProductsHandler,
            UpdateProductHandler updateProductHandler,
            DeleteProductHandler deleteProductHandler)
        {
            _createProductHandler = createProductHandler;
            _getProductByIdHandler = getProductByIdHandler;
            _getAllProductsHandler = getAllProductsHandler;
            _updateProductHandler = updateProductHandler;
            _deleteProductHandler = deleteProductHandler;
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

        [HttpGet]
        [ProducesResponseType<IReadOnlyList<ProductResponse>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<ProductResponse>>> GetAllProducts(CancellationToken cancellationToken)
        {
            var response = await _getAllProductsHandler.HandleAsync(cancellationToken);

            return Ok(response);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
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
            
            if(response is null)
            {
                return NotFound();
            }

            return Ok(response);
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteProduct(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var response = await _deleteProductHandler.HandleAsync(
                id,
                cancellationToken);

            if (!response)
            {
                return NotFound();
            }

            return NoContent();
        }
        
        
        
    }
}
