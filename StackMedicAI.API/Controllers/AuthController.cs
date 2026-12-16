using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using StackMedicAI.Infrastructure.Identity;
using StackMedicAI.Application.DTOs;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using StackMedicAI.Infrastructure.Persistence;
namespace StackMedicAI.API.Controllers;
[ApiController,Route("api/auth")]
public class AuthController(UserManager<ApplicationUser> users,SignInManager<ApplicationUser> signin,IConfiguration config,
    AppDbContext db) : ControllerBase, IAsyncActionFilter
{
    // Identity performs several queries per action. Share one connection even when pooling is off.
    async Task IAsyncActionFilter.OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.ModelState.IsValid || !db.Database.IsRelational())
        {
            await next();
            return;
        }

        await db.Database.OpenConnectionAsync(context.HttpContext.RequestAborted);
        try { await next(); }
        finally { await db.Database.CloseConnectionAsync(); }
    }

[HttpPost("register")] public async Task<IActionResult> Register(RegisterRequest request){var u=new ApplicationUser{UserName=request.Email,Email=request.Email,FullName=request.FullName};var result=await users.CreateAsync(u,request.Password);if(!result.Succeeded)return BadRequest(result.Errors.Select(e=>e.Description));var role=await users.AddToRoleAsync(u,"Developer");if(!role.Succeeded){await users.DeleteAsync(u);return Problem("Role setup failed. Initialize database first.");}return Ok(new AuthResponse("","Developer",request.Email));}
[HttpPost("login")] public async Task<IActionResult> Login(LoginRequest request){var u=await users.FindByEmailAsync(request.Email);if(u==null||!(await signin.CheckPasswordSignInAsync(u,request.Password,true)).Succeeded)return Unauthorized();var roles=await users.GetRolesAsync(u);var role=roles.Contains("Admin")?"Admin":"Developer";var claims=new[]{new Claim("sub",u.Id.ToString()),new Claim("email",u.Email!),new Claim("role",role)};var token=new JwtSecurityToken("StackMedicAI","StackMedicAI",claims,expires:DateTime.UtcNow.AddHours(1),signingCredentials:new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),SecurityAlgorithms.HmacSha256));return Ok(new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token),role,u.Email!));}
}
