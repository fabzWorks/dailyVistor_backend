// Services, products aur provider prices ke API routes.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // Endpoints for products, services, and provider custom pricing
    [ApiController]
    [Route("api/[controller]")]
    public partial class CatalogController : ControllerBase
    {

        // SEARCH ID: BACKEND_CATALOG_CONTROLLER_CATALOG_CONTROLLER_CATALOG_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public CatalogController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_CATALOG_CONTROLLER_CATALOG_CONTROLLER_CATALOG_CONTROLLER

        // SEARCH ID: CATALOG_SERVICE_LIST
        // Available services list karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/catalog/services
        public async Task<IActionResult> GetServices()
        {
        try
        {
            var services = await _context.Services
                .OrderBy(service => service.Service)
                .ToListAsync();
            return Ok(services);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: CATALOG_SERVICE_LIST

        // SEARCH ID: CATALOG_PRODUCT_SELECTION
        // Products list karta hai aur service ID ka optional filter lagata hai.
        // Frontend: Unified Signup, Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/catalog/products
        [HttpGet("products")]
        public async Task<IActionResult> GetProducts(int? serviceId)
        {
        try
        {
            var products = await _context.Products
                .Where(p => serviceId == null || p.ServiceId == serviceId)
                .OrderBy(p => p.ProductId)
                .ToListAsync();
            return Ok(products);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: CATALOG_PRODUCT_SELECTION
        // Provider ka product price list deta hai.
        // Frontend: Unified Signup, Shared Edit Profile, Resident Request Service.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/catalog/providers/{providerId}/prices
        [HttpGet("providers/{providerId}/prices")]
        public async Task<IActionResult> GetProviderPrices(int providerId)
        {
        try
        {
            var prices = await _context.ProviderPrices
                .Where(price => price.ProviderId == providerId)
                .Join(_context.Products,
                    price => price.ProductId,
                    product => product.ProductId,
                    (price, product) => new
                    {
                        price.PriceId,
                        price.ProviderId,
                        price.ProductId,
                        product.ProductName,
                        product.Unit,
                        price.Price
                    })
                .ToListAsync();
            return Ok(prices);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: CATALOG_PRODUCT_SELECTION
        // RELATED SEARCH ID: CATALOG_PRICE_MANAGEMENT
        // Provider ke product ki price create ya update karta hai.
        // Frontend: Unified Signup, Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/catalog/providers/{providerId}/prices
        [HttpPost("providers/{providerId}/prices")]
        public async Task<IActionResult> SetProviderPrice(int providerId, int productId, decimal price)
        {
        try
        {
            await SetProviderPriceCatalog(providerId, productId, price);
            return Ok(new { message = "Price saved successfully!" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: CATALOG_PRODUCT_SELECTION
        // RELATED SEARCH ID: CATALOG_PRICE_MANAGEMENT

        // SEARCH ID: CATALOG_PRICE_MANAGEMENT
        // Provider ke price list se product entry remove karta hai.
        // Frontend: Unified Signup, Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: DELETE /api/catalog/providers/{providerId}/prices/{productId}
        [HttpDelete("providers/{providerId}/prices/{productId}")]
        public async Task<IActionResult> RemoveProviderPrice(int providerId, int productId)
        {
        try
        {
            await _context.ProviderPrices.Where(p => p.ProviderId == providerId && p.ProductId == productId)
                .ExecuteDeleteAsync();
            return NoContent();

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: CATALOG_PRICE_MANAGEMENT

        // 📌 WHAT THIS FUNCTION DOES: Sets or updates a provider's price for a product.
        //    - providerId: ID of provider setting the rate.
        //    - productId: ID of product (e.g. 1 for Cow Milk).
        //    - price: Custom rate in Rupees (e.g. 110.00).
        // 💾 WHAT IT SAVES: Inserts a new row or updates price in ProviderPrice table.
        // 📤 WHAT IT RETURNS: Number of rows affected (1).
        // Provider ke product ki price create ya update karta hai.
        // Endpoint: Backend helper.
        private async Task<int> SetProviderPriceCatalog(int providerId, int productId, decimal price)
        {
            var prices = _context.ProviderPrices.Where(p => p.ProviderId == providerId && p.ProductId == productId);
            int updated = await prices.ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Price, price));
            if (updated > 0)
            {
                return updated;
            }

            var providerPrice = new ProviderPrice { ProviderId = providerId, ProductId = productId, Price = price };
            _context.ProviderPrices.Add(providerPrice);
            try
            {
                return await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is MySqlConnector.MySqlException
                { ErrorCode: MySqlConnector.MySqlErrorCode.DuplicateKeyEntry })
            {
                // A concurrent request already inserted the unique provider/product pair.
                _context.Entry(providerPrice).State = EntityState.Detached;
                return await prices.ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Price, price));
            }
        }
    }
}
