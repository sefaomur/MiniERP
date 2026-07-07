using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.StockMovement;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class StockMovementService : IStockMovementService
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _stockMovementRepository;

    public StockMovementService(IProductRepository productRepository, IStockMovementRepository stockMovementRepository)
    {
        _productRepository = productRepository;
        _stockMovementRepository = stockMovementRepository;
    }

    public async Task CreateMovementAsync(CreateStockMovementDto dto)
    {
        if (dto.Quantity <= 0)
            throw new Exception("Miktar 0'dan büyük olmalıdır.");

        // 1. İşlem yapılacak ürünü bul
        var product = await _productRepository.GetByIdAsync(dto.ProductId);
        if (product == null)
            throw new Exception("Ürün bulunamadı.");

        // 2. İş Kuralı: Stok Kontrolü
        if (dto.Type == MovementType.Out)
        {
            if (product.CurrentStock < dto.Quantity)
                throw new Exception($"Yetersiz stok! Mevcut stok: {product.CurrentStock}, İstenen: {dto.Quantity}");
            
            product.CurrentStock -= dto.Quantity; 
        }
        else if (dto.Type == MovementType.In)
        {
            product.CurrentStock += dto.Quantity; 
        }

        // 3. Stok Hareketi (Log) kaydını oluştur
        var movement = new StockMovement
        {
            ProductId = dto.ProductId,
            Type = dto.Type,
            Quantity = dto.Quantity,
            Description = dto.Description
        };

        await _stockMovementRepository.AddAsync(movement);

        // 4. TRANSACTION (İşlem Bütünlüğü)
        // Burada mucizevi bir şey oluyor: ProductRepository üzerinden çağırdığımız SaveChangesAsync,
        // aslında ApplicationDbContext'i tetikler. EF Core, bellekteki "Ürün güncellemesi" ve 
        // "Yeni stok hareketi eklemesi" işlemlerini tek bir SQL Transaction paketi yapar.
        // Eğer veritabanı tam bu satırda çökerse, kimsenin stoğu düşmez, hareket de eklenmez!
        await _productRepository.SaveChangesAsync();
    }
}