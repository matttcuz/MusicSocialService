using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace MusicSocialService.Models
{
    public class User
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string AvatarUrl { get; set; }
        public string Biography { get; set; }
        public DateTime RegistrationDate { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public string AccessLevel { get; set; } 
        public string RoleDisplay
        {
            get
            {
                if (AccessLevel == "guest")
                    return "Гость";
                else if (AccessLevel == "user")
                    return "Пользователь";
                else if (AccessLevel == "moderator")
                    return "Модератор";
                else if (AccessLevel == "admin")
                    return "Администратор";
                else
                    return "Неизвестно";
            }
        }
    }
}
