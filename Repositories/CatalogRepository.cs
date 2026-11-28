using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 📦 CATALOG REPOSITORY
    // Manages the 12 products (Cow Milk, Dawn, etc.) and provider custom prices
    // ============================================================================
    public class CatalogRepository
    {
        private readonly SqlConnectionFactory _db;

        public CatalogRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Fetches products from the Product table.
        // 📥 INPUTS / PARAMETERS:
        //    - serviceId (optional): filter by service (1=Milk, 2=Garbage, 3=News).
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of products with id, name, unit (L/kg/copy), and language.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetProducts(int? serviceId = null)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Simple basic SQL query
            string sql = @"
                SELECT product_id AS ProductId, 
                       service_id AS ServiceId, 
                       product_name AS ProductName, 
                       unit AS Unit, 
                       language AS Language
                FROM Product
                WHERE (@serviceId IS NULL OR service_id = @serviceId)
                ORDER BY product_id ASC;
            ";

            return await conn.QueryAsync(sql, new { serviceId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets custom prices set by a specific provider.
        // 📥 INPUTS / PARAMETERS:
        //    - providerId: The ID of the service provider (e.g., 1).
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of products and the custom price this provider charges.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetProviderPrices(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Simple 2-table join between ProviderPrice and Product
            string sql = @"
                SELECT pp.price_id AS PriceId,
                       pp.provider_id AS ProviderId,
                       pp.product_id AS ProductId,
                       p.product_name AS ProductName,
                       p.unit AS Unit,
                       pp.price AS Price
                FROM ProviderPrice pp
                JOIN Product p ON pp.product_id = p.product_id
                WHERE pp.provider_id = @providerId;
            ";

            return await conn.QueryAsync(sql, new { providerId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Sets or updates a provider's price for a product.
        // 📥 INPUTS / PARAMETERS:
        //    - providerId: ID of provider setting the rate.
        //    - productId: ID of product (e.g. 1 for Cow Milk).
        //    - price: Custom rate in Rupees (e.g. 110.00).
        // 💾 WHAT IT SAVES: Inserts a new row or updates price in ProviderPrice table.
        // 📤 WHAT IT RETURNS: Number of rows affected (1).
        // ========================================================================
        public async Task<int> SetProviderPrice(int providerId, int productId, decimal price)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Simple INSERT with UPDATE if already exists
            string sql = @"
                INSERT INTO ProviderPrice (provider_id, product_id, price)
                VALUES (@providerId, @productId, @price)
                ON DUPLICATE KEY UPDATE price = @price;
            ";

            return await conn.ExecuteAsync(sql, new { providerId, productId, price });
        }
    }
}
