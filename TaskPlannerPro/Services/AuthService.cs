using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TaskPlannerPro.Models;

namespace TaskPlannerPro.Services
{
    public class TokenStorage
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public DateTime Expiry { get; set; }
    }

    public class AuthService
    {
        private readonly DatabaseContext _db;
        private const string SessionFile = "session.secure"; 
        public User CurrentUser { get; private set; }

        public AuthService(DatabaseContext db)
        {
            _db = db;
        }

        public bool Register(string username, string password)
        {
            if (_db.Users.Any(u => u.Username == username)) return false;

            var salt = GenerateSalt();
            var user = new User
            {
                Username = username,
                Salt = salt,
                PasswordHash = HashPassword(password, salt)
            };
            _db.Users.Add(user);
            _db.SaveChanges();
            return true;
        }

        public bool Login(string username, string password)
        {
            var user = _db.Users.FirstOrDefault(u => u.Username == username);
            if (user == null) return false;

            if (user.PasswordHash != HashPassword(password, user.Salt)) return false;

            CurrentUser = user;
            SaveSession(user.Id);
            return true;
        }

        public bool TryAutoLogin()
        {
            if (!File.Exists(SessionFile)) return false;

            try
            {
                var json = File.ReadAllText(SessionFile);
                var tokenData = JsonSerializer.Deserialize<TokenStorage>(json);

                if (DateTime.Now > tokenData.Expiry) return false;

                var userIdStr = tokenData.RefreshToken.Split('_')[0];
                if (Guid.TryParse(userIdStr, out Guid uid))
                {
                    CurrentUser = _db.Users.FirstOrDefault(u => u.Id == uid);
                    return CurrentUser != null;
                }
            }
            catch { }
            return false;
        }

        public void Logout()
        {
            if (File.Exists(SessionFile)) File.Delete(SessionFile);
            CurrentUser = null;
        }

        private void SaveSession(Guid userId)
        {
            var tokens = new TokenStorage
            {
                AccessToken = Convert.ToBase64String(Guid.NewGuid().ToByteArray()), 
                RefreshToken = $"{userId}_{Guid.NewGuid()}",
                Expiry = DateTime.Now.AddDays(7)
            };
            File.WriteAllText(SessionFile, JsonSerializer.Serialize(tokens));
        }

        private string HashPassword(string pass, string salt)
        {
            using (var sha = SHA256.Create())
            {
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(pass + salt)));
            }
        }

        private string GenerateSalt() => Guid.NewGuid().ToString().Substring(0, 8);
    }
}