using System;

namespace MovieSearchThingyMVC.Models
{
    public class JwtToken
    {
        public int Id { get; set; }
        public string Token { get; set; }
        public DateTime IssuedAt { get; set; }
        public int UserId { get; set; }
    }
}