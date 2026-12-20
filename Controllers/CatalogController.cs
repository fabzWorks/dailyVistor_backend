// Services, products aur provider prices ke API routes.

// 🎓 BEGINNER GUIDE — CONTROLLER: CatalogController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // 📦 CATALOG CONTROLLER (/api/catalog)
    // Endpoints for products, services, and provider custom pricing
    [ApiController]
    [Route("api/[controller]")]
    public partial class CatalogController : ControllerBase
    {

        // SEARCH ID: BACKEND_CATALOG_CONTROLLER_CATALOG_CONTROLLER_CATALOG_CONTROLLER
        private readonly AppDbContext _context;

        public CatalogController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_CATALOG_CONTROLLER_CATALOG_CONTROLLER_CATALOG_CONTROLLER

        // 📌 WHAT THIS ENDPOINT DOES: Returns the list of 3 community services.
        // 🔗 ROUTE: GET /api/catalog/services
        // 📥 INPUTS: None.
        // 📤 RETURNS: JSON array of services: Milk Delivery, Garbage, Newspaper.
        // 📱 USED IN SCREEN: Register Screen (RegisterView), New Subscription (RequestServiceView), Edit Service (VisitorProfileView)
        // SEARCH ID: CATALOG_SERVICE_LIST
        [HttpGet("services")]
        public async Task<IActionResult> GetServices()
        {
            var services = await _context.Services
                .OrderBy(service => service.Service)
                .ToListAsync();
            return Ok(services);
        }
        // SEARCH ID: CATALOG_SERVICE_LIST

        // 📌 WHAT THIS ENDPOINT DOES: Returns products from the catalog.
        // 🔗 ROUTE: GET /api/catalog/products?serviceId=1
        // 📥 INPUTS: serviceId (optional).
        // 📤 RETURNS: JSON array of 12 products (Cow Milk, Dawn, Cheese, etc.).
        // 📱 USED IN SCREEN: New Subscription (RequestServiceView), Plan Change (ResidentSubscriptionDetailView), Edit Service (VisitorProfileView)
        // SEARCH ID: CATALOG_PRODUCT_SELECTION
        [HttpGet("products")]
        public async Task<IActionResult> GetProducts(int? serviceId)
        {
            var products = await _context.Products
                .Where(p => serviceId == null || p.ServiceId == serviceId)
                .OrderBy(p => p.ProductId)
                .ToListAsync();
            return Ok(products);
        }
        // SEARCH ID: CATALOG_PRODUCT_SELECTION

        // 📌 WHAT THIS ENDPOINT DOES: Returns a provider's custom price list.
        // 🔗 ROUTE: GET /api/catalog/providers/1/prices
        // 📥 INPUTS: providerId (e.g., 1).
        // 📤 RETURNS: JSON array of prices set by that provider.
        // 📱 USED IN SCREEN: Visitor Profile & Edit Service (VisitorProfileView), New Subscription Provider Prices (RequestServiceView)
        // SEARCH ID: CATALOG_PRODUCT_SELECTION
        [HttpGet("providers/{providerId}/prices")]
        public async Task<IActionResult> GetProviderPrices(int providerId)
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
        // SEARCH ID: CATALOG_PRODUCT_SELECTION

        // 📌 WHAT THIS ENDPOINT DOES: Sets/updates a provider's price for a product.
        // 🔗 ROUTE: POST /api/catalog/providers/1/prices?productId=1&price=110
        // 📥 INPUTS: providerId, productId, price.
        // 💾 SAVES: Writes to ProviderPrice table.
        // 📤 RETURNS: Success message.
        // 📱 USED IN SCREEN: Visitor Profile -> Edit Price & Edit Service Sheet (VisitorProfileView)
        // SEARCH ID: CATALOG_PRODUCT_SELECTION
        // RELATED SEARCH ID: CATALOG_PRICE_MANAGEMENT
        [HttpPost("providers/{providerId}/prices")]
        public async Task<IActionResult> SetProviderPrice(int providerId, int productId, decimal price)
        {
            await SetProviderPriceCatalog(providerId, productId, price);
            return Ok(new { message = "Price saved successfully!" });
        }
        // SEARCH ID: CATALOG_PRODUCT_SELECTION
        // RELATED SEARCH ID: CATALOG_PRICE_MANAGEMENT

        // SEARCH ID: CATALOG_PRICE_MANAGEMENT
        [HttpDelete("providers/{providerId}/prices/{productId}")]
        public async Task<IActionResult> RemoveProviderPrice(int providerId, int productId)
        {
            await _context.ProviderPrices.Where(p => p.ProviderId == providerId && p.ProductId == productId)
                .ExecuteDeleteAsync();
            return NoContent();
        }
        // SEARCH ID: CATALOG_PRICE_MANAGEMENT

        // 📌 WHAT THIS FUNCTION DOES: Sets or updates a provider's price for a product.
        // 📥 INPUTS / PARAMETERS:
        //    - providerId: ID of provider setting the rate.
        //    - productId: ID of product (e.g. 1 for Cow Milk).
        //    - price: Custom rate in Rupees (e.g. 110.00).
        // 💾 WHAT IT SAVES: Inserts a new row or updates price in ProviderPrice table.
        // 📤 WHAT IT RETURNS: Number of rows affected (1).
        // 📱 USED IN SCREEN: Visitor Profile -> Edit Price & Edit Service Sheet (VisitorProfileView)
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
