using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AspApp.Database;
using AspApp.Helpers;
using AspApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;
using OpenIddict.Abstractions;

namespace AspApp.Controllers;

[ApiController]
[Route("/api/[controller]/[action]")]
public class LibraryController : ControllerBase
{
    readonly IMongoCollection<BsonDocument> _libraryCollection;
    readonly Application_DbContext _appDb;
    readonly LibraryManager _libraryManager;
    readonly BsonManager _bsonManager;
    readonly StorageManager _storageManager;

    public LibraryController(
        IMongoDatabase mongoAppDb,
        MongoDbConfigs mongoDbConfigs,
        Application_DbContext appDb,
        LibraryManager libraryManager,
        BsonManager bsonManager,
        StorageManager storageManager
    )
    {
        _libraryCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.LibraryCollection);
        _appDb = appDb;
        _libraryManager = libraryManager;
        _bsonManager = bsonManager;
        _storageManager = storageManager;
    }


    [HttpGet]
    public async Task<IActionResult> GetLibraryCardInfo([FromQuery] Guid libId)
    {
        if (libId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(libId), "Library ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        BsonDocument? bsonDoc = await _bsonManager.GetFirstBsonDoc(_libraryCollection, libId);

        if (bsonDoc is null)
        {
            return NotFound(new { message = "Library not found!" });
        }

        return Ok(_bsonManager.BsonToDictionary(bsonDoc));
    }

    [HttpGet]
    public async Task<IActionResult> GetLibraryIdsOfUser([FromQuery] Guid userId)
    {
        if (userId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(userId), "User ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        // postgres
        Guid[] libIds = await _appDb.Users.Where(u => u.Id == userId)
        .SelectMany(u => u.Libraries)
        .Select(l => l.Id)
        .ToArrayAsync();

        return Ok(new { libIds });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    [RequestSizeLimit(256 * 1024)]//120 KB for image and some extra for other data like title, description ...
    public async Task<IActionResult> SubmitNewLibrary([FromForm] Library_NewLibrary_FormModel formModel)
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

        LibraryManager_NewLib_Model model = new(formModel, user);
        await _libraryManager.CreateNewLib(model);

        return Ok(new { success = true });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitTitle([FromForm] Library_SubmitTitle_FormModel formModel)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(formModel.LibraryId, "D", out Guid libGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        /*bool libExist = await _appDb.Libraries.AnyAsync(l => l.Id == libGuid && l.OwnerId == userGuid);
        if (!libExist)
        {
            ModelState.AddModelError("Library", "Your Library Not Found!");
            return BadRequest(ModelState);
        }*/

        //update library title document on mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(libGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update.Set("title", new BsonString(formModel.Title));
        var result = await _libraryCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            return Ok(new { success = true });
        }
        return Ok(new { success = false });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitDescription([FromForm] Library_SubmitDescription_FormModel formModel)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(formModel.LibraryId, "D", out Guid libGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        //update library description document on mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(libGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update.Set("description", new BsonString(formModel.Description));
        var result = await _libraryCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            return Ok(new { success = true });
        }
        return Ok(new { success = false });
    }




}