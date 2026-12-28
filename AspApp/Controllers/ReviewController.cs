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
public class ReviewController : ControllerBase
{
    //readonly IMongoCollection<BsonDocument> _reviewCollection;
    //readonly BsonManager _bsonManager;
    readonly Application_DbContext _appDb;
    public ReviewController(
        //IMongoDatabase mongoAppDb,
        //MongoDbConfigs mongoDbConfigs,
        //BsonManager bsonManager,
        Application_DbContext appDb
    )
    {
        //_reviewCollection = mongoAppDb.GetCollection<BsonDocument>(mongoDbConfigs.ReviewCollection);
        //_bsonManager = bsonManager;
        _appDb = appDb;
    }


    [HttpGet]
    public async Task<IActionResult> GetReviewInfo([FromQuery] Guid reviewId)
    {
        string? nameIdentifier = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? myGuid =
            Guid.TryParseExact(nameIdentifier, "D", out Guid parsedGuid)
            ? parsedGuid
            : null;

        var reviewInfo = await _appDb.Reviews
            .AsNoTracking()
            .Where(r => r.Id == reviewId)
            .Select(r => new Review_Review_InfoModel
            {
                NumberOfComments = r.Comments.Count,
                NumberOfLikes = r.Likes.Count,
                ILiked = myGuid != null && r.Likes.Any(ul => ul.UserId == myGuid),
                NumberOfThumbUps = r.Thumbs.Count(t => t.IsUp),
                IThumbUp = myGuid != null && r.Thumbs.Any(t => t.UserId == myGuid && t.IsUp),
                NumberOfThumbDowns = r.Thumbs.Count(t => !t.IsUp),
                IThumbDown = myGuid != null && r.Thumbs.Any(t => t.UserId == myGuid && !t.IsUp),
                StarRate = new Review_StarRate_InfoModel
                {
                    MyRate = myGuid != null
                        ? r.StarRates.Where(sr => sr.UserId == myGuid).Select(sr => (int)sr.Rate).FirstOrDefault()
                        : 0,
                    NumberOfRates = r.StarRates.Count,
                    RateSum = r.StarRates.Sum(sr => (int?)sr.Rate) ?? 0,
                },
            })
            .FirstOrDefaultAsync();

        if (reviewInfo == null)
        {
            return NotFound("Couldn't find the review!");
        }

        return Ok(reviewInfo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitToggleLike([FromQuery] Guid reviewId)
    {
        //return { numberOfLikes: number }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitToggleThumbUp([FromQuery] Guid reviewId)
    {
        // return { numberOfThumbUps: number }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitToggleThumbDown([FromQuery] Guid reviewId)
    {
        // return { numberOfThumbDowns: number }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitStarRate([FromQuery] Guid reviewId, [FromQuery] int rate)
    {
        // return { rateSum: number, numberOfRates: number }
    }

    [HttpGet]
    public async Task<IActionResult> GetCommentIdsOfReview(
        [FromQuery] Guid reviewId,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 10
    )
    {
        take = Math.Clamp(take, 1, 50);
        skip = Math.Max(0, skip);

        string? nameIdentifier = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? myGuid =
            Guid.TryParseExact(nameIdentifier, "D", out Guid parsedGuid)
            ? parsedGuid
            : null;

        var baseQuery = _appDb.Comments
            .AsNoTracking()
            .Where(c => c.ParentReviewId == reviewId);

        IOrderedQueryable<App_Comment_DbModel> orderedQuery = myGuid != null
            ? baseQuery
                .OrderByDescending(c => c.IsPinned)
                .ThenByDescending(c => c.WriterId == myGuid.Value)
                .ThenByDescending(c => c.Writer.Followers.Any(f => f.FollowerId == myGuid.Value))
            : baseQuery
                .OrderByDescending(c => c.IsPinned);

        Guid[] commentIds = await orderedQuery
            .ThenByDescending(c => c.Review.Score)
            .ThenByDescending(c => c.CreatedAt)
            .Skip(skip)
            .Take(take)
            .Select(c => c.Id)
            .ToArrayAsync();

        return Ok(commentIds);
    }

    [HttpGet]
    public async Task<IActionResult> GetCommentInfo([FromQuery] Guid commentId)
    {
        var commentInfo = await _appDb.Comments.Where(c => c.Id == commentId)
        .AsNoTracking()
        .Select(c => new Review_Comment_Info
        {
            CreatedAt = c.CreatedAt,
            IsPinned = c.IsPinned,
            ParentReviewId = c.ParentReviewId,
            Text = c.Text,
            WriterId = c.WriterId,
            ReviewId = c.Review.Id,
        })
        .FirstOrDefaultAsync();

        if (commentInfo == null)
        {
            return NotFound("Couldn't find the comment!");
        }

        return Ok(commentInfo);
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> DeleteComment([FromQuery] Guid commentId)
    {
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        await using var transaction = await _appDb.Database.BeginTransactionAsync();

        Guid? parentReviewId = await _appDb.Comments
            .Where(c => c.Id == commentId && c.WriterId == userGuid)
            .Select(c => (Guid?)c.ParentReviewId)
            .FirstOrDefaultAsync();

        if (parentReviewId == null)
        {
            return NotFound("Comment not found or you don't have permission to delete it.");
        }

        await _appDb.Comments
            .Where(c => c.Id == commentId)
            .ExecuteDeleteAsync();

        await _appDb.Reviews
            .Where(r => r.Id == parentReviewId.Value)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Score, r => r.Score - 1));

        await transaction.CommitAsync();

        return Ok(new { success = true });
    }



}