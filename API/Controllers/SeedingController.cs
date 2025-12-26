using Application;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using API.Seeders;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SeedingController : ControllerBase
    {
        private readonly AiProviderSeeder _aiSeeder;
        private readonly ConversationProfilesSeeder _profileSeeder;
        private readonly ChatOptionsSeeder _chatSeeder;
        private readonly ICurrentUserService _currentUserService;

        public SeedingController(
            AiProviderSeeder aiSeeder, 
            ConversationProfilesSeeder profileSeeder, 
            ChatOptionsSeeder chatSeeder,
            ICurrentUserService currentUserService)
        {
            _aiSeeder = aiSeeder;
            _profileSeeder = profileSeeder;
            _chatSeeder = chatSeeder;
            _currentUserService = currentUserService;
        }

        [HttpPost("seed")]
        public async Task<IActionResult> Seed()
        {
            var profileName = _currentUserService.Profile;
            if (string.IsNullOrWhiteSpace(profileName))
            {
                return BadRequest("ai_agent_profile header is required.");
            }

            await _aiSeeder.SeedAsync(profileName);
            await _profileSeeder.SeedAsync(profileName);
            await _chatSeeder.SeedAsync(profileName);

            return Ok(new { Message = $"Seeding completed for profile: {profileName}" });
        }
    }
}

