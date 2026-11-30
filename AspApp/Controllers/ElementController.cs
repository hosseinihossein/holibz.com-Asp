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
    public ElementController(
        IMongoDatabase mongoAppDb,
        MongoDbConfigs mongoDbConfigs,
        Application_DbContext appDb,
        BsonManager bsonManager,
        ElementManager elmntManager
    )
    {
        _elementCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.ElementCollection);
        _appDb = appDb;
        _bsonManager = bsonManager;
        _elmntManager = elmntManager;
    }

    [HttpGet]
    public async Task<IActionResult> GetElementInfoModelsOfDoc([FromQuery][StringLength(36)] string docId)
    {
        if (!Guid.TryParseExact(docId, "D", out Guid docGuid))
        {
            ModelState.AddModelError("Document", "Couldn't parse the Document id!");
            return BadRequest(ModelState);
        }

        Dictionary<string, object> condition = new()
        {
            {"parentDocumentId", docGuid}
        };
        List<BsonDocument> bsonDocs = await _bsonManager.GetAllBsonDoc(_elementCollection, condition);

        Dictionary<string, object?>[] bsonDocArray = [.. bsonDocs.Select(_bsonManager.BsonToDictionary)];

        return Ok(bsonDocArray);
    }

    [HttpGet]
    public async Task<IActionResult> GetElementInfo([FromQuery][StringLength(36)] string elementId)
    {
        if (!Guid.TryParseExact(elementId, "D", out Guid elmntGuid))
        {
            ModelState.AddModelError("Element", "Couldn't parse the Element id!");
            return BadRequest(ModelState);
        }

        var bsonDoc = await _bsonManager.GetFirstBsonDoc(_elementCollection, elmntGuid);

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
        await _elmntManager.CreateNewElement(newElmnt_Model);

        return Ok(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    [RequestSizeLimit(6 * 1024 * 1024)] // 5 MB for file and 1 MB for other data
    public async Task<IActionResult> SubmitFile([FromForm] Element_ElementFile_FormModel formModel)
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

        string fileUrl = await _elmntManager.SaveFileAndGetUrl(formModel);

        if (formModel.ChunkIndex == formModel.TotalChunks - 1)
        {
            return Ok(new { Completed = true, FileUrl = fileUrl });
        }

        return Ok(new { Completed = false, ChunkIndex = formModel.ChunkIndex });
    }

}