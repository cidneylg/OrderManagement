// Development-only endpoint for demonstrating JWT authentication
// and role-based authorization.
//
// This is not a production identity system:
// - It does not validate passwords.
// - It does not retrieve users or roles from a trusted user store.
// - The caller can request any supported role.
// - Production applications should use a complete identity platform
//   or a trusted OpenID Connect/OAuth identity provider.
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace OrderManagement.Api.Authentication
{
    [Route("api/development/auth")]
    [ApiController]
    public sealed class DevelopmentAuthController : ControllerBase
    {
        private readonly JwtTokenService _tokenService;
        private readonly JwtOptions _jwtOptions;
        private readonly IWebHostEnvironment _enviroment;

        public DevelopmentAuthController(
            JwtTokenService tokenService,
            IOptions<JwtOptions> jwtOptions,
            IWebHostEnvironment environment)
        {
            _tokenService = tokenService;
            _jwtOptions = jwtOptions.Value;
            _enviroment = environment;
        }

        [HttpPost("token")]
        public ActionResult<DevelopmentTokenResponse> CreateToken(
                                                DevelopmentTokenRequest request)
        {
            if (!_enviroment.IsDevelopment())
            {
                return NotFound();
            }

            if(request.Role is not ("Admin" or "Customer"))
            {
                return BadRequest(new {error = "role must be either Admin or Customer"});
            }

            var accessToken = _tokenService.CreateToken(request.UserName, request.Role);

            return Ok(new DevelopmentTokenResponse(
                accessToken,
                "Bearer",
                DateTime.UtcNow.AddMinutes(_jwtOptions.ExpirationMinutes)));
        }

        public sealed record DevelopmentTokenRequest(
            string UserName,
             string Role);

        public sealed record DevelopmentTokenResponse(
            string AccessToken,
            string TokenType,
            DateTime ExpiresAtUtc);
    }
}
