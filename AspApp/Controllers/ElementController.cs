using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AspApp.Database;
using AspApp.Helpers;
using AspApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AspApp.Controllers;

[ApiController]
[Route("/api/[controller]/[action]")]
public class ElementController : ControllerBase
{
    readonly IMongoCollection<BsonDocument> _elementCollection;
    readonly BsonManager _bsonManager;
    readonly Application_DbContext _appDb;
    readonly ElementManager _elmntManager;
    readonly StorageManager _storageManager;
    public ElementController(
        IMongoDatabase mongoAppDb,
        MongoDbConfigs mongoDbConfigs,
        Application_DbContext appDb,
        BsonManager bsonManager,
        ElementManager elmntManager,
        StorageManager storageManager
    )
    {
        _elementCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.ElementCollection);
        _appDb = appDb;
        _bsonManager = bsonManager;
        _elmntManager = elmntManager;
        _storageManager = storageManager;
    }

    [HttpGet]
    public async Task<IActionResult> GetElementInfoModelsOfDoc([FromQuery] Guid docId)
    {
        if (docId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(docId), "Document ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        Dictionary<string, object> condition = new()
        {
            {"parentDocumentId", docId}
        };
        List<BsonDocument> bsonDocs = await _bsonManager.GetAllBsonDoc(_elementCollection, condition);

        Dictionary<string, object?>[] bsonDocArray = [.. bsonDocs.Select(_bsonManager.BsonToDictionary)];

        return Ok(bsonDocArray);
    }

    [HttpGet]
    public async Task<IActionResult> GetElementInfo([FromQuery] Guid elementId)
    {
        if (elementId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(elementId), "Element ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        var bsonDoc = await _bsonManager.GetFirstBsonDoc(_elementCollection, elementId);

        if (bsonDoc is null)
        {
            return NotFound(new { message = "Element not found!" });
        }

        return Ok(_bsonManager.BsonToDictionary(bsonDoc));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitNewElement([FromForm] Element_NewElement_FormModel formModel)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse the user id!");
            return BadRequest(ModelState);
        }
        var user = await _appDb.Users.FirstOrDefaultAsync(u => u.Id == userGuid);
        if (user is null)
        {
            ModelState.AddModelError("User", $"Couldn't find the user! userId: {userGuid}");
            return BadRequest(ModelState);
        }

        var parentDoc = await _appDb.Documents
        .FirstOrDefaultAsync(d => d.Id == formModel.ParentDocumentId && d.OwnerId == userGuid);
        if (parentDoc is null)
        {
            ModelState.AddModelError("ParentDocument", "The parent document not found!");
            return BadRequest(ModelState);
        }

        ElementManager_NewElement_Model newElmnt_Model = new(formModel, user, parentDoc);
        BsonDocument bsonDoc = await _elmntManager.CreateNewElement(newElmnt_Model);

        //return Ok(_bsonManager.BsonToDictionary(bsonDoc));

        if (_elmntManager._fileTypes.Contains(newElmnt_Model.Type))
        {
            // need to return the _id and value of the new element of type file
            return Ok(new { _id = bsonDoc["_id"].AsGuid.ToString("D"), value = bsonDoc["value"].AsString });
        }
        // need to only return the _id of the new element of non-file type
        return Ok(new { _id = bsonDoc["_id"].AsGuid.ToString("D") });
    }



    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitChanges([FromForm] Element_Changes_FormModel formModel)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse the user id!");
            return BadRequest(ModelState);
        }

        // update mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(formModel.ElementId, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        UpdateDefinition<BsonDocument>? update = null;
        if (formModel.Order is not null && formModel.Order.HasValue)
        {
            if (update is null)
            {
                update = Builders<BsonDocument>.Update
                .Set("order", new BsonInt32(formModel.Order.Value));
            }
            else
            {
                update = update.Set("order", new BsonInt32(formModel.Order.Value));
            }
        }
        if (formModel.Title is not null)
        {
            if (update is null)
            {
                update = Builders<BsonDocument>.Update
                .Set("title", new BsonString(formModel.Title));
            }
            else
            {
                update = update.Set("title", new BsonString(formModel.Title));
            }
        }
        if (formModel.Value is not null)
        {
            if (update is null)
            {
                update = Builders<BsonDocument>.Update
                .Set("value", new BsonString(formModel.Value));
            }
            else
            {
                update = update.Set("value", new BsonString(formModel.Value));
            }
        }

        if (update is not null)
        {
            update = update.Set("lastUpdatedAt", new BsonDateTime(DateTime.UtcNow));
            var result = await _elementCollection.UpdateOneAsync(filter, update);

            if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
            {
                //return await GetElementInfo(formModel.ElementId.ToString("D"));
                return Ok();
            }
        }

        ModelState.AddModelError("SubmitElementChanges", "Couldn't submit element's changes! please check and try again later.");
        return BadRequest(ModelState);
    }


    [HttpDelete]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Delete([FromQuery] Guid elementId)
    {
        if (elementId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(elementId), "Element ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        // delete the file
        _storageManager.DeleteElementDirectory(userGuid, elementId);

        // delete on mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(elementId, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);
        await _elementCollection.DeleteOneAsync(filter);

        // remove from postgres
        await _appDb.Elements.Where(e => e.Id == elementId && e.OwnerId == userGuid).ExecuteDeleteAsync();

        return Ok(new { success = true });
    }


}