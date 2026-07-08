using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.DTOs.Product;
using MiniERP.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace MiniERP.API.Controllers;

// [ApiController] niteliği, bu sınıfın bir API Controller olduğunu .NET'e bildirir.
// [Route] ile bu sınıfa dışarıdan nasıl ulaşılacağını belirliyoruz: "api/products"
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IValidator<CreateProductDto> _createValidator;

    // Dependency Injection ile Servis'imizi ve Validatör'ümüzü içeri alıyoruz
    public ProductsController(IProductService productService, IValidator<CreateProductDto> createValidator)
    {
        _productService = productService;
        _createValidator = createValidator;
    }

    // GET: api/products
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await _productService.GetAllProductsAsync();
        return Ok(products); // 200 OK durumu ile listeyi dönüyoruz
    }

    // GET: api/products/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var product = await _productService.GetProductByIdAsync(id);
        
        if (product == null) 
            return NotFound(new { Message = "Ürün bulunamadı." }); // 404 Hata Kodu
            
        return Ok(product);
    }

    // POST: api/products
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
    {
        // 1. Gelen veriyi FluentValidation ile kontrol ediyoruz
        var validationResult = await _createValidator.ValidateAsync(dto);
        if (!validationResult.IsValid)
        {
            // Eğer kurallara uymayan bir şey varsa 400 Bad Request ile hataları dön
            return BadRequest(validationResult.Errors); 
        }

        // 2. Her şey yolundaysa servise gönderip ürünü oluştur
        var createdProduct = await _productService.CreateProductAsync(dto);
        
        // 3. 201 Created durum koduyla ve yeni ürünün adresiyle birlikte dön
        return CreatedAtAction(nameof(GetById), new { id = createdProduct.Id }, createdProduct);
    }

    // PUT: api/products/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductDto dto)
    {
        try
        {
            await _productService.UpdateProductAsync(id, dto);
            return NoContent(); // 204 No Content (İşlem başarılı ama geriye dönecek bir data yok)
        }
        catch (Exception ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    // DELETE: api/products/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await _productService.DeleteProductAsync(id);
            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }
}