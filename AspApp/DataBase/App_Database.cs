using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace AspApp.Database;

public class Application_DbContext : DbContext
{
    public Application_DbContext(DbContextOptions<Application_DbContext> options)
    : base(options) { }

    //*********** main tables ***********
    public DbSet<App_User_DbModel> Users { get; set; }
    public DbSet<App_Library_DbModel> Libraries { get; set; }
    public DbSet<App_Shelf_DbModel> Shelves { get; set; }
    public DbSet<App_Document_DbModel> Documents { get; set; }
    public DbSet<App_Element_DbModel> Elements { get; set; }

    public DbSet<App_Review_DbModel> Reviews { get; set; }
    public DbSet<App_Comment_DbModel> Comments { get; set; }

    //*********** join tables ***********
    public DbSet<App_FollowUser_DbModel> FollowUsers { get; set; }
    public DbSet<App_FollowLibrary_DbModel> FollowLibraries { get; set; }
    public DbSet<App_FollowShelf_DbModel> FollowShelves { get; set; }
    public DbSet<App_FollowDocument_DbModel> FollowDocuments { get; set; }
    public DbSet<App_UserLike_DbModel> UserLikes { get; set; }
    public DbSet<App_UserThumb_DbModel> UserThumbs { get; set; }
    public DbSet<App_UserStarRate_DbModel> UserStarRates { get; set; }
    public DbSet<App_LibraryShelf_DbModel> ParentLib_ChildShelf_Rels { get; set; }
    public DbSet<App_ShelfDocument_DbModel> ParentShelf_ChildDoc_Rels { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        //*************************** Relationships *********************************
        //************************** User ***************************
        //*********** User-Libraries One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.Libraries)
        .WithOne(l => l.Owner)
        .HasForeignKey(l => l.OwnerId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-Shelves One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.Shelves)
        .WithOne(sh => sh.Owner)
        .HasForeignKey(sh => sh.OwnerId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-Docs One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.Documents)
        .WithOne(d => d.Owner)
        .HasForeignKey(d => d.OwnerId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-Elements One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.Elements)
        .WithOne(e => e.Owner)
        .HasForeignKey(e => e.OwnerId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-Likes One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.Likes)
        .WithOne(ul => ul.User)
        .HasForeignKey(ul => ul.UserId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-Thumbs One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.Thumbs)
        .WithOne(tu => tu.User)
        .HasForeignKey(tu => tu.UserId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-StarRates One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.StarRates)
        .WithOne(sr => sr.User)
        .HasForeignKey(sr => sr.UserId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-Comments One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.Comments)
        .WithOne(c => c.Writer)
        .HasForeignKey(c => c.WriterId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-Followers One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.Followers)
        .WithOne(f => f.FollowingUser)
        .HasForeignKey(f => f.FollowingUserId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-FollowingUsers One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.FollowingUsers)
        .WithOne(f => f.Follower)
        .HasForeignKey(f => f.FollowerId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-FollowLibraries One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.FollowingLibraries)
        .WithOne(f => f.Follower)
        .HasForeignKey(f => f.FollowerId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-FollowShelves One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.FollowingShelves)
        .WithOne(f => f.Follower)
        .HasForeignKey(f => f.FollowerId)
        .OnDelete(DeleteBehavior.Restrict);
        //*********** User-FollowDocuments One-To-Many *********
        modelBuilder.Entity<App_User_DbModel>()
        .HasMany(u => u.FollowingDocuments)
        .WithOne(f => f.Follower)
        .HasForeignKey(f => f.FollowerId)
        .OnDelete(DeleteBehavior.Restrict);

        //************************** Library ***************************
        //*********** Library-ChildShelves One-To-Many *********
        modelBuilder.Entity<App_Library_DbModel>()
        .HasMany(l => l.Shelves)
        .WithOne(chSh => chSh.ParentLib)
        .HasForeignKey(chSh => chSh.ParentLibId)
        .IsRequired(true);
        //*********** Library-FollowLibraries One-To-Many *********
        modelBuilder.Entity<App_Library_DbModel>()
        .HasMany(l => l.Followers)
        .WithOne(f => f.FollowingLibrary)
        .HasForeignKey(f => f.FollowingLibraryId)
        .IsRequired(true);

        //************************** Shelf ***************************
        //*********** Shelf-ParentLibs One-To-Many *********
        modelBuilder.Entity<App_Shelf_DbModel>()
        .HasMany(sh => sh.ParentLibraries)
        .WithOne(pL => pL.Shelf)
        .HasForeignKey(pL => pL.ShelfId)
        .IsRequired(true);
        //*********** Shelf-ChildDocs One-To-Many *********
        modelBuilder.Entity<App_Shelf_DbModel>()
        .HasMany(sh => sh.Documents)
        .WithOne(chD => chD.ParentShelf)
        .HasForeignKey(chD => chD.ParentShelfId)
        .IsRequired(true);
        //*********** Shelf-FollowShelves One-To-Many *********
        modelBuilder.Entity<App_Shelf_DbModel>()
        .HasMany(sh => sh.Followers)
        .WithOne(f => f.FollowingShelf)
        .HasForeignKey(f => f.FollowingShelfId)
        .IsRequired(true);

        //************************** Document ***************************
        //*********** Document-ParentShelves One-To-Many *********
        modelBuilder.Entity<App_Document_DbModel>()
        .HasMany(d => d.ParentShelves)
        .WithOne(pSh => pSh.Document)
        .HasForeignKey(pSh => pSh.DocumentId)
        .IsRequired(true);
        //*********** Document-ChildElements One-To-Many *********
        modelBuilder.Entity<App_Document_DbModel>()
        .HasMany(d => d.Elements)
        .WithOne(e => e.ParentDocument)
        .HasForeignKey(e => e.ParentDocumentId)
        .IsRequired(true);
        //*********** Document-FollowDocuments One-To-Many *********
        modelBuilder.Entity<App_Document_DbModel>()
        .HasMany(d => d.Followers)
        .WithOne(f => f.FollowingDocument)
        .HasForeignKey(f => f.FollowingDocumentId)
        .IsRequired(true);
        //*********** Document-Review One-To-One *********
        // Document is set as parent and Review as child, because MainDocumentId is specified as ForeignKey
        /*modelBuilder.Entity<App_Document_DbModel>()
        .HasOne(d => d.MainReview)
        .WithOne(r => r.ParentDocument)
        .HasForeignKey<App_Review_DbModel>(r => r.ParentDocumentId)
        .IsRequired(true);*/
        //*********** Document-SubReviews One-To-Many *********
        modelBuilder.Entity<App_Document_DbModel>()
        .HasMany(d => d.SubReviews)
        .WithOne(r => r.MainDocument)
        .HasForeignKey(r => r.MainDocumentId)
        .OnDelete(DeleteBehavior.Restrict);

        //************************** Review ***************************
        //*********** Review-Document One-to-One *********
        // Document is set as parent and Review as child, because ParentDocumentId is specified as ForeignKey
        modelBuilder.Entity<App_Review_DbModel>()
        .HasOne(r => r.ParentDocument)
        .WithOne(d => d.MainReview)
        .HasForeignKey<App_Review_DbModel>(r => r.ParentDocumentId)
        .OnDelete(DeleteBehavior.Cascade);
        //*********** Review-Comment One-to-One *********
        modelBuilder.Entity<App_Review_DbModel>()
        .HasOne(r => r.ParentComment)
        .WithOne(d => d.Review)
        .HasForeignKey<App_Review_DbModel>(r => r.ParentCommentId)
        .OnDelete(DeleteBehavior.Cascade);
        //*********** Review-UserLike One-to-Many *********
        modelBuilder.Entity<App_Review_DbModel>()
        .HasMany(r => r.Likes)
        .WithOne(ul => ul.Review)
        .HasForeignKey(ul => ul.ReviewId)
        .IsRequired(true);
        //*********** Review-UserThumb One-to-Many *********
        modelBuilder.Entity<App_Review_DbModel>()
        .HasMany(r => r.Thumbs)
        .WithOne(ul => ul.Review)
        .HasForeignKey(t => t.ReviewId)
        .IsRequired(true);
        //*********** Review-UserStarRate One-to-Many *********
        modelBuilder.Entity<App_Review_DbModel>()
        .HasMany(r => r.StarRates)
        .WithOne(sr => sr.Review)
        .HasForeignKey(sr => sr.ReviewId)
        .IsRequired(true);
        //*********** ParentReview-Comment One-to-Many *********
        modelBuilder.Entity<App_Review_DbModel>()
        .HasMany(r => r.Comments)
        .WithOne(c => c.ParentReview)
        .HasForeignKey(r => r.ParentReviewId)
        .IsRequired(true);


        //************************** join tables ***************************
        //************************** ParentLib_ChildShelf ***************************
        modelBuilder.Entity<App_LibraryShelf_DbModel>()
        .HasKey(p => new { p.ParentLibId, p.ShelfId });
        //************************** ParentLib_ChildShelf ***************************
        modelBuilder.Entity<App_ShelfDocument_DbModel>()
        .HasKey(p => new { p.ParentShelfId, p.DocumentId });

        //************************** UserLike ***************************
        modelBuilder.Entity<App_UserLike_DbModel>()
        .HasKey(ul => new { ul.ReviewId, ul.UserId });
        //************************** UserThumb ***************************
        modelBuilder.Entity<App_UserThumb_DbModel>()
        .HasKey(tu => new { tu.ReviewId, tu.UserId });
        //************************** UserStarRate ***************************
        modelBuilder.Entity<App_UserStarRate_DbModel>()
        .HasKey(sr => new { sr.ReviewId, sr.UserId });

        //************************** Follow ***************************
        modelBuilder.Entity<App_FollowUser_DbModel>()
        .HasKey(f => new { f.FollowerId, f.FollowingUserId });
        modelBuilder.Entity<App_FollowLibrary_DbModel>()
        .HasKey(f => new { f.FollowerId, f.FollowingLibraryId });
        modelBuilder.Entity<App_FollowShelf_DbModel>()
        .HasKey(f => new { f.FollowerId, f.FollowingShelfId });
        modelBuilder.Entity<App_FollowDocument_DbModel>()
        .HasKey(f => new { f.FollowerId, f.FollowingDocumentId });


        //*************************** Indexes *********************************
        modelBuilder.Entity<App_User_DbModel>()
        .HasIndex(u => u.CreatedAt);

        modelBuilder.Entity<App_Library_DbModel>()
        .HasIndex(u => u.CreatedAt);
        modelBuilder.Entity<App_Shelf_DbModel>()
        .HasIndex(u => u.CreatedAt);
        modelBuilder.Entity<App_Document_DbModel>()
        .HasIndex(u => u.CreatedAt);
        modelBuilder.Entity<App_Element_DbModel>()
        .HasIndex(u => u.CreatedAt);

        modelBuilder.Entity<App_Review_DbModel>()
        .HasIndex(r => new { r.ParentDocumentId, r.Score })
        .IsDescending(false, true);
        modelBuilder.Entity<App_Review_DbModel>()
        .HasIndex(r => new { r.ParentCommentId, r.Score })
        .IsDescending(false, true);
        /*modelBuilder.Entity<App_Review_DbModel>()
        .HasIndex(r => new { r.Id, r.Score })
        .IsDescending(false, true);*/
        modelBuilder.Entity<App_UserLike_DbModel>()
        .HasIndex(ul => new { ul.ReviewId, ul.CreatedAt });
        modelBuilder.Entity<App_UserThumb_DbModel>()
        .HasIndex(t => new { t.ReviewId, t.CreatedAt });
        modelBuilder.Entity<App_UserThumb_DbModel>()
        .HasIndex(t => new { t.ReviewId, t.IsUp });
        modelBuilder.Entity<App_UserStarRate_DbModel>()
        .HasIndex(sr => new { sr.ReviewId, sr.CreatedAt });
        /*modelBuilder.Entity<App_Comment_DbModel>()
        .HasIndex(c => new { c.ParentReviewId, c.CreatedAt });*/
        modelBuilder.Entity<App_Comment_DbModel>()
        .HasIndex(c => new { c.ParentReviewId, c.IsPinned, c.CreatedAt })
        .IsDescending(false, true, true)
        .IncludeProperties(c => new { c.WriterId }); // Avoids table lookups!

        //******* Constraints **********
        /*
        // 1. Enforce that a Review belongs to EITHER a Document OR a Comment (mutually exclusive)
        modelBuilder.Entity<App_Review_DbModel>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Review_SingleParent",
                "(\"ParentDocumentId\" IS NOT NULL AND \"ParentCommentId\" IS NULL) OR (\"ParentDocumentId\" IS NULL AND \"ParentCommentId\" IS NOT NULL)"
            ));

        // 2. Ensure a Document can only have ONE main review (where ParentCommentId IS NULL)
        modelBuilder.Entity<App_Review_DbModel>()
            .HasIndex(r => r.ParentDocumentId)
            .IsUnique()
            .HasFilter("\"ParentCommentId\" IS NULL");
        
        // Ensure star ratings stay between 1 and 5
        modelBuilder.Entity<App_UserStarRate_DbModel>()
        .ToTable(t => t.HasCheckConstraint("CK_UserStarRate_Rate", "\"Rate\" >= 1 AND \"Rate\" <= 5"));

        // Prevent a user from following themselves
        modelBuilder.Entity<App_FollowUser_DbModel>()
        .ToTable(t => t.HasCheckConstraint("CK_FollowUser_NoSelfFollow", "\"FollowerId\" <> \"FollowingUserId\""));
        */
    }
}

