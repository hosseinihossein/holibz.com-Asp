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
    readonly Application_DbContext _appDb;
    public ReviewController(
        Application_DbContext appDb
    )
    {
        _appDb = appDb;
    }


    [HttpGet]
    public async Task<IActionResult> GetReviewInfo([FromQuery] Guid reviewId)
    {
        if (reviewId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(reviewId), "Review ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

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
    public async Task<IActionResult> AddLike([FromQuery] Guid reviewId)
    {
        if (reviewId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(reviewId), "Review ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        // return if there's already been such a UserLike entity
        if (await _appDb.UserLikes.AnyAsync(ul => ul.ReviewId == reviewId && ul.UserId == userGuid))
        {
            return Ok();
        }

        // make sure the reviewId exists
        var reviewInfo = await _appDb.Reviews.Where(r => r.Id == reviewId)
        .Select(r => new
        {
            numberOfLikes = r.Likes.Count,
        })
        .FirstOrDefaultAsync();

        if (reviewInfo is null)
        {
            return NotFound($"Couldn't find review with id {reviewId}");
        }

        try
        {
            // add the UserLike entity
            _appDb.UserLikes.Add(new App_UserLike_DbModel { ReviewId = reviewId, UserId = userGuid });
            int updated = await _appDb.SaveChangesAsync();

            if (updated > 0)
            {
                // add the review score
                await _appDb.Reviews.Where(r => r.Id == reviewId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Score, r => r.Score + 1));
            }

            return Ok(new { numberOfLikes = reviewInfo.numberOfLikes + 1 });
        }
        catch (DbUpdateException)
        {
            return Ok(new { reviewInfo.numberOfLikes });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> RemoveLike([FromQuery] Guid reviewId)
    {
        if (reviewId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(reviewId), "Review ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        int deleted = await _appDb.UserLikes
            .Where(ul => ul.ReviewId == reviewId && ul.UserId == userGuid)
            .ExecuteDeleteAsync();

        if (deleted > 0)
        {
            await _appDb.Reviews
                .Where(r => r.Id == reviewId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Score, r => r.Score > 0 ? r.Score - 1 : 0));
        }

        return Ok();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> AddThumbUp([FromQuery] Guid reviewId)
    {
        if (reviewId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(reviewId), "Review ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        var info = await _appDb.Reviews
        .Where(r => r.Id == reviewId)
        .Select(r => new
        {
            thumbInfo = r.Thumbs.FirstOrDefault(t => t.UserId == userGuid), // null if user hasn't voted
            numberOfThumbUps = r.Thumbs.Count(t => t.IsUp)
        })
        .FirstOrDefaultAsync();

        if (info is null)
        {
            return NotFound($"Couldn't find the review with id {reviewId}");
        }

        if (info.thumbInfo is null)
        {
            _appDb.UserThumbs.Add(new App_UserThumb_DbModel
            {
                IsUp = true,
                ReviewId = reviewId,
                UserId = userGuid
            });
            try
            {
                int updated = await _appDb.SaveChangesAsync();

                if (updated > 0)
                {
                    // add the review score
                    await _appDb.Reviews.Where(r => r.Id == reviewId)
                    .ExecuteUpdateAsync(s => s.SetProperty(r => r.Score, r => r.Score + 1));
                }

                return Ok(new { numberOfThumbUps = info.numberOfThumbUps + 1 });
            }
            catch (DbUpdateException)
            {
                return Ok(new { info.numberOfThumbUps });
            }
        }
        else
        {
            if (info.thumbInfo.IsUp)
            {
                return Ok();
            }

            await _appDb.UserThumbs.Where(ut => ut.ReviewId == reviewId && ut.UserId == userGuid)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsUp, true));

            // I don't want to change the score if the user changes from thumb down to thumb up

            return Ok(new { numberOfThumbUps = info.numberOfThumbUps + 1 });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> AddThumbDown([FromQuery] Guid reviewId)
    {
        if (reviewId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(reviewId), "Review ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        var info = await _appDb.Reviews
        .Where(r => r.Id == reviewId)
        .Select(r => new
        {
            thumbInfo = r.Thumbs.FirstOrDefault(t => t.UserId == userGuid), // null if user hasn't voted
            numberOfThumbDowns = r.Thumbs.Count(t => !t.IsUp)
        })
        .FirstOrDefaultAsync();

        if (info is null)
        {
            return NotFound($"Couldn't find the review with id {reviewId}");
        }

        if (info.thumbInfo is null)
        {
            _appDb.UserThumbs.Add(new App_UserThumb_DbModel
            {
                IsUp = false,
                ReviewId = reviewId,
                UserId = userGuid
            });
            try
            {
                int updated = await _appDb.SaveChangesAsync();

                if (updated > 0)
                {
                    // add the review score even when the user thumb downs(score is based on user reaction, not thumb up or down)
                    await _appDb.Reviews.Where(r => r.Id == reviewId)
                    .ExecuteUpdateAsync(s => s.SetProperty(r => r.Score, r => r.Score + 1));
                }

                return Ok(new { numberOfThumbDowns = info.numberOfThumbDowns + 1 });
            }
            catch (DbUpdateException)
            {
                return Ok(new { info.numberOfThumbDowns });
            }
        }
        else
        {
            if (!info.thumbInfo.IsUp)
            {
                return Ok();
            }

            await _appDb.UserThumbs.Where(ut => ut.ReviewId == reviewId && ut.UserId == userGuid)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsUp, false));

            // I don't want to change the score if the user changes from thumb up to thumb down

            return Ok(new { numberOfThumbDowns = info.numberOfThumbDowns + 1 });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> RemoveThumb([FromQuery] Guid reviewId)
    {
        if (reviewId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(reviewId), "Review ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        int deleted = await _appDb.UserThumbs
            .Where(ut => ut.ReviewId == reviewId && ut.UserId == userGuid)
            .ExecuteDeleteAsync();

        if (deleted > 0)
        {
            await _appDb.Reviews
                .Where(r => r.Id == reviewId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Score, r => r.Score > 0 ? r.Score - 1 : 0));
        }

        return Ok();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitStarRate([FromQuery] Guid reviewId, [FromQuery] int rate)
    {
        if (reviewId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(reviewId), "Review ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        rate = Math.Clamp(rate, 1, 5);

        var info = await _appDb.Reviews.Where(r => r.Id == reviewId)
        .Select(r => new
        {
            numberOfRates = r.StarRates.Count,
            rateSum = r.StarRates.Sum(sr => (int)sr.Rate),
            myStarRateInfo = r.StarRates.FirstOrDefault(sr => sr.UserId == userGuid),
        })
        .FirstOrDefaultAsync();

        if (info is null)
        {
            return NotFound($"Couldn't find review with id {reviewId}");
        }

        if (info.myStarRateInfo is null)
        {
            _appDb.UserStarRates.Add(new App_UserStarRate_DbModel
            {
                Rate = (byte)rate,
                ReviewId = reviewId,
                UserId = userGuid
            });

            try
            {
                int updated = await _appDb.SaveChangesAsync();

                if (updated > 0)
                {
                    await _appDb.Reviews.Where(r => r.Id == reviewId)
                    .ExecuteUpdateAsync(s => s.SetProperty(r => r.Score, r => r.Score + 1));
                }

                return Ok(new { rateSum = info.rateSum + rate, numberOfRates = info.numberOfRates + 1 });
            }
            catch (DbUpdateException)
            {
                return Ok(new { info.rateSum, info.numberOfRates });
            }
        }
        else
        {
            if ((int)info.myStarRateInfo.Rate == rate)
            {
                return Ok(new { info.rateSum, info.numberOfRates });
            }

            await _appDb.UserStarRates
            .Where(sr => sr.ReviewId == reviewId && sr.UserId == userGuid)
            .ExecuteUpdateAsync(s => s.SetProperty(sr => sr.Rate, (byte)rate));

            return Ok(new { rateSum = info.rateSum + rate - info.myStarRateInfo.Rate, info.numberOfRates });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetCommentIdsOfReview(
        [FromQuery] Guid reviewId,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 10
    )
    {
        if (reviewId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(reviewId), "Review ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        take = Math.Clamp(take, 1, 50);
        skip = Math.Max(0, skip);

        string? nameIdentifier = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? myGuid =
            Guid.TryParseExact(nameIdentifier, "D", out Guid parsedGuid)
            ? parsedGuid
            : null;

        IQueryable<App_Comment_DbModel> baseQuery = _appDb.Comments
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
        if (commentId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(commentId), "Comment ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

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
    public async Task<IActionResult> DeleteComment([FromQuery] Guid commentId, [FromQuery] Guid mainDocId)
    {
        if (commentId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(commentId), "Comment ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (mainDocId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(mainDocId), "Main Document ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        var info = await _appDb.Comments
        .Where(c => c.Id == commentId && c.ParentReview.MainDocumentId == mainDocId)
        .Select(c => new
        {
            writerId = c.WriterId,
            mainDocOwnerId = c.ParentReview.MainDocument.OwnerId,
            parentReviewId = c.ParentReviewId,
        })
        .FirstOrDefaultAsync();

        if (info is null)
        {
            return NotFound("Comment not found.");
        }
        else if (info.writerId != userGuid && info.mainDocOwnerId != userGuid)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "You're not allowed to delete this comment.");
        }

        await _appDb.Comments
            .Where(c => c.Id == commentId)
            .ExecuteDeleteAsync();

        await _appDb.Reviews
            .Where(r => r.Id == info.parentReviewId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Score, r => r.Score > 0 ? r.Score - 1 : 0));


        return Ok(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> SubmitComment([FromForm] Guid reviewId, [FromForm] Guid mainDocId,
    [FromForm][StringLength(2000)] string commentText)
    {
        if (reviewId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(reviewId), "Review ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (mainDocId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(mainDocId), "Main Document ID cannot be empty.");
            return ValidationProblem(ModelState);
        }

        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        commentText = commentText.Trim();
        if (commentText.Length == 0)
        {
            ModelState.AddModelError("commentText", "Comment cannot be empty!");
            return BadRequest(ModelState);
        }

        // make sure the reviewId exists
        if (!await _appDb.Reviews.AnyAsync(r => r.Id == reviewId && r.MainDocumentId == mainDocId))
        {
            return NotFound($"Couldn't find the review.");
        }

        App_Comment_DbModel newComment = new App_Comment_DbModel
        {
            ParentReviewId = reviewId,
            WriterId = userGuid,
            Text = commentText,
            Review = new() { MainDocumentId = mainDocId },
        };
        _appDb.Comments.Add(newComment);
        int updated = await _appDb.SaveChangesAsync();

        if (updated > 0)
        {
            // add the review score
            await _appDb.Reviews.Where(r => r.Id == reviewId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Score, r => r.Score + 1));

            return Ok(new { success = true, commentId = newComment.Id });
        }
        return Ok(new { success = false });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> PinComment([FromQuery] Guid commentId)
    {
        if (commentId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(commentId), "Comment ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        var info = await _appDb.Comments
        .Where(c => c.Id == commentId)
        .Select(c => new
        {
            mainDocOwnerId = c.ParentReview.MainDocument.OwnerId,
        })
        .FirstOrDefaultAsync();

        if (info == null)
        {
            return NotFound("Comment not found.");
        }
        else if (info.mainDocOwnerId != userGuid)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "You don't have permission to pin this comment.");
        }

        await _appDb.Comments
        .Where(c => c.Id == commentId)
        .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsPinned, true));

        return Ok(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> UnPinComment([FromQuery] Guid commentId)
    {
        if (commentId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(commentId), "Comment ID cannot be empty.");
            return ValidationProblem(ModelState);
        }
        if (!Guid.TryParseExact(User.FindFirstValue(ClaimTypes.NameIdentifier), "D", out Guid userGuid))
        {
            return BadRequest("Couldn't parse user id!");
        }

        var info = await _appDb.Comments
        .Where(c => c.Id == commentId)
        .Select(c => new
        {
            mainDocOwnerId = c.ParentReview.MainDocument.OwnerId,
        })
        .FirstOrDefaultAsync();

        if (info == null)
        {
            return NotFound("Comment not found.");
        }
        else if (info.mainDocOwnerId != userGuid)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "You don't have permission to unpin this comment.");
        }

        await _appDb.Comments
        .Where(c => c.Id == commentId)
        .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsPinned, false));

        return Ok(new { success = true });
    }


}