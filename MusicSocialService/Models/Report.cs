using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MusicSocialService.Models
{
    public class Report
    {
        public int ReportId { get; set; }
        public int? ReportingUserId { get; set; }
        public int? ReportedUserId { get; set; }
        public int? ReportedArtistId { get; set; }
        public string ViolationType { get; set; }
        public string Description { get; set; }
        public DateTime SubmissionDate { get; set; }
        public string Status { get; set; }

        public User ReportingUser { get; set; }
        public User ReportedUser { get; set; }
        public Artist ReportedArtist { get; set; }

        public string ViolationTypeDisplay
        {
            get
            {
                if (ViolationType == "spam")
                    return "Спам";
                else if (ViolationType == "inappropriate_content")
                    return "Неуместный контент";
                else if (ViolationType == "harassment")
                    return "Преследование";
                else if (ViolationType == "fake_profile")
                    return "Фейковый профиль";
                else if (ViolationType == "copyright")
                    return "Нарушение авторских прав";
                else
                    return "Другое";
            }
        }

        public string StatusDisplay
        {
            get
            {
                if (Status == "new")
                    return "Новая";
                else if (Status == "in_progress")
                    return "В обработке";
                else if (Status == "resolved")
                    return "Решена";
                else if (Status == "rejected")
                    return "Отклонена";
                else
                    return Status;
            }
        }
    }
}