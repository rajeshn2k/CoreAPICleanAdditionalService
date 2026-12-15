using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Serilog;
using Serilog.Core;
using System.Diagnostics;

namespace Core.API.Clean.AdditionalService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    //[ApiVersion("1.0")]
    //[AllowAnonymous]
    //[Route("api/v{version:apiVersion}/[controller]")]
    public class PingController : ControllerBase
    {
        private readonly ILogger<PingController> _logger;

        public PingController(ILogger<PingController> logger)
        {
            _logger = logger;
        }

        [HttpGet]
        public JsonResult GetEnvironment()
        {
            IDictionary<string, string> keyValuePairs = new Dictionary<string, string>
            {
                { "ProcessName", Process.GetCurrentProcess().ProcessName },
                { "HostTime", DateTime.Now.ToString() },
                { "ASPNETCORE_ENVIRONMENT", Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "UNRESOLVED" }
            };

            string value = JsonConvert.SerializeObject(keyValuePairs);

            _logger.LogDebug(value);

            return new JsonResult(keyValuePairs);
        }
    }
}