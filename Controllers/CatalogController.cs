using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 📦 CATALOG CONTROLLER (/api/catalog)
    // Endpoints for products, services, and provider custom pricing
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class CatalogController : ControllerBase
    {
        private readonly CatalogRepository _catalogRepo;
        private readonly ServiceRepository _serviceRepo;

        public CatalogController(CatalogRepository catalogRepo, ServiceRepository serviceRepo)
        {
            _catalogRepo = catalogRepo;
            _serviceRepo = serviceRepo;
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns the list of 3 community services.
        // 🔗 ROUTE: GET /api/catalog/services
        // 📥 INPUTS: None.
        // 📤 RETURNS: JSON array of services: Milk Delivery, Garbage, Newspaper.
        // ========================================================================
        [HttpGet("services")]
        public async Task<IActionResult> GetServices()
        {
            var services = await _serviceRepo.GetAll();
            return Ok(services);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns products from the catalog.
        // 🔗 ROUTE: GET /api/catalog/products?serviceId=1
        // 📥 INPUTS: serviceId (optional).
        // 📤 RETURNS: JSON array of 12 products (Cow Milk, Dawn, Cheese, etc.).
        // ========================================================================
        [HttpGet("products")]
        public async Task<IActionResult> GetProducts(int? serviceId)
        {
            var products = await _catalogRepo.GetProducts(serviceId);
            return Ok(products);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns a provider's custom price list.
        // 🔗 ROUTE: GET /api/catalog/providers/1/prices
        // 📥 INPUTS: providerId (e.g., 1).
        // 📤 RETURNS: JSON array of prices set by that provider.
        // ========================================================================
        [HttpGet("providers/{providerId}/prices")]
        public async Task<IActionResult> GetProviderPrices(int providerId)
        {
            var prices = await _catalogRepo.GetProviderPrices(providerId);
            return Ok(prices);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Sets/updates a provider's price for a product.
        // 🔗 ROUTE: POST /api/catalog/providers/1/prices?productId=1&price=110
        // 📥 INPUTS: providerId, productId, price.
        // 💾 SAVES: Writes to ProviderPrice table.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPost("providers/{providerId}/prices")]
        public async Task<IActionResult> SetProviderPrice(int providerId, int productId, decimal price)
        {
            await _catalogRepo.SetProviderPrice(providerId, productId, price);
            return Ok(new { message = "Price saved successfully!" });
        }
    }
}
