using OrderManagement.Application.Products;
using OrderManagement.Domain.Products;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace OrderManagement.Infrastructure.Persistence.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddProductAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        await _context.Products.AddAsync(
            product,
            cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<Product?> GetProductByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetAllProductsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .AsNoTracking()
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Product> Products, int TotalCount)> GetAllProductsPagedAsync(
        int pageNumber,
        int pagesize,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Products
                    .AsNoTracking()
                    .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(product => 
                                    EF.Functions.ILike(
                                        product.Name,
                                        $"%{search.Trim()}%"));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var products = await query
                        .OrderBy(product => product.Name)
                        .ThenBy(product => product.Id)
                        .Skip((pageNumber - 1) * pagesize)
                        .Take(pagesize)
                        .ToListAsync(cancellationToken);

        return (products, totalCount);
    }

    public async Task<Product?> GetProductForUpdateAsync(Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .FirstOrDefaultAsync(
                p => p.Id == id,
                cancellationToken);   
    }

    public void DeleteProduct(Product product)
    {
        _context.Products.Remove(product);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
    
}