public class App_User_DbModel
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<App_Library_DbModel> Libraries { get; set; } = [];
    public ICollection<App_Shelf_DbModel> Shelves { get; set; } = [];
    public ICollection<App_Document_DbModel> Documents { get; set; } = [];
    public ICollection<App_Element_DbModel> Elements { get; set; } = [];

    public ICollection<App_FollowUser_DbModel> Followers { get; set; } = [];
    public ICollection<App_FollowUser_DbModel> FollowingUsers { get; set; } = [];
    public ICollection<App_FollowLibrary_DbModel> FollowingLibraries { get; set; } = [];
    public ICollection<App_FollowShelf_DbModel> FollowingShelves { get; set; } = [];
    public ICollection<App_FollowDocument_DbModel> FollowingDocuments { get; set; } = [];

    public ICollection<App_UserLike_DbModel> Likes { get; set; } = [];
    public ICollection<App_UserThumb_DbModel> Thumbs { get; set; } = [];
    public ICollection<App_UserStarRate_DbModel> StarRates { get; set; } = [];
    public ICollection<App_Comment_DbModel> Comments { get; set; } = [];
}
public class App_FollowUser_DbModel
{
    public Guid FollowerId { get; set; }
    public App_User_DbModel Follower { get; set; } = null!;

    public Guid FollowingUserId { get; set; }
    public App_User_DbModel FollowingUser { get; set; } = null!;
}
public class App_FollowLibrary_DbModel
{
    public Guid FollowerId { get; set; }
    public App_User_DbModel Follower { get; set; } = null!;

