using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json.Nodes;
using AspApp.Helpers;
using AspApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
//using OpenIddict.Abstractions;

namespace AspApp.Controllers;

[ApiController]
[Route("/api/[controller]/[action]")]
public class UserProfileController : ControllerBase
{
    readonly IMongoCollection<BsonDocument> _profileCollection;
    readonly BsonManager _bsonManager;

    public UserProfileController(
        IMongoDatabase mongoDb,
        MongoDbConfigs mongoDbConfigs,
        BsonManager bsonManager
    )
    {
        _profileCollection = mongoDb.GetCollection<BsonDocument>(mongoDbConfigs.ProfileCollection);
        _bsonManager = bsonManager;
    }



    [HttpGet]
    public async Task<IActionResult> GetProfileInfo([FromQuery] Guid userId)
    {
        BsonDocument? bsonDoc = await _bsonManager.GetFirstBsonDoc(_profileCollection, userId);

        if (bsonDoc is null)
        {
            return NotFound(new { message = "User not found!" });
        }

        return Ok(_bsonManager.BsonToDictionary(bsonDoc));
    }

    [HttpGet]
    public async Task<IActionResult> GetProfileBrief([FromQuery] Guid userId)
    {
        BsonDocument? bsonDoc = await _bsonManager.GetFirstBsonDoc(_profileCollection, userId,
        ["hasImage", "imageVersion", "avatarUrl"]);

        if (bsonDoc is null)
        {
            return NotFound(new { message = "User not found!" });
        }

        return Ok(_bsonManager.BsonToDictionary(bsonDoc));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitProfileName([FromForm][StringLength(60)] string name)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        //update avatarId for user profile document on mongodb
        var filter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var update = Builders<BsonDocument>.Update.Set("name", new BsonString(name));
        await _profileCollection.UpdateOneAsync(filter, update);

        return Ok(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitDescription([FromForm][StringLength(400)] string description)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        //update avatarId for user profile document on mongodb
        var filter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var update = Builders<BsonDocument>.Update.Set("description", new BsonString(description));
        await _profileCollection.UpdateOneAsync(filter, update);

        return Ok(new { success = true });
    }



}