using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AspApp.Helpers;
using AspApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AspApp.Controllers;

[ApiController]
[Route("/api/[controller]/[action]")]
public class StorageController : ControllerBase
{
    readonly BsonManager _bsonManager;
    readonly IMongoCollection<BsonDocument> _profileCollection;
    readonly IMongoCollection<BsonDocument> _libraryCollection;
    readonly IMongoCollection<BsonDocument> _shelfCollection;
    readonly IMongoCollection<BsonDocument> _documentCollection;
    readonly IMongoCollection<BsonDocument> _elementCollection;
    readonly StorageManager _storageManager;
    public StorageController(
        BsonManager bsonManager,
        IMongoDatabase mongoAppDb,
        MongoDbConfigs mongoDbConfigs,
        StorageManager storageManager
    )
    {
        _bsonManager = bsonManager;
        _profileCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.ProfileCollection);
        _libraryCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.LibraryCollection);
        _shelfCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.ShelfCollection);
        _documentCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.DocumentCollection);
        _elementCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.ElementCollection);
        _storageManager = storageManager;
    }



    // ********** User Account **********
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    [RequestSizeLimit(128 * 1024)]//128 KB
    public async Task<IActionResult> SubmitUserImage([FromForm] Storage_UserImage_FormModel formModel)
    {
        string? userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParseExact(userIdString, "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        // save new user avatar
        var saveResult = await _storageManager.SaveUserAvatar(userGuid, formModel.UserImageFile);

        //update avatarId for user profile document on mongodb
        var filter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var update = Builders<BsonDocument>.Update
        .Set("hasImage", new BsonBoolean(true))
        .Set("imageSize", new BsonDecimal128(saveResult.SizeKB))
        .Inc("imageVersion", new BsonInt32(1));

        var result = await _profileCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            return Ok(new { success = true });
        }

        return Ok(new { success = false });
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> DeleteUserImage()
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        //update avatarId for user profile document on mongodb
        var filter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var update = Builders<BsonDocument>.Update
        .Unset("hasImage").Unset("imageSize");//.Unset("imageVersion");

        var result = await _profileCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            //delete file
            _storageManager.DeleteUserAvatar(userGuid);
            return Ok(new { success = true });
        }

        return Ok(new { success = false });
    }

    [HttpGet]
    public async Task<IActionResult> GetUserImage([FromQuery][StringLength(36)] string userId)
    {
        if (!Guid.TryParseExact(userId, "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        string imagePath = _storageManager.UserAvatarPath(userGuid);
        if (System.IO.File.Exists(imagePath))
        {
            return PhysicalFile(imagePath, "application/octet-stream", "avatar", true);
        }
        return NotFound("User Image Not Found!");
    }



    // ********** Library **********
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    [RequestSizeLimit(256 * 1024)] // 120 KB plus extra other data
    public async Task<IActionResult> SubmitLibraryImage([FromForm] Storage_LibraryImage_FormModel formModel)
    {
        string? userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParseExact(userIdString, "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(formModel.LibraryId, "D", out Guid libGuid))
        {
            ModelState.AddModelError("Library", "Couldn't parse the Library id!");
            return BadRequest(ModelState);
        }

        // save new image
        var saveResult = await _storageManager.SaveLibraryImage(userGuid, libGuid, formModel.ImageFile);

        //update mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(libGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update
        .Set("hasImage", new BsonBoolean(true))
        .Set("imageSize", new BsonDecimal128(saveResult.SizeKB))
        .Inc("imageVersion", new BsonInt32(1));

        var result = await _libraryCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            return Ok(new { success = true });
        }

        return Ok(new { success = false });
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> DeleteLibraryImage([FromQuery][StringLength(36)] string libraryId)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(libraryId, "D", out Guid libGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        //update mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(libGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update
        .Unset("hasImage").Unset("imageSize");

        var result = await _libraryCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            //delete file
            _storageManager.DeleteLibraryImage(userGuid, libGuid);
            return Ok(new { success = true });
        }

        return Ok(new { success = false });
    }

    [HttpGet]
    public async Task<IActionResult> GetLibraryImage([FromQuery][StringLength(36)] string userId,
    [FromQuery][StringLength(36)] string libId)
    {
        if (!Guid.TryParseExact(userId, "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }
        if (!Guid.TryParseExact(libId, "D", out Guid libGuid))
        {
            ModelState.AddModelError("Library", "Couldn't parse Library id!");
            return BadRequest(ModelState);
        }

        string imagePath = _storageManager.LibraryImagePath(userGuid, libGuid);
        if (System.IO.File.Exists(imagePath))
        {
            return PhysicalFile(imagePath, "application/octet-stream", "image", true);
        }
        return NotFound("Library Image Not Found!");
    }



    // ********** Shelf **********
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    [RequestSizeLimit(256 * 1024)] // 120 KB plus extra other data
    public async Task<IActionResult> SubmitShelfImage([FromForm] Storage_ShelfImage_FormModel formModel)
    {
        string? userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParseExact(userIdString, "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(formModel.ShelfId, "D", out Guid shelfGuid))
        {
            ModelState.AddModelError("Shelf", "Couldn't parse the Shelf id!");
            return BadRequest(ModelState);
        }

        // save new image
        var saveResult = await _storageManager.SaveShelfImage(userGuid, shelfGuid, formModel.ImageFile);

        //update mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(shelfGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update
        .Set("hasImage", new BsonBoolean(true))
        .Set("imageSize", new BsonDecimal128(saveResult.SizeKB))
        .Inc("imageVersion", new BsonInt32(1));

        var result = await _shelfCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            return Ok(new { success = true });
        }

        return Ok(new { success = false });
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> DeleteShelfImage([FromQuery][StringLength(36)] string shelfId)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(shelfId, "D", out Guid shelfGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        //update mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(shelfGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update
        .Unset("hasImage").Unset("imageSize");

        var result = await _shelfCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            //delete file
            _storageManager.DeleteShelfImage(userGuid, shelfGuid);
            return Ok(new { success = true });
        }

        return Ok(new { success = false });
    }

    [HttpGet]
    public async Task<IActionResult> GetShelfImage([FromQuery][StringLength(36)] string userId,
    [FromQuery][StringLength(36)] string shelfId)
    {
        if (!Guid.TryParseExact(userId, "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }
        if (!Guid.TryParseExact(shelfId, "D", out Guid shelfGuid))
        {
            ModelState.AddModelError("Shelf", "Couldn't parse Shelf id!");
            return BadRequest(ModelState);
        }

        string imagePath = _storageManager.ShelfImagePath(userGuid, shelfGuid);
        if (System.IO.File.Exists(imagePath))
        {
            return PhysicalFile(imagePath, "application/octet-stream", "image", true);
        }
        return NotFound("Shelf Image Not Found!");
    }



    // ********** Document **********
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    [RequestSizeLimit(256 * 1024)] // 120 KB plus extra other data
    public async Task<IActionResult> SubmitDocumentImage([FromForm] Storage_DocumentImage_FormModel formModel)
    {
        string? userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParseExact(userIdString, "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(formModel.DocumentId, "D", out Guid docGuid))
        {
            ModelState.AddModelError("Document", "Couldn't parse the Document id!");
            return BadRequest(ModelState);
        }

        // save new image
        var saveResult = await _storageManager.SaveDocumentImage(userGuid, docGuid, formModel.ImageFile);

        //update mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(docGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update
        .Set("hasImage", new BsonBoolean(true))
        .Set("imageSize", new BsonDecimal128(saveResult.SizeKB))
        .Inc("imageVersion", new BsonInt32(1));

        var result = await _documentCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            return Ok(new { success = true });
        }

        return Ok(new { success = false });
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> DeleteDocumentImage([FromQuery][StringLength(36)] string documentId)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(documentId, "D", out Guid docGuid))
        {
            ModelState.AddModelError("Document", "Couldn't parse Document id!");
            return BadRequest(ModelState);
        }

        //update mongodb
        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(docGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update
        .Unset("hasImage").Unset("imageSize");

        var result = await _documentCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            //delete file
            _storageManager.DeleteDocumentImage(userGuid, docGuid);
            return Ok(new { success = true });
        }

        return Ok(new { success = false });
    }

    [HttpGet]
    public async Task<IActionResult> GetDocumentImage([FromQuery][StringLength(36)] string userId,
    [FromQuery][StringLength(36)] string docId)
    {
        if (!Guid.TryParseExact(userId, "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }
        if (!Guid.TryParseExact(docId, "D", out Guid docGuid))
        {
            ModelState.AddModelError("Document", "Couldn't parse Document id!");
            return BadRequest(ModelState);
        }

        string imagePath = _storageManager.DocumentImagePath(userGuid, docGuid);
        if (System.IO.File.Exists(imagePath))
        {
            return PhysicalFile(imagePath, "application/octet-stream", "image", true);
        }
        return NotFound("Document Image Not Found!");
    }



    // ********** Element **********
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    [RequestSizeLimit((1 * 1024 * 1024) + (128 * 1024))] // 1 MB for file and 128 KB for other data
    public async Task<IActionResult> SubmitElementFile([FromForm] Storage_ElementFile_FormModel formModel)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse the user id!");
            return BadRequest(ModelState);
        }

        if (!Guid.TryParseExact(formModel.ElementId, "D", out Guid elmntGuid))
        {
            ModelState.AddModelError("Element", "Couldn't parse the Element id!");
            return BadRequest(ModelState);
        }

        if (formModel.ChunkIndex >= formModel.TotalChunks)
        {
            ModelState.AddModelError("ChunkIndex", "ChunkIndex cannot exceed total chunks!");
            return BadRequest(ModelState);
        }

        var saveResult = await _storageManager.SaveElementFile(userGuid, elmntGuid, formModel.FileName, formModel.ChunkBlob);
        if (saveResult.ValidName != formModel.FileName)
        {
            // delete the received chunk file and return BadRequest
            _storageManager.DeleteElementDirectory(userGuid, elmntGuid);

            ModelState.AddModelError("FileName", "Couldn't validate the file name!");
            return BadRequest(ModelState);
        }

        //update mongodb
        BsonDocument fileUploadStatusBsonDoc;
        if (formModel.ChunkIndex == formModel.TotalChunks - 1)
        {
            fileUploadStatusBsonDoc = new BsonDocument()
            {
                { "completed", new BsonBoolean(true) },
                { "size", new BsonDecimal128(saveResult.SizeKB)}
            };
        }
        else
        {
            fileUploadStatusBsonDoc = new BsonDocument()
            {
                { "completed", new BsonBoolean(false) },
                { "chunkIndex", new BsonInt32(formModel.ChunkIndex) }
            };
        }

        var idFilter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(elmntGuid, GuidRepresentation.Standard));

        var ownerFilter = Builders<BsonDocument>.Filter
        .Eq("ownerId", new BsonBinaryData(userGuid, GuidRepresentation.Standard));

        var filter = Builders<BsonDocument>.Filter.And(idFilter, ownerFilter);

        var update = Builders<BsonDocument>.Update
        .Set("fileUploadStatus", fileUploadStatusBsonDoc);

        var result = await _elementCollection.UpdateOneAsync(filter, update);

        if (result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount > 0)
        {
            return Ok(_bsonManager.BsonToDictionary(fileUploadStatusBsonDoc));
        }

        // if result is not successfull, then delete the received chunk file and return BadRequest
        _storageManager.DeleteElementDirectory(userGuid, elmntGuid);

        ModelState.AddModelError("Element", "Couldn't find the element!");
        return BadRequest(ModelState);
    }

    [HttpGet]
    public async Task<IActionResult> GetElementFile([FromQuery][StringLength(36)] string userId,
    [FromQuery][StringLength(36)] string elementId, [FromQuery][StringLength(64)] string fileName)
    {
        if (!Guid.TryParseExact(userId, "D", out Guid userGuid))
        {
            ModelState.AddModelError("User", "Couldn't parse user id!");
            return BadRequest(ModelState);
        }
        if (!Guid.TryParseExact(elementId, "D", out Guid elmntGuid))
        {
            ModelState.AddModelError("Element", "Couldn't parse Element id!");
            return BadRequest(ModelState);
        }

        string filePath = _storageManager.ElementFilePath(userGuid, elmntGuid, fileName);
        if (System.IO.File.Exists(filePath))
        {
            return PhysicalFile(filePath, "application/octet-stream", fileName, true);
        }
        return NotFound("Element File Not Found!");
    }


}