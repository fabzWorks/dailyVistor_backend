using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /catalog  -  services, products aur provider ki prices
    [ApiController]
    [Route("api/my/catalog")]
    [Route("api/catalog")]
    public class CatalogController : ControllerBase
    {
        private readonly AppDbContext db;

        public CatalogController(AppDbContext context)
        {
            db = context;
        }

        // GET /catalog/services
        [HttpGet("services")]
        public IActionResult GetServices()
        {
            try
            {
                var services = db.Services
                    .OrderBy(s => s.ServiceName)
                    .Select(s => new
                    {
                        s.ServiceId,
                        Service = s.ServiceName
                    })
                    .ToList();

                return Ok(services);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /catalog/products              -> saare products
        // GET /catalog/products?serviceId=1  -> sirf us service ke products
        [HttpGet("products")]
        public IActionResult GetProducts(int? serviceId)
        {
            try
            {
                var products = db.Products
                    .Where(p => serviceId == null || p.ServiceId == serviceId)
                    .OrderBy(p => p.ProductId)
                    .Select(p => new
                    {
                        p.ProductId,
                        p.ServiceId,
                        p.ProductName,
                        p.Unit,
                        p.Language
                    })
                    .ToList();

                return Ok(products);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /catalog/providers/1/prices   -> provider ke products ki prices
        [HttpGet("providers/{providerId}/prices")]
        public IActionResult GetProviderPrices(int providerId)
        {
            try
            {
                // ProviderPrice aur Product ko product_id se jodo (SQL ka JOIN)
                var prices = (from pp in db.ProviderPrices
                              join p in db.Products on pp.ProductId equals p.ProductId
                              where pp.ProviderId == providerId
                              select new
                              {
                                  PriceId = pp.PriceId,
                                  ProviderId = pp.ProviderId,
                                  ProductId = pp.ProductId,
                                  ProductName = p.ProductName,
                                  Unit = p.Unit,
                                  Price = pp.Price
                              }).ToList();

                return Ok(prices);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /catalog/providers/1/prices?productId=2&price=100
        // Pehle se price ho to badal do, na ho to nayi bana do.
        [HttpPost("providers/{providerId}/prices")]
        public IActionResult SetProviderPrice(int providerId, int productId, decimal price)
        {
            try
            {
                var existing = db.ProviderPrices
                    .Where(pp => pp.ProviderId == providerId && pp.ProductId == productId)
                    .FirstOrDefault();

                if (existing != null)
                {
                    existing.Price = price;
                }
                else
                {
                    db.ProviderPrices.Add(new ProviderPriceEntity
                    {
                        ProviderId = providerId,
                        ProductId = productId,
                        Price = price
                    });
                }

                db.SaveChanges();

                return Ok(new { message = "Price saved successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
    }
}

