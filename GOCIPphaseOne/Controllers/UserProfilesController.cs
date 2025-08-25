using GOCIPphaseOne.Models;
using GOCIPphaseOne.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GOCIPphaseOne.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UserProfilesController : ControllerBase
    {
        private readonly UserProfileService _service;

        public UserProfilesController(UserProfileService service)
        {
            _service = service;
        }
        private bool TryGetUserId(out Guid userId)
        {
            // Supabase puts the user id in the `sub` claim of the JWT
            var sub = User.FindFirst("sub")?.Value
                      ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(sub, out userId))
                return true;
            userId = Guid.Empty;
            return false;
        }
        private string? GetAccessToken()
        {
            // Extract the raw JWT from the Authorization header
            var authHeader = HttpContext.Request.Headers["Authorization"].ToString();
            if (string.IsNullOrWhiteSpace(authHeader)) return null;
            return authHeader.StartsWith("Bearer ") ? authHeader[7..] : authHeader;
        }
        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Invalid user id in token.");

            var token = GetAccessToken();
            if (string.IsNullOrEmpty(token))
                return Unauthorized("Missing access token.");

            var profile = await _service.GetUserProfileAsync(userId, token);

            // Optionally create a blank profile on first access
            if (profile == null)
            {
                profile = await _service.CreateUserProfileAsync(new UserProfile
                {
                    UserId = userId,
                    FullName = null,
                    ProfilePictureUrl = null,
                    UpdatedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                }, token);
            }

            return Ok(profile);
        }
        public class UpdateMeDto
        {
            public string? FullName { get; set; }
            public string? ProfilePictureUrl { get; set; }
            // We will add Age and Gender here later if you decide to add them to the table
        }
        [HttpPut("me")]
        public async Task<IActionResult> UpdateMe([FromBody] UpdateMeDto dto)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Invalid user id in token.");

            var token = GetAccessToken();
            if (string.IsNullOrEmpty(token))
                return Unauthorized("Missing access token.");

            // Fetch current profile (or create if missing) to preserve existing data
            var existing = await _service.GetUserProfileAsync(userId, token) ?? new UserProfile { UserId = userId, CreatedAt = DateTime.UtcNow };

            // Update only the fields provided in the DTO
            existing.FullName = dto.FullName ?? existing.FullName;
            existing.ProfilePictureUrl = dto.ProfilePictureUrl ?? existing.ProfilePictureUrl;
            existing.UpdatedAt = DateTime.UtcNow;

            var saved = await _service.UpsertUserProfileAsync(existing, token);
            return Ok(saved);
        }
    }
}
