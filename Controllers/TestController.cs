// =====================================================
// FILE: TestController.cs
// PURPOSE: ASP.NET HTTP routes receive karke Test feature ki validation, data calls aur responses sambhalta hai.
// SCREEN / FEATURE: — TestController
// PARENT / CALLER: Program.cs aur ASP.NET route dispatch
// RELATED FRONTEND: —
// BACKEND CONTROLLER: TestController.cs
// BACKEND REPOSITORY: —
// DATABASE TABLES: —
// API ENDPOINTS: GET /api/test
// FUNCTIONALITIES: Get
// COMMON CHANGES: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
// OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
// =====================================================

// Local development mein check karta hai ke ASP.NET API request ka jawab de rahi hai.

// =============================================================================
// 🎓 BEGINNER GUIDE — CONTROLLER: TestController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.
// =============================================================================

using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : ControllerBase
    {
        // 📱 USED IN SCREEN: Landing Screen -> Server Settings Connection Test (LandingView)
        // =====================================================
        // START TASK: GET
        // SEARCH ID: BACKEND_TEST_CONTROLLER_TEST_CONTROLLER_GET
        // =====================================================
        // PURPOSE: Get ka backend qadam chalana.
        // DATA SOURCE: GET /api/test → (). ASP.NET route/query ya complex model ki inferred binding use karta hai.
        // WORKING: Return type IActionResult. HTTP result branches: Ok.
        // RELATED FILES: —.
        // MODIFICATION GUIDE: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
        // REUSE GUIDE: Isi service/controller pattern mein params/body, result aur error branches match karke naya task joro.
        // =====================================================
        [HttpGet]
        public IActionResult Get()
        {
            return Ok("API is working fine 🚀");
        }
        // =====================================================
        // END TASK: GET
        // SEARCH ID: BACKEND_TEST_CONTROLLER_TEST_CONTROLLER_GET
        // =====================================================
    }
}
