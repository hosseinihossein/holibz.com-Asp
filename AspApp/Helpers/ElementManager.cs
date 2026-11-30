using AspApp.Database;
using AspApp.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AspApp.Helpers;

public class ElementManager
{
    readonly Application_DbContext _appDb;
    readonly IMongoCollection<BsonDocument> _docCollection;
    readonly IWebHostEnvironment _env;
    readonly StorageManager _storageManager;
    public ElementManager(
        Application_DbContext appDb,
        IMongoDatabase mongoAppDb,
        MongoDbConfigs mongoDbConfigs,
        IWebHostEnvironment env,
        StorageManager storageManager
    )
    {
        _appDb = appDb;
        _docCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.ElementCollection);
        _env = env;
        _storageManager = storageManager;
    }

    public async Task CreateNewElement(ElementManager_NewElement_Model model)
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
        /*BsonDocument bsonDoc;
        if (model.File is not null)
        {
            string fileLinkPath = await SaveFileAndGetUrl(model.File);
            bsonDoc = new BsonDocument()
            {
                { "_id", new BsonBinaryData(newElement.Id, GuidRepresentation.Standard) },
                { "ownerId", new BsonBinaryData(newElement.OwnerId, GuidRepresentation.Standard) },
                { "parentDocumentId", new BsonBinaryData(newElement.ParentDocumentId, GuidRepresentation.Standard) },
                { "type", new BsonString(model.Type) },
                { "value", new BsonString(fileLinkPath) },
                { "order", new BsonInt32(model.Order) },
                { "createdAt", new BsonDateTime(DateTime.UtcNow) },
                //{ "lastUpdatedAt", new BsonDateTime(DateTime.UtcNow) },
            };
        }
        else
        {
        }*/
        BsonDocument bsonDoc = new BsonDocument()
        {
            { "_id", new BsonBinaryData(newElement.Id, GuidRepresentation.Standard) },
            { "ownerId", new BsonBinaryData(newElement.OwnerId, GuidRepresentation.Standard) },
            { "parentDocumentId", new BsonBinaryData(newElement.ParentDocumentId, GuidRepresentation.Standard) },
            { "type", new BsonString(model.Type) },
            { "value", new BsonString(model.Value ?? string.Empty) },
            { "order", new BsonInt32(model.Order) },
            { "createdAt", new BsonDateTime(DateTime.UtcNow) },
            //{ "lastUpdatedAt", new BsonDateTime(DateTime.UtcNow) },
        };

        if (!string.IsNullOrWhiteSpace(model.Title))
        {
            bsonDoc.Add("title", new BsonString(model.Title));
        }

        await _docCollection.InsertOneAsync(bsonDoc);
    }

    public async Task<string> SaveFileAndGetUrl(Element_ElementFile_FormModel formModel)
    {
        string fileName = formModel.UploadId + ".chunks";
        string fileFullPath = Path.Combine(_storageManager.ElementFileDirInfo.FullName, fileName);
        using (FileStream fs = new FileStream(fileFullPath, FileMode.Append, FileAccess.Write))
        {
            await formModel.ChunkBlob.CopyToAsync(fs);
        }

        return Path.Combine(
            "/" +
            _storageManager.StorageDirInfo.Name,
            _storageManager.ElementFileDirInfo.Name,
            fileName
        );
    }

    public void DeleteFile(string fileUrl)
    {
        string fileFullPath = Path.Combine(_env.ContentRootPath, fileUrl);

        if (File.Exists(fileFullPath))
        {
            File.Delete(fileFullPath);
        }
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
