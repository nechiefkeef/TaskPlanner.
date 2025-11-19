using System;

namespace TaskPlannerPro.Models
{
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Username { get; set; }
        public string PasswordHash { get; set; } 
        public string Salt { get; set; }
    }
}