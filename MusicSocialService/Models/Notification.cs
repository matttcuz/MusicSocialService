using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace MusicSocialService.Models
{
    public class Notification
    {
        public int NotificationId { get; set; }
        public int UserId { get; set; }
        public string NotificationType { get; set; }
        public string Content { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsRead { get; set; }

        public string TypeDisplay
        {
            get
            {
                if (NotificationType == "friend_request")
                    return "Заявка в друзья";
                else if (NotificationType == "friend_accepted")
                    return "Заявка принята";
                else if (NotificationType == "welcome")
                    return "Приветствие";
                else if (NotificationType == "system")
                    return "Системное";
                else if (NotificationType == "recommendation")
                    return "Рекомендация";
                else
                    return "Уведомление";
            }
        }
        public string TypeIcon
        {
            get
            {
                if (NotificationType == "friend_request")
                    return "👥";
                else if (NotificationType == "friend_accepted")
                    return "✅";
                else if (NotificationType == "welcome")
                    return "👋";
                else if (NotificationType == "system")
                    return "⚙️";
                else if (NotificationType == "recommendation")
                    return "⭐";
                else
                    return "📨";
            }
        }

        public System.Drawing.Color TypeColor
        {
            get
            {
                if (NotificationType == "friend_request")
                    return System.Drawing.Color.Blue;
                else if (NotificationType == "friend_accepted")
                    return System.Drawing.Color.Green;
                else if (NotificationType == "welcome")
                    return System.Drawing.Color.Orange;
                else if (NotificationType == "system")
                    return System.Drawing.Color.Gray;
                else if (NotificationType == "recommendation")
                    return System.Drawing.Color.Purple;
                else
                    return System.Drawing.Color.Black;
            }
        }

        public string CreatedDateFormatted
        {
            get
            {
                var timeAgo = DateTime.Now - CreatedDate;

                if (timeAgo.TotalMinutes < 1)
                    return "Только что";
                else if (timeAgo.TotalHours < 1)
                    return $"{(int)timeAgo.TotalMinutes} мин. назад";
                else if (timeAgo.TotalDays < 1)
                    return $"{(int)timeAgo.TotalHours} ч. назад";
                else if (timeAgo.TotalDays < 7)
                    return $"{(int)timeAgo.TotalDays} дн. назад";
                else
                    return CreatedDate.ToString("dd.MM.yyyy HH:mm");
            }
        }
    }
}