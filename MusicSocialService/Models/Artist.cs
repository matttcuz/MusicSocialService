using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MusicSocialService.Models
{
    public class Artist
    {
        public int ArtistId { get; set; }
        public string ArtistName { get; set; }
        public string Genre { get; set; }
        public string ArtistBiography { get; set; }
        public string ArtistAvatarUrl { get; set; }
        public int FavoritesCount { get; set; } 
    }
}
