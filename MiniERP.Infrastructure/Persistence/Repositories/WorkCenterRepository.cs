using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class WorkCenterRepository : IWorkCenterRepository
{
    private readonly ApplicationDbContext _context;

    public WorkCenterRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<WorkCenter>> GetAllAsync() =>
        await _context.WorkCenters.OrderBy(w => w.Code).ToListAsync();

    public async Task<WorkCenter?> GetByIdAsync(Guid id) =>
        await _context.WorkCenters.FirstOrDefaultAsync(w => w.Id == id);

    public async Task<WorkCenter?> GetByCodeAsync(string code) =>
        await _context.WorkCenters.FirstOrDefaultAsync(w => w.Code == code);

    public async Task AddAsync(WorkCenter workCenter) =>
        await _context.WorkCenters.AddAsync(workCenter);

    public void Update(WorkCenter workCenter) =>
        _context.WorkCenters.Update(workCenter);

    public void Delete(WorkCenter workCenter) =>
        _context.WorkCenters.Remove(workCenter);
}
