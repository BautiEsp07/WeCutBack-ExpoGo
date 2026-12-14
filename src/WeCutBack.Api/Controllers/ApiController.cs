using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
namespace WeCutBack.Api.Controllers;

[ApiController]
public abstract class ApiController : ControllerBase
{
    protected int Actor => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected bool Admin => User.IsInRole("Administrador");
}
