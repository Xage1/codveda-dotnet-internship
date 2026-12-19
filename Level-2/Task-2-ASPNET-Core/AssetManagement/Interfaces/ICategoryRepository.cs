using AssetManagement.Models;

namespace AssetManagement.Interfaces;

public interface ICategoryRepository : IRepository<Category>
{
    Task<IReadOnlyList<Category>> GetActiveAsync(
        CancellationToken cancellationToken = default);

    Task<Category?> GetByNameAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task<int> GetAssetCountAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default);
}
