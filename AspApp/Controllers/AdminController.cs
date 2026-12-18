using System.ComponentModel.DataAnnotations;
using AspApp.Database;
using AspApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AspApp.Controllers;

[ApiController]
[Route("/api/[controller]/[action]")]
public class AdminController : ControllerBase
{
    private readonly UserManager<MyIdentityUser> _userManager;
    //readonly IMongoCollection<BsonDocument> _profileCollection;
    readonly Application_DbContext _appDb;
    public AdminController(
        UserManager<MyIdentityUser> userManager,
        //IMongoDatabase mongoDb,
        //MongoDbConfigs mongoDbConfigs
        Application_DbContext appDb
    )
    {
        _userManager = userManager;
        //_profileCollection = mongoDb.GetCollection<BsonDocument>(mongoDbConfigs.ProfileCollection);
        _appDb = appDb;
    }


    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetUserList(
        [FromQuery][StringLength(60)] string? username,
        [FromQuery][StringLength(128)] string? email,
        [FromQuery] DateTime? createdAtStart,
        [FromQuery] DateTime? createdAtEnd,
        [FromQuery] bool? emailConfirmed,
        [FromQuery] int pageIndex = 0,
        [FromQuery][StringLength(60)] string sortActive = "CreatedAt",
        [FromQuery][StringLength(10)] string sortDirection = "desc"
    )
    {
        int length = await _userManager.Users
        .Where(u =>
            (username == null || u.NormalizedUserName == _userManager.NormalizeName(username)) &&
            (email == null || u.NormalizedEmail == _userManager.NormalizeEmail(email)) &&
            (createdAtStart == null || u.CreatedAt >= createdAtStart) &&
            (createdAtEnd == null || u.CreatedAt <= createdAtEnd) &&
            (emailConfirmed == null || u.EmailConfirmed == emailConfirmed)
        )
        .CountAsync();

        // Note: we need to temporarily save the result from the previous query in 
        // the postgres server and then quickly use it for the next query

        List<Admin_UserList_Model> userList;
        if (sortDirection == "desc")
        {
            userList = await _userManager.Users
            .Where(u =>
                (username == null || u.NormalizedUserName == _userManager.NormalizeName(username)) &&
                (email == null || u.NormalizedEmail == _userManager.NormalizeEmail(email)) &&
                (createdAtStart == null || u.CreatedAt >= createdAtStart) &&
                (createdAtEnd == null || u.CreatedAt <= createdAtEnd) &&
                (emailConfirmed == null || u.EmailConfirmed == emailConfirmed)
            )
            .OrderByDescending(u => u.CreatedAt)
            .Skip(pageIndex * 100)
            .Take(100)
            .Select(u => new Admin_UserList_Model
            {
                CreatedAt = u.CreatedAt,
                Email = u.Email ?? string.Empty,
                EmailConfirmed = u.EmailConfirmed,
                Id = u.Id,
                UserName = u.UserName ?? string.Empty,
            })
            .ToListAsync();
        }
        else // if (sortDirection == "asc")
        {
            userList = await _userManager.Users
            .Where(u =>
                (username == null || u.NormalizedUserName == _userManager.NormalizeName(username)) &&
                (email == null || u.NormalizedEmail == _userManager.NormalizeEmail(email)) &&
                (createdAtStart == null || u.CreatedAt >= createdAtStart) &&
                (createdAtEnd == null || u.CreatedAt <= createdAtEnd) &&
                (emailConfirmed == null || u.EmailConfirmed == emailConfirmed)
            )
            .OrderBy(u => u.CreatedAt)
            .Skip(pageIndex * 100)
            .Take(100)
            .Select(u => new Admin_UserList_Model
            {
                CreatedAt = u.CreatedAt,
                Email = u.Email ?? string.Empty,
                EmailConfirmed = u.EmailConfirmed,
                Id = u.Id,
                UserName = u.UserName ?? string.Empty,
            })
            .ToListAsync();
        }

        return Ok(new { items = userList, length });
    }


}