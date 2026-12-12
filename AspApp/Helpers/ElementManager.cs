using AspApp.Database;
using AspApp.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AspApp.Helpers;

public class ElementManager
{
    readonly Application_DbContext _appDb;
    readonly IMongoCollection<BsonDocument> _elementCollection;
    readonly StorageManager _storageManager;
    public readonly string[] _fileTypes = ["img", "video", "voice", "file", "handdraw"];
    public ElementManager(
        Application_DbContext appDb,
        IMongoDatabase mongoAppDb,
        MongoDbConfigs mongoDbConfigs,
        StorageManager storageManager
    )
    {
        _appDb = appDb;
        _elementCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.ElementCollection);
        _storageManager = storageManager;
    }

    public async Task<BsonDocument> CreateNewElement(ElementManager_NewElement_Model model)
    {
        // postgres
        App_Element_DbModel newElement = new()
        {
            Owner = model.Owner,
            ParentDocument = model.ParentDocument,
        };
        _appDb.Elements.Add(newElement);
        await _appDb.SaveChangesAsync();

        // mongodb
        BsonDateTime bsonNow = new BsonDateTime(DateTime.UtcNow);
        BsonDocument bsonDoc = new BsonDocument()
        {
            { "_id", new BsonBinaryData(newElement.Id, GuidRepresentation.Standard) },
            { "ownerId", new BsonBinaryData(model.Owner.Id, GuidRepresentation.Standard) },
            { "parentDocumentId", new BsonBinaryData(model.ParentDocument.Id, GuidRepresentation.Standard) },
            { "type", new BsonString(model.Type) },
            //{ "value", new BsonString(model.Value) },
            { "order", new BsonInt32(model.Order) },
            { "createdAt", bsonNow },
            { "lastUpdatedAt", bsonNow },
        };

        if (!string.IsNullOrWhiteSpace(model.Title))
        {
            bsonDoc.Add("title", new BsonString(model.Title));
        }

        if (_fileTypes.Contains(model.Type))
        {
            string validFileName = _storageManager.GetValidFileName(model.Value);
            bsonDoc.Add("value", new BsonString(validFileName));
        }
        else
        {
            bsonDoc.Add("value", new BsonString(model.Value));
        }

        await _elementCollection.InsertOneAsync(bsonDoc);

        return bsonDoc;
    }
}

public class ElementManager_NewElement_Model : Element_NewElement_FormModel
{
    public App_User_DbModel Owner { get; set; } = null!;
    public App_Document_DbModel ParentDocument { get; set; } = null!;

    public ElementManager_NewElement_Model(
        Element_NewElement_FormModel formModel,
        App_User_DbModel owner,
        App_Document_DbModel parentDoc
    )
    {
        ParentDocumentId = formModel.ParentDocumentId;
        Title = formModel.Title;
        Value = formModel.Value;
        Order = formModel.Order;
        Type = formModel.Type;
        Owner = owner;
        ParentDocument = parentDoc;
    }
}
