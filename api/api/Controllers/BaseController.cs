using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

[ApiController]
public abstract class BaseController : ControllerBase
{
    protected readonly ILogger logger;

    protected BaseController(ILoggerFactory loggerFactory)
    {
        logger = loggerFactory.CreateLogger(GetType());
    }
}
