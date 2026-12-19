using AssetManagement.Data;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Repositories;

public sealed class CategoryRepository(ApplicationDbContext context)
    : Repository<Category>(context), ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> GetActiveAsync(
        CancellationToken cancellationToken = default)
        => await Query.Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public Task<Category?> GetByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim();

        return Query.SingleOrDefaultAsync(
            x => x.Name == normalized, cancellationToken);
    }

    public Task<int> GetAssetCountAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default)
        => Context.Assets.CountAsync(
            x => x.CategoryId == categoryId, cancellationToken);
}
