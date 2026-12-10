using Microsoft.AspNetCore.Mvc;

namespace WebBlazor.Controllers
{
    [IgnoreAntiforgeryToken]
    public abstract class ApiControllerBase : Controller
    {
    }
}
