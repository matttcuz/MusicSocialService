using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MusicSocialService.Models
{
    public class Friendship
    {
        public int FriendshipId { get; set; }
        public int InitiatorUserId { get; set; }
        public int TargetUserId { get; set; }
        public string Status { get; set; } 
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }
        public User InitiatorUser { get; set; }
        public User TargetUser { get; set; }
    }
}
