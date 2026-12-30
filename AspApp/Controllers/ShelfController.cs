using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AspApp.Database;
using AspApp.Helpers;
using AspApp.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AspApp.Controllers;

[ApiController]
[Route("/api/[controller]/[action]")]
public class ShelfController : ControllerBase
{
    readonly IMongoCollection<BsonDocument> _shelfCollection;
    readonly Application_DbContext _appDb;
    readonly ShelfManager _shelfManager;
    readonly BsonManager _bsonManager;
    readonly StorageManager _storageManager;
    public ShelfController(
        IMongoDatabase mongoAppDb,
        MongoDbConfigs mongoDbConfigs,
        Application_DbContext appDb,
        ShelfManager shelfManager,
        BsonManager bsonManager,
        StorageManager storageManager
    )
    {
        _shelfCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.ShelfCollection);
        _appDb = appDb;
        _shelfManager = shelfManager;
        _bsonManager = bsonManager;
        _storageManager = storageManager;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    [RequestSizeLimit(256 * 1024)]//120 KB for image and some extra for other data like title, description ...
    public async Task<IActionResult> SubmitNewShelf([FromForm] Shelf_NewShelf_FormModel formModel)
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

        var parentLib = await _appDb.Libraries
        .FirstOrDefaultAsync(l => l.Id == formModel.ParentLibId && l.OwnerId == userGuid);
        if (parentLib is null)
        {
            ModelState.AddModelError("ParentLib", "The parent library not found!");
            return BadRequest(ModelState);
        }

        ShelfManager_NewShelf_Model shelfManager_NewShelf_Model = new(formModel, user, parentLib);
        await _shelfManager.CreateNewShelf(shelfManager_NewShelf_Model);

        return Ok(new { success = true });
    }

    [HttpGet]
    public async Task<IActionResult> GetShelfIdsOfLibrary([FromQuery] Guid libId)
    {
        if (libId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(libId), "Library ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        // postgres
        Guid[] shelfIds = await _appDb.Libraries.Where(l => l.Id == libId)
        .SelectMany(l => l.Shelves)
        .Select(lsh => lsh.ShelfId)
        .ToArrayAsync();

        return Ok(new { shelfIds });
    }

    [HttpGet]
    public async Task<IActionResult> GetShelfCardInfo([FromQuery] Guid shelfId)
    {
        if (shelfId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(shelfId), "Shelf ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        var bsonDoc = await _bsonManager.GetFirstBsonDoc(_shelfCollection, shelfId);

        if (bsonDoc is null)
        {
            return NotFound(new { message = "Shelf not found!" });
        }

        return Ok(_bsonManager.BsonToDictionary(bsonDoc));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitTitle([FromForm] Shelf_SubmitTitle_FormModel formModel)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(formModel.ShelfId, "D", out Guid shelfGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        /*bool libExist = await _appDb.Libraries.AnyAsync(l => l.Id == libGuid && l.OwnerId == userGuid);
        if (!libExist)
        {
            ModelState.AddModelError("Shelf", "Your Shelf Not Found!");
            return BadRequest(ModelState);
        }*/

        //update shelf title document on mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(shelfGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update.Set("title", new BsonString(formModel.Title));
        var result = await _shelfCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            return Ok(new { success = true });
        }
        return Ok(new { success = false });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitDescription([FromForm] Shelf_SubmitDescription_FormModel formModel)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(formModel.ShelfId, "D", out Guid shelfGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        //update shelf description document on mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(shelfGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update.Set("description", new BsonString(formModel.Description));
        var result = await _shelfCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            return Ok(new { success = true });
        }
        return Ok(new { success = false });
    }


}