    public Guid FollowingLibraryId { get; set; }
    public App_Library_DbModel FollowingLibrary { get; set; } = null!;
}
public class App_FollowShelf_DbModel
{
    public Guid FollowerId { get; set; }
    public App_User_DbModel Follower { get; set; } = null!;

    public Guid FollowingShelfId { get; set; }
    public App_Shelf_DbModel FollowingShelf { get; set; } = null!;
}
public class App_FollowDocument_DbModel
{
    public Guid FollowerId { get; set; }
    public App_User_DbModel Follower { get; set; } = null!;

    public Guid FollowingDocumentId { get; set; }
    public App_Document_DbModel FollowingDocument { get; set; } = null!;
}
public class App_Library_DbModel
{
    [Key]
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid OwnerId { get; set; }
    public App_User_DbModel Owner { get; set; } = null!;

    public ICollection<App_LibraryShelf_DbModel> Shelves { get; set; } = [];
    public ICollection<App_FollowLibrary_DbModel> Followers { get; set; } = [];
}
public class App_Shelf_DbModel
{
    [Key]
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid OwnerId { get; set; }
    public App_User_DbModel Owner { get; set; } = null!;

    public ICollection<App_LibraryShelf_DbModel> ParentLibraries { get; set; } = [];
    public ICollection<App_ShelfDocument_DbModel> Documents { get; set; } = [];
    public ICollection<App_FollowShelf_DbModel> Followers { get; set; } = [];
}
public class App_LibraryShelf_DbModel
{
    public Guid ParentLibId { get; set; }
    public App_Library_DbModel ParentLib { get; set; } = null!;

