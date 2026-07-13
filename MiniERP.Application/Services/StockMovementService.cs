using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.StockMovement;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class StockMovementService : IStockMovementService
{
    private readonly IStockMovementRepository _movementRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StockMovementService(
        IStockMovementRepository movementRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork)
    {
        _movementRepository = movementRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<StockMovementDto>> GetAllAsync()
    {
        var movements = await _movementRepository.GetAllAsync();
        return movements.Select(m => new StockMovementDto
        {
            Id = m.Id,
            ProductId = m.ProductId,
            ProductName = m.Product?.Name ?? "Bilinmiyor",
            CustomerId = m.CustomerId,
            CustomerName = m.Customer?.Name,
            Type = m.Type,
            Quantity = m.Quantity,
            UnitPrice = m.UnitPrice,
            Description = m.Description,
            CreatedAt = m.CreatedAt
        });
    }

    public async Task<StockMovementDto> CreateAsync(CreateStockMovementDto dto)
    {
        var product = await _productRepository.GetByIdAsync(dto.ProductId);
        if (product == null)
            throw new NotFoundException("Ürün bulunamadı.");

        if (dto.Type == StockMovementType.Issue && product.CurrentStock < dto.Quantity)
            throw new BusinessRuleException(
                $"Yetersiz stok! (Mevcut: {product.CurrentStock}, İstenen: {dto.Quantity})");

        var movement = new StockMovement
        {
            ProductId = dto.ProductId,
            CustomerId = dto.CustomerId,
            Type = dto.Type,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice,
            Description = dto.Description
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _movementRepository.AddAsync(movement);

            if (dto.Type == StockMovementType.Entry)
                product.CurrentStock += dto.Quantity;
            else
                product.CurrentStock -= dto.Quantity;

            _productRepository.Update(product);
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        return new StockMovementDto
        {
            Id = movement.Id,
            ProductId = movement.ProductId,
            ProductName = product.Name,
            CustomerId = movement.CustomerId,
            Type = movement.Type,
            Quantity = movement.Quantity,
            UnitPrice = movement.UnitPrice,
            Description = movement.Description,
            CreatedAt = movement.CreatedAt
        };
    }
}
