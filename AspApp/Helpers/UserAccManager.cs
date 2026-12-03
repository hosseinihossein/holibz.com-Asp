using AspApp.Database;
using AspApp.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;

namespace AspApp.Helpers;

public class UserAccountManager
{
    private readonly IMongoCollection<BsonDocument> _profileCollection;
    readonly Application_DbContext _appDb;
    public UserAccountManager(
        IMongoDatabase userAccountDb,
        MongoDbConfigs mongoDbConfigs,
        Application_DbContext appDb
    )
    {
        _profileCollection = userAccountDb.GetCollection<BsonDocument>(mongoDbConfigs.ProfileCollection);
        _appDb = appDb;
    }

    public async Task CreateNewUser(UserAccManager_NewUserModel model)
    {
        // postgres
        App_User_DbModel libUser = new()
        {
            Id = model.Id,
        };
        _appDb.Users.Add(libUser);
        await _appDb.SaveChangesAsync();

        // mongodb
        var bsonDoc = new BsonDocument
        {
            {"_id", new BsonBinaryData(model.Id, GuidRepresentation.Standard)},
            { "createdAt", new BsonDateTime(DateTime.UtcNow) },
        };
        if (!string.IsNullOrWhiteSpace(model.AvatarUrl))
        {
            bsonDoc.Add("avatarUrl", new BsonString(model.AvatarUrl));
        }
        if (!string.IsNullOrWhiteSpace(model.Name))
        {
            bsonDoc.Add("name", new BsonString(model.Name));
        }
        await _profileCollection.InsertOneAsync(bsonDoc);
    }
}

public class UserAccManager_NewUserModel
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public string? AvatarUrl { get; set; }
}
