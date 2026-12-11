using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Infrastructure.Identity;
using SaleConnect.PublicApi.Auth;
using SaleConnect.PublicApi.Dtos;

namespace SaleConnect.PublicApi.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ITokenService _tokens;
    private readonly IApiCurrentUser _currentUser;

    public AuthController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
        ITokenService tokens, IApiCurrentUser currentUser)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokens = tokens;
        _currentUser = currentUser;
    }

    /// <summary>Đăng nhập bằng email + mật khẩu, nhận về JWT access token.</summary>
    /// <remarks>Tài khoản demo: quanly@saleconnect.vn / Pass@123</remarks>
    [HttpPost("login"), AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !user.IsActive)
            return Problem(statusCode: 401, title: "Đăng nhập thất bại", detail: "Email hoặc mật khẩu không đúng, hoặc tài khoản đã bị khoá.");

        // CheckPasswordSignInAsync dùng chung cơ chế khoá tài khoản sau 5 lần sai như bản web, nhưng không tạo cookie
        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
            return Problem(statusCode: 401, title: "Tài khoản tạm khoá", detail: "Đăng nhập sai quá nhiều lần, thử lại sau 5 phút.");
        if (!result.Succeeded)
            return Problem(statusCode: 401, title: "Đăng nhập thất bại", detail: "Email hoặc mật khẩu không đúng.");

        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAt) = _tokens.CreateToken(user, roles);
        return new LoginResponse(token, expiresAt, user.FullName, user.Email ?? "", roles);
    }

    /// <summary>Thông tin người đang đăng nhập (đọc từ token).</summary>
    [HttpGet("me"), Authorize]
    public async Task<ActionResult<MeResponse>> Me()
    {
        var user = await _userManager.FindByIdAsync(_currentUser.Id);
        if (user == null) return Unauthorized();
        var roles = await _userManager.GetRolesAsync(user);
        return new MeResponse(user.Id, user.FullName, user.Email ?? "", roles, _currentUser.CanViewAll);
    }
}
