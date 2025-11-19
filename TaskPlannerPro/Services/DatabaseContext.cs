using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TaskPlannerPro.Models;

namespace TaskPlannerPro.Services
{

    public class DatabaseContext
    {
        private const string DbPath = "Database";
        private const string UsersFile = "Database/users.db";
        private const string TasksFile = "Database/tasks.db";

        public List<User> Users { get; set; }
        public List<TaskEntity> Tasks { get; set; }

        public DatabaseContext()
        {
            if (!Directory.Exists(DbPath)) Directory.CreateDirectory(DbPath);
            Load();
        }

        public void SaveChanges()
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(UsersFile, JsonSerializer.Serialize(Users, options));
            File.WriteAllText(TasksFile, JsonSerializer.Serialize(Tasks, options));
        }

        private void Load()
        {
            Users = LoadFile<User>(UsersFile);
            Tasks = LoadFile<TaskEntity>(TasksFile);
        }

        private List<T> LoadFile<T>(string path)
        {
            if (!File.Exists(path)) return new List<T>();
            try { return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path)) ?? new List<T>(); }
            catch { return new List<T>(); }
        }
    }
}