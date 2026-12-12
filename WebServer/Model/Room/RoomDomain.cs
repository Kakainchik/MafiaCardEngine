using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using WebServer.Shared;

namespace WebServer.Model.Room
{
    public class RoomDomain
    {
        public int Id { get; }
        public bool AllowJoin { get; set; }
        public UserRoomDomain Host { get; }
        public GameSignature Game { get; }
        public string Title { get; }
        public string? Description { get; set; }
        public DateTime Created { get; }
        public DateTime Expires { get; }
        public ConcurrentDictionary<long, UserRoomDomain> Players { get; }

        [Range(2, 50)]
        public int MaxSeats { get; set; }

        public int Fullness => Players.Count;
        public bool IsFull => Fullness == MaxSeats;
        public bool IsValid => Expires > DateTime.UtcNow;
        public bool IsHostJoined => Players.ContainsKey(Host.Id);

        public RoomDomain(int id,
            UserRoomDomain host,
            GameSignature game,
            string title,
            string? description,
            int maxSeats)
        {
            Id = id;
            AllowJoin = true;
            Host = host;
            Game = game;
            Title = title;
            Description = description;
            MaxSeats = maxSeats;

            Created = DateTime.UtcNow;
            Expires = DateTime.UtcNow.AddHours(1);
            Players = new ConcurrentDictionary<long, UserRoomDomain>();
        }
    }
}