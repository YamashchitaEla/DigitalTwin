using BackgroundService.Interfaces.Devices;
using MongoDB.Bson;
using MongoDB.Driver;

public class OperatingHoursService : IOperatingHoursService
{
    private readonly IMongoCollection<BsonDocument> _collection;

    public OperatingHoursService(IMongoDatabase database)
    {
        _collection = database.GetCollection<BsonDocument>("devices_summary");
    }

    public async Task<double> UpdateAsync(string deviceId, DateTime now, CancellationToken token)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("deviceId", deviceId);

        var existing = await _collection.Find(filter).FirstOrDefaultAsync(token);

        var lastUpdated = existing?["lastUpdated"]?.ToUniversalTime() ?? now;
        var previous = existing?["totalOperatingHours"]?.ToDouble() ?? 0;

        var delta = (now - lastUpdated).TotalHours;
        var total = previous + delta;

        var update = Builders<BsonDocument>.Update
            .Set("totalOperatingHours", total)
            .Set("lastUpdated", now)
            .Set("deviceId", deviceId);

        await _collection.UpdateOneAsync(filter, update, new UpdateOptions { IsUpsert = true }, token);

        return total;
    }
}