using AspApp.Database;
using AspApp.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AspApp.Helpers;

public class DocumentManager
{
    readonly Application_DbContext _appDb;
    readonly IMongoCollection<BsonDocument> _docCollection;
    readonly StorageManager _storageManager;
    readonly ShelfManager _shelfManager;
    public DocumentManager(
        Application_DbContext appDb,
        IMongoDatabase mongoAppDb,
        MongoDbConfigs mongoDbConfigs,
        StorageManager storageManager,
        ShelfManager shelfManager
    )
    {
        _appDb = appDb;
        _docCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.DocumentCollection);
        _storageManager = storageManager;
        _shelfManager = shelfManager;
    }

    public async Task CreateNewDoc(DocumentManager_NewDoc_Model model)
    {
        // postgres
        App_Document_DbModel newDoc = new()
        {
            Owner = model.Owner,
            MainReview = new(),
        };
        // Link MainDocument via navigation property so EF Core wires both FKs automatically
        newDoc.MainReview.MainDocument = newDoc;
        App_ShelfDocument_DbModel newShelfDoc = new()
        {
            ParentShelf = model.ParentShelf,
            Document = newDoc,
        };

        _appDb.Documents.Add(newDoc);
        _appDb.ParentShelf_ChildDoc_Rels.Add(newShelfDoc);
        await _appDb.SaveChangesAsync();

        // mongodb
        var bsonDoc = new BsonDocument()
        {
            { "_id", new BsonBinaryData(newDoc.Id, GuidRepresentation.Standard) },
            { "ownerId", new BsonBinaryData(model.Owner.Id, GuidRepresentation.Standard) },
            { "reviewId", new BsonBinaryData(newDoc.MainReview.Id, GuidRepresentation.Standard) },
            { "title", new BsonString(model.Title) },
            { "createdAt", new BsonDateTime(DateTime.UtcNow) },
        };
        if (!string.IsNullOrWhiteSpace(model.Description))
        {
            bsonDoc.Add("description", new BsonString(model.Description));
        }

        if (model.Image is not null)
        {
            var saveResult = await _storageManager.SaveDocumentImage(model.Owner.Id, newDoc.Id, model.Image);
            bsonDoc.Add("hasImage", new BsonBoolean(true));
            bsonDoc.Add("imageSize", new BsonDecimal128(saveResult.SizeKB));
            bsonDoc.Add("imageVersion", new BsonInt32(0));
        }

        await _docCollection.InsertOneAsync(bsonDoc);

        // increment parentShelf.totaldocNumber
        await _shelfManager.IncreaseTotalNumberOfDocs(model.ParentShelfId);
    }
}

public class DocumentManager_NewDoc_Model : Document_NewDoc_FormModel
{
    public App_User_DbModel Owner { get; set; } = null!;
    public App_Shelf_DbModel ParentShelf { get; set; } = null!;

    public DocumentManager_NewDoc_Model(
        Document_NewDoc_FormModel formModel,
        App_User_DbModel owner,
        App_Shelf_DbModel parentLib
    )
    {
        ParentShelfId = formModel.ParentShelfId;
        Title = formModel.Title;
        Description = formModel.Description;
        Image = formModel.Image;
        Owner = owner;
        ParentShelf = parentLib;
    }
}