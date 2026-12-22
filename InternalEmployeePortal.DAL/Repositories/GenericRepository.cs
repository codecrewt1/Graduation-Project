using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using InternalEmployeePortal.DAL.Data;

namespace InternalEmployeePortal.DAL.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    private readonly ApplicationDbContext _context;
    private readonly DbSet<T> _dbSet;

    public GenericRepository(ApplicationDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public Task<T?> GetByIdAsync(object id) => _dbSet.FindAsync(id).AsTask();

    public Task<List<T>> GetAllAsync() => _dbSet.AsNoTracking().ToListAsync();

    public Task<List<T>> FindAllAsync(Expression<Func<T, bool>> predicate) =>
        _dbSet.AsNoTracking().Where(predicate).ToListAsync();

    public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate) =>
        _dbSet.FirstOrDefaultAsync(predicate);

    public Task<List<T>> FindAllWithIncludesAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object?>>[] includes) =>
        ApplyIncludes(_dbSet.AsNoTracking().Where(predicate), includes).ToListAsync();

    public Task<T?> FirstOrDefaultWithIncludesAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object?>>[] includes) =>
        ApplyIncludes(_dbSet.Where(predicate), includes).FirstOrDefaultAsync();

    public Task<T?> FirstOrDefaultWithPathAsync(Expression<Func<T, bool>> predicate, params string[] includePaths) =>
        ApplyPathIncludes(_dbSet.AsNoTracking().Where(predicate), includePaths).FirstOrDefaultAsync();

    public async Task<(List<T> Items, int TotalCount)> GetPagedAsync(
        Expression<Func<T, bool>>? predicate,
        int page,
        int pageSize,
        Expression<Func<T, object>> orderBy,
        bool descending,
        params Expression<Func<T, object?>>[] includes)
    {
        var filtered = predicate != null ? _dbSet.Where(predicate) : _dbSet;
        var totalCount = await filtered.CountAsync();

        IQueryable<T> result = _dbSet.AsNoTracking();
        if (predicate != null)
        {
            result = result.Where(predicate);
        }
        foreach (var include in includes)
        {
            result = result.Include(include);
        }
        result = descending ? result.OrderByDescending(orderBy) : result.OrderBy(orderBy);

        var items = await result
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

    public async Task AddRangeAsync(IEnumerable<T> entities) => await _dbSet.AddRangeAsync(entities);

    public void Update(T entity) => _dbSet.Update(entity);

    private static IQueryable<T> ApplyIncludes(IQueryable<T> query, Expression<Func<T, object?>>[] includes)
    {
        foreach (var include in includes)
        {
            query = query.Include(include);
        }
        return query;
    }

    private static IQueryable<T> ApplyPathIncludes(IQueryable<T> query, string[] includePaths)
    {
        foreach (var path in includePaths)
        {
            query = query.Include(path);
        }
        return query;
    }

}
