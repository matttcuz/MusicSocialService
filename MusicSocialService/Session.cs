using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using MusicSocialService.Models;

namespace MusicSocialService
{
    public static class Session
    {
        public static User CurrentUser { get; set; }

        public static bool IsLoggedIn
        {
            get { return CurrentUser != null; }
        }

        public static bool IsUser
        {
            get { return CurrentUser != null && CurrentUser.AccessLevel == "user"; }
        }

        public static bool IsModerator
        {
            get { return CurrentUser != null && CurrentUser.AccessLevel == "moderator"; }
        }

        public static bool IsAdmin
        {
            get { return CurrentUser != null && CurrentUser.AccessLevel == "admin"; }
        }

        public static void Logout()
        {
            CurrentUser = null;
        }
    }
}