    public Guid ShelfId { get; set; }
    public App_Shelf_DbModel Shelf { get; set; } = null!;
}
public class App_Document_DbModel
{
    [Key]
    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }
    public App_User_DbModel Owner { get; set; } = null!;

    public ICollection<App_ShelfDocument_DbModel> ParentShelves { get; set; } = [];
    public ICollection<App_Element_DbModel> Elements { get; set; } = [];

    public App_Review_DbModel MainReview { get; set; } = null!;
    public ICollection<App_Review_DbModel> SubReviews { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<App_FollowDocument_DbModel> Followers { get; set; } = [];
}
public class App_ShelfDocument_DbModel
{
    public Guid ParentShelfId { get; set; }
    public App_Shelf_DbModel ParentShelf { get; set; } = null!;

    public Guid DocumentId { get; set; }
    public App_Document_DbModel Document { get; set; } = null!;
}
public class App_Element_DbModel
{
    [Key]
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid OwnerId { get; set; }
    public App_User_DbModel Owner { get; set; } = null!;

    public Guid ParentDocumentId { get; set; }
    public App_Document_DbModel ParentDocument { get; set; } = null!;
}

public class App_Review_DbModel
{
    [Key]
    public Guid Id { get; set; }

    public int Score { get; set; } = 0;

