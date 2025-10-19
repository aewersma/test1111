/* Setting up the database
1. Pull the repository.
2. Configure the connection string in appsettings.Development.json
3. Run migrations(make sure you have sql server express or localdb):
   dotnet ef database update
4. The database schema is now ready.
*/

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smartliving.Models
{
    public class User
    {
        [Key]
        public int Id { get;
set; }

        [Required]
        [StringLength(100)]
        public string Name { get;
set; } = string.Empty;

        [Required]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        public string Email { get;
set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set;
} = string.Empty;

        // --- NEW FIELDS TO MATCH REACT APP ---
        public int HouseholdSize { get; set; } = 1;
        public int Children { get; set; } = 0;
        public string SchoolNeeds { get; set; } = string.Empty; // Storing as comma-separated string
        public int Income { get; set; } = 75000;
        public string Education { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public string Race { get; set; } = string.Empty; // Renamed from 'Ethnicity' for consistency

        // Priorities
        public int PrioritySafety { get; set; } = 5;
        public int PriorityWalkability { get; set; } = 5;
        public int PriorityFamilyFriendly { get; set; } = 5;
        public int PriorityNightlife { get; set; } = 5;
        public int PriorityQuiet { get; set; } = 5;

        // --- REMOVING FIELDS NOT IN REACT APP ---
        // public string Username { get; set; } = string.Empty;
        // public int Age { get; set; }
        // public ICollection<FamilyMember> FamilyMembers { get; set; } = new List<FamilyMember>();
    }

    // --- REMOVING FamilyMember class, as React app uses simple integer counts ---
    // public class FamilyMember
    // {
    //     ...
    // }
}