using AspApp.Database;
using AspApp.Models;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AspApp.Helpers;

public class LibraryManager
{
    readonly Application_DbContext _appDb;
    readonly IMongoCollection<BsonDocument> _libraryCollection;
    readonly StorageManager _storageManager;
    public LibraryManager(
        Application_DbContext appDb,
        IMongoDatabase mongoAppDb,
        MongoDbConfigs mongoDbConfigs,
        StorageManager storageManager
    )
    {
        _appDb = appDb;
        _libraryCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.LibraryCollection);
        _storageManager = storageManager;
    }

    public async Task CreateNewLib(LibraryManager_NewLib_Model model)
    {
        // postgres
        App_Library_DbModel newLib = new()
        {
            Owner = model.Owner,
        };

        _appDb.Libraries.Add(newLib);
        await _appDb.SaveChangesAsync();

        // mongodb
        var bsonDoc = new BsonDocument()
        {
            { "_id", new BsonBinaryData(newLib.Id, GuidRepresentation.Standard) },
            { "ownerId", new BsonBinaryData(model.Owner.Id, GuidRepresentation.Standard) },
            { "title", new BsonString(model.Title) },
            { "createdAt", new BsonDateTime(DateTime.UtcNow) },
        };
        if (!string.IsNullOrWhiteSpace(model.Description))
        {
            bsonDoc.Add("description", new BsonString(model.Description));
        }

        if (model.Image is not null)
        {
            var saveResult = await _storageManager.SaveLibraryImage(model.Owner.Id, newLib.Id, model.Image);
            bsonDoc.Add("hasImage", new BsonBoolean(true));
            bsonDoc.Add("imageSize", new BsonDecimal128(saveResult.SizeKB));
            bsonDoc.Add("imageVersion", new BsonDecimal128(0));
        }

        await _libraryCollection.InsertOneAsync(bsonDoc);
    }
}

public class LibraryManager_NewLib_Model : Library_NewLibrary_FormModel
{
    public App_User_DbModel Owner { get; set; } = null!;

    public LibraryManager_NewLib_Model(
        Library_NewLibrary_FormModel formModel,
        App_User_DbModel owner
    )
    {
        Title = formModel.Title;
        Description = formModel.Description;
        Image = formModel.Image;
        Owner = owner;
    }
}
