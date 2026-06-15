using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BackgroundService.Models
{
    // Модель для збереження зафіксованих аварій у звичайну колекцію "alerts"
    public class DeviceAlert
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("deviceId")]
        public string DeviceId { get; set; } = null!;

        [BsonElement("message")]
        public string Message { get; set; } = null!;

        [BsonElement("severity")]
        public string Severity { get; set; } = null!;

        [BsonElement("timestamp")]
        public DateTime Timestamp { get; set; }

        [BsonElement("isActive")]
        public bool IsActive { get; set; } = true;
    }
}