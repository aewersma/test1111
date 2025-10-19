using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smartliving.Data;
using smartliving.Models;
// The using directive for the namespace is correct
using BCrypt.Net;

namespace smartliving.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;
        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        // DTO for Login
        public class LoginRequest
        {
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        // DTO for Registration (Password is plain text from client)
        public class RegisterRequest
        {
            public string Name { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public int HouseholdSize { get; set; } = 1;
            public int Children { get; set; } = 0;
            public List<string> SchoolNeeds { get; set; } = new();
            public int Income { get; set; } = 75000;
            public string Education { get; set; } = string.Empty;
            public Priorities Priorities { get; set; } = new();
            public string Gender { get; set; } = string.Empty;
            public string Ethnicity { get; set; } = string.Empty;
        }
        
        public class Priorities
        {
            public int Safety { get; set; }
            public int Walkability { get; set; }
            public int FamilyFriendly { get; set; }
            public int Nightlife { get; set; }
            public int Quiet { get; set; }
        }

        // POST: api/Users/Register
        [HttpPost("Register")]
        public async Task<IActionResult> RegisterUser(RegisterRequest req)
        {
            if (await _context.Users.AnyAsync(u => u.Email == req.Email))
            {
                return BadRequest("Email already exists.");
            }

            var user = new User
            {
                Name = req.Name,
                Email = req.Email,
                // CORRECTED LINE: Added BCrypt.Net.BCrypt
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
                HouseholdSize = req.HouseholdSize,
                Children = req.Children,
                SchoolNeeds = string.Join(",", req.SchoolNeeds),
                Income = req.Income,
                Education = req.Education,
                Gender = req.Gender,
                Race = req.Ethnicity, // Map from React's 'ethnicity'
                PrioritySafety = req.Priorities.Safety,
                PriorityWalkability = req.Priorities.Walkability,
                PriorityFamilyFriendly = req.Priorities.FamilyFriendly,
                PriorityNightlife = req.Priorities.Nightlife,
                PriorityQuiet = req.Priorities.Quiet
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            
            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
        }

        // POST: api/Users/Login
        [HttpPost("Login")]
        public async Task<IActionResult> Login(LoginRequest req)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == req.Email);

            // CORRECTED LINE: Added BCrypt.Net.BCrypt
            if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            {
                return Unauthorized("Invalid email or password.");
            }
            
            return Ok(user);
        }

        // GET: api/Users/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }
            return Ok(user);
        }

        // PUT: api/Users/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] User updatedUser)
        {
            if (id != updatedUser.Id)
            {
                return BadRequest("User ID mismatch.");
            }

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }
            
            user.Name = updatedUser.Name;
            user.Email = updatedUser.Email;
            user.HouseholdSize = updatedUser.HouseholdSize;
            user.Children = updatedUser.Children;
            user.SchoolNeeds = updatedUser.SchoolNeeds;
            user.Income = updatedUser.Income;
            user.Education = updatedUser.Education;
            user.Gender = updatedUser.Gender;
            user.Race = updatedUser.Race;
            user.PrioritySafety = updatedUser.PrioritySafety;
            user.PriorityWalkability = updatedUser.PriorityWalkability;
            user.PriorityFamilyFriendly = updatedUser.PriorityFamilyFriendly;
            user.PriorityNightlife = updatedUser.PriorityNightlife;
            user.PriorityQuiet = updatedUser.PriorityQuiet;
            
            _context.Entry(user).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Users.Any(e => e.Id == id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return Ok(user);
        }
    }
}