    public Guid? ParentDocumentId { get; set; }
    public App_Document_DbModel? ParentDocument { get; set; }

    public Guid MainDocumentId { get; set; }
    public App_Document_DbModel MainDocument { get; set; } = null!;

    public Guid? ParentCommentId { get; set; }
    public App_Comment_DbModel? ParentComment { get; set; }

    public ICollection<App_UserLike_DbModel> Likes { get; set; } = [];
    public ICollection<App_UserThumb_DbModel> Thumbs { get; set; } = [];
    public ICollection<App_UserStarRate_DbModel> StarRates { get; set; } = [];
    public ICollection<App_Comment_DbModel> Comments { get; set; } = [];
}
public class App_UserLike_DbModel
{
    public Guid ReviewId { get; set; }
    public App_Review_DbModel Review { get; set; } = null!;
    public Guid UserId { get; set; }
    public App_User_DbModel User { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class App_UserThumb_DbModel
{
    public Guid ReviewId { get; set; }
    public App_Review_DbModel Review { get; set; } = null!;
    public Guid UserId { get; set; }
    public App_User_DbModel User { get; set; } = null!;

    public bool IsUp { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class App_UserStarRate_DbModel
{
    public Guid ReviewId { get; set; }
    public App_Review_DbModel Review { get; set; } = null!;
    public Guid UserId { get; set; }
    public App_User_DbModel User { get; set; } = null!;

    //[Range(1, 5)]
    public byte Rate { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class App_Comment_DbModel
{
    [Key]
    public Guid Id { get; set; }

    public Guid WriterId { get; set; }
    public App_User_DbModel Writer { get; set; } = null!;

    public Guid ParentReviewId { get; set; }
    public App_Review_DbModel ParentReview { get; set; } = null!;

    public App_Review_DbModel Review { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsPinned { get; set; } = false;

    [MaxLength(2000)]
    public string Text { get; set; } = string.Empty;